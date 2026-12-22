using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Areas.Admin.Controllers;

// Interview calendar. Administrators schedule and move interviews;
// a staff member assigned as interviewer sees their own interviews and records the outcome.
public class InterviewsController : PortalControllerBase
{
    private const string EditableFields = "ApplicationId,StartAt,DurationMinutes,Round,Mode,Location,InterviewerId,Note";
    private static readonly string[] ClientDateFormats = { "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-ddTHH:mm" };
    private readonly AppDbContext _db;
    public InterviewsController(AppDbContext db) => _db = db;

    private bool IsAjax => Request.Headers["X-Requested-With"] == "fetch";

    // Admins see everything (optionally one interviewer); staff only interviews they run
    private IQueryable<Interview> Visible(int? interviewerId = null)
    {
        var q = _db.Interviews.AsNoTracking();
        if (!IsAdmin) return q.Where(i => i.InterviewerId == CurrentUserId);
        return interviewerId switch
        {
            null => q,
            0 => q.Where(i => i.InterviewerId == null),
            _ => q.Where(i => i.InterviewerId == interviewerId),
        };
    }

    private bool CanSee(Interview i) => IsAdmin || i.InterviewerId == CurrentUserId;

    public async Task<IActionResult> Index(int? interviewerId, string? date)
    {
        // Open the calendar on a given day (e.g. right after scheduling)
        ViewBag.Date = DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d.ToString("yyyy-MM-dd") : null;
        var now = DateTime.Now;
        var weekStart = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
        var active = Visible(interviewerId).Where(i => i.Status != InterviewStatus.Cancelled);

        ViewBag.InterviewerId = interviewerId;
        ViewBag.People = IsAdmin ? await ActivePeopleAsync() : new List<AdminUser>();
        ViewBag.TodayCount = await active.CountAsync(i => i.StartAt >= DateTime.Today && i.StartAt < DateTime.Today.AddDays(1));
        ViewBag.WeekCount = await active.CountAsync(i => i.StartAt >= weekStart && i.StartAt < weekStart.AddDays(7));
        ViewBag.Upcoming = await active
            .Where(i => i.Status == InterviewStatus.Scheduled && i.StartAt >= now)
            .Include(i => i.Application!).ThenInclude(a => a.Job)
            .OrderBy(i => i.StartAt).Take(6).ToListAsync();
        // Past interviews nobody closed (EndAt isn't mapped, so compare the start and filter the rest in memory)
        ViewBag.NeedsResult = (await active
            .Where(i => i.Status == InterviewStatus.Scheduled && i.StartAt < now)
            .Include(i => i.Application)
            .OrderBy(i => i.StartAt).ToListAsync())
            .Where(i => i.NeedsResult).ToList();
        return View();
    }

    // Event feed for the calendar: ?start=…&end=… (ISO dates sent by FullCalendar)
    public async Task<IActionResult> Events(string? start, string? end, int? interviewerId, bool cancelled = false)
    {
        var from = ParseIso(start) ?? DateTime.Today.AddDays(-7);
        var to = ParseIso(end) ?? from.AddDays(42);
        if ((to - from).TotalDays > 400) to = from.AddDays(400);

        var q = Visible(interviewerId).Where(i => i.StartAt < to && i.StartAt >= from.AddHours(-8));
        if (!cancelled) q = q.Where(i => i.Status != InterviewStatus.Cancelled);
        var list = await q.Include(i => i.Application!).ThenInclude(a => a.Job).Include(i => i.Interviewer)
            .OrderBy(i => i.StartAt).ToListAsync();

        return Json(list.Where(i => i.EndAt > from).Select(i => new
        {
            id = i.Id,
            title = i.Application?.FullName ?? "?",
            start = i.StartAt.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
            end = i.EndAt.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
            classNames = new[] { EventClass(i) },
            editable = IsAdmin && i.Status == InterviewStatus.Scheduled,
            extendedProps = new
            {
                job = i.Application?.Job?.Title ?? "",
                round = i.Round,
                mode = InterviewMode.Label(i.Mode),
                modeIcon = InterviewMode.Icon(i.Mode),
                location = i.Location ?? "",
                interviewer = i.Interviewer?.DisplayName ?? "",
                status = InterviewStatus.Label(i.Status),
                result = InterviewResult.Label(i.Result),
                needsResult = i.NeedsResult,
                email = i.Application?.Email ?? "",
                phone = i.Application?.Phone ?? "",
                url = Url.Action(nameof(Detail), new { id = i.Id }),
                editUrl = IsAdmin ? Url.Action(nameof(Edit), new { id = i.Id }) : null,
            },
        }));
    }

    private static string EventClass(Interview i) => i.Status switch
    {
        InterviewStatus.Cancelled => "ev-cancelled",
        InterviewStatus.NoShow => "ev-noshow",
        InterviewStatus.Done => i.Result switch
        {
            InterviewResult.Pass => "ev-pass",
            InterviewResult.Fail => "ev-fail",
            InterviewResult.Hold => "ev-hold",
            _ => "ev-done",
        },
        _ => i.NeedsResult ? "ev-due" : "ev-scheduled",
    };

    public async Task<IActionResult> Detail(int id)
    {
        var iv = await _db.Interviews
            .Include(i => i.Application!).ThenInclude(a => a.Job)
            .Include(i => i.Interviewer).Include(i => i.CreatedBy)
            .FirstOrDefaultAsync(i => i.Id == id);
        if (iv == null) return NotFound();
        if (!CanSee(iv)) return Forbid();

        ViewBag.Rounds = await _db.Interviews.AsNoTracking().Include(i => i.Interviewer)
            .Where(i => i.ApplicationId == iv.ApplicationId)
            .OrderBy(i => i.StartAt).ToListAsync();
        return View(iv);
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Create(int? applicationId, string? start, int? duration)
    {
        var at = ParseIso(start);
        // A day clicked in the month view comes without a time: suggest 9:00
        if (at is { TimeOfDay.Ticks: 0 }) at = at.Value.AddHours(9);
        var model = new Interview
        {
            ApplicationId = applicationId ?? 0,
            StartAt = at ?? NextSlot(),
            DurationMinutes = duration is >= 15 and <= 480 ? duration.Value : 60,
            InterviewerId = CurrentUserId,
        };
        if (applicationId != null)
            model.Round = await _db.Interviews.CountAsync(i => i.ApplicationId == applicationId && i.Status != InterviewStatus.Cancelled) + 1;

        await LoadFormListsAsync();
        return View("Form", model);
    }

    [HttpPost, Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Create([Bind(EditableFields)] Interview input, bool ignoreConflict = false)
    {
        await ValidateAsync(input, 0, ignoreConflict);
        if (!ModelState.IsValid)
        {
            await LoadFormListsAsync();
            return View("Form", input);
        }

        input.CreatedById = CurrentUserId;
        input.CreatedAt = DateTime.Now;
        input.Status = InterviewStatus.Scheduled;
        input.Location = input.Location?.Trim();
        _db.Interviews.Add(input);

        // The candidate is now in the interview stage
        var app = await _db.Applications.FindAsync(input.ApplicationId);
        if (app != null && app.Status is ApplicationStatus.Pending or "Đã liên hệ") app.Status = "Phỏng vấn";

        await _db.SaveChangesAsync();
        Flash($"Đã đặt lịch phỏng vấn {app?.FullName} lúc {input.StartAt:HH:mm dd/MM/yyyy}.");
        return RedirectToAction(nameof(Index), new { date = input.StartAt.ToString("yyyy-MM-dd") });
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var iv = await _db.Interviews.FindAsync(id);
        if (iv == null) return NotFound();
        await LoadFormListsAsync();
        return View("Form", iv);
    }

    [HttpPost, Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Edit(int id, [Bind(EditableFields)] Interview input, bool ignoreConflict = false)
    {
        var iv = await _db.Interviews.FindAsync(id);
        if (iv == null) return NotFound();
        await ValidateAsync(input, id, ignoreConflict);
        if (!ModelState.IsValid)
        {
            input.Id = id;
            input.Status = iv.Status;
            await LoadFormListsAsync();
            return View("Form", input);
        }

        iv.ApplicationId = input.ApplicationId;
        iv.StartAt = input.StartAt;
        iv.DurationMinutes = input.DurationMinutes;
        iv.Round = input.Round;
        iv.Mode = input.Mode;
        iv.Location = input.Location?.Trim();
        iv.InterviewerId = input.InterviewerId;
        iv.Note = input.Note;
        await _db.SaveChangesAsync();
        Flash("Đã lưu lịch phỏng vấn.");
        return RedirectToAction(nameof(Detail), new { id });
    }

    // Drag & drop / resize on the calendar
    [HttpPost, Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Reschedule(int id, string start, int duration)
    {
        var iv = await _db.Interviews.FindAsync(id);
        if (iv == null) return NotFound(new { error = "Không tìm thấy lịch phỏng vấn." });
        if (iv.Status != InterviewStatus.Scheduled) return BadRequest(new { error = "Chỉ dời được lịch chưa diễn ra." });
        if (!DateTime.TryParseExact(start, ClientDateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var at))
            return BadRequest(new { error = "Thời gian không hợp lệ." });
        if (duration is < 15 or > 480) return BadRequest(new { error = "Thời lượng từ 15 phút đến 8 giờ." });

        iv.StartAt = at;
        iv.DurationMinutes = duration;
        await _db.SaveChangesAsync();
        var conflict = await FindConflictAsync(iv, id);
        return Json(new { ok = true, start = at.ToString("HH:mm dd/MM"), warning = conflict });
    }

    // Outcome: result + feedback (status Done), or the candidate did not come (NoShow)
    [HttpPost]
    public async Task<IActionResult> Record(int id, string outcome, string? result, string? feedback, bool updateApplication = false)
    {
        var iv = await _db.Interviews.Include(i => i.Application).FirstOrDefaultAsync(i => i.Id == id);
        if (iv == null) return NotFound();
        if (!CanSee(iv)) return Forbid();
        if (iv.Status == InterviewStatus.Cancelled) return BadRequest();

        feedback = feedback?.Trim();
        iv.Feedback = string.IsNullOrEmpty(feedback) ? null : feedback.Length > 4000 ? feedback[..4000] : feedback;
        if (outcome == InterviewStatus.NoShow)
        {
            iv.Status = InterviewStatus.NoShow;
            iv.Result = null;
            Flash($"{iv.Application?.FullName}: vắng mặt.");
        }
        else
        {
            if (!InterviewResult.All.Contains(result))
            {
                FlashError("Vui lòng chọn kết quả phỏng vấn.");
                return RedirectToAction(nameof(Detail), new { id });
            }
            iv.Status = InterviewStatus.Done;
            iv.Result = result;
            // Only administrators change the application itself
            if (updateApplication && IsAdmin && iv.Application != null && result is InterviewResult.Pass or InterviewResult.Fail)
                iv.Application.Status = result == InterviewResult.Pass ? "Đạt" : "Không đạt";
            Flash($"Đã lưu kết quả: {InterviewResult.Label(result)}.");
        }
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Detail), new { id });
    }

    // Cancel / restore (back to Scheduled, also used to reopen a recorded interview)
    [HttpPost, Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> SetStatus(int id, string status)
    {
        var iv = await _db.Interviews.FindAsync(id);
        if (iv == null) return NotFound();
        if (status is not (InterviewStatus.Cancelled or InterviewStatus.Scheduled)) return BadRequest();
        iv.Status = status;
        if (status == InterviewStatus.Scheduled) iv.Result = null;
        await _db.SaveChangesAsync();
        Flash(status == InterviewStatus.Cancelled ? "Đã hủy lịch phỏng vấn." : "Lịch phỏng vấn đã được mở lại.");
        return RedirectToAction(nameof(Detail), new { id });
    }

    [HttpPost, Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var iv = await _db.Interviews.FindAsync(id);
        if (iv == null) return NotFound();
        _db.Interviews.Remove(iv);
        await _db.SaveChangesAsync();
        Flash("Đã xóa lịch phỏng vấn.");
        return RedirectToAction(nameof(Index));
    }

    // The interviewer may read the candidate's CV even without access to the applications list
    public async Task<IActionResult> Cv(int id, [FromServices] UploadStorage storage)
    {
        var iv = await _db.Interviews.Include(i => i.Application).FirstOrDefaultAsync(i => i.Id == id);
        if (iv == null) return NotFound();
        if (!CanSee(iv)) return Forbid();
        var path = storage.ResolveCv(iv.Application?.CvFilePath);
        if (path == null) return NotFound();
        if (!new FileExtensionContentTypeProvider().TryGetContentType(path, out var contentType))
            contentType = "application/octet-stream";
        return PhysicalFile(path, contentType, $"CV - {iv.Application!.FullName}{Path.GetExtension(path)}");
    }

    // ---------- Helpers ----------

    private async Task ValidateAsync(Interview input, int id, bool ignoreConflict)
    {
        if (!InterviewMode.All.Contains(input.Mode)) ModelState.AddModelError(nameof(input.Mode), "Hình thức không hợp lệ");
        if (input.StartAt == default) ModelState.AddModelError(nameof(input.StartAt), "Vui lòng chọn ngày giờ");
        if (input.ApplicationId > 0 && !await _db.Applications.AnyAsync(a => a.Id == input.ApplicationId))
            ModelState.AddModelError(nameof(input.ApplicationId), "Hồ sơ không tồn tại");
        if (input.InterviewerId != null && !await _db.AdminUsers.AnyAsync(u => u.Id == input.InterviewerId && u.IsActive))
            ModelState.AddModelError(nameof(input.InterviewerId), "Người phỏng vấn không tồn tại hoặc đã bị khóa");
        // A brand-new interview in the past is almost always a typo
        if (id == 0 && input.StartAt != default && input.StartAt < DateTime.Now.AddMinutes(-5))
            ModelState.AddModelError(nameof(input.StartAt), "Thời gian đã qua");

        if (ModelState.IsValid && !ignoreConflict)
        {
            var conflict = await FindConflictAsync(input, id);
            if (conflict != null)
            {
                ViewBag.Conflict = conflict;
                ModelState.AddModelError("", "Trùng lịch: " + conflict);
            }
        }
    }

    // Overlap with another active interview of the same interviewer or the same candidate
    private async Task<string?> FindConflictAsync(Interview iv, int excludeId)
    {
        var start = iv.StartAt;
        var end = iv.EndAt;
        var others = await _db.Interviews.AsNoTracking()
            .Include(i => i.Application).Include(i => i.Interviewer)
            .Where(i => i.Id != excludeId && i.Status == InterviewStatus.Scheduled
                && i.StartAt < end && i.StartAt > start.AddHours(-8)
                && (i.ApplicationId == iv.ApplicationId || (iv.InterviewerId != null && i.InterviewerId == iv.InterviewerId)))
            .ToListAsync();
        var clash = others.FirstOrDefault(i => i.EndAt > start);
        if (clash == null) return null;
        var who = clash.ApplicationId == iv.ApplicationId
            ? $"ứng viên {clash.Application?.FullName} đã có lịch"
            : $"{clash.Interviewer?.DisplayName} đang phỏng vấn {clash.Application?.FullName}";
        return $"{who} lúc {clash.StartAt:HH:mm}–{clash.EndAt:HH:mm} ngày {clash.StartAt:dd/MM}.";
    }

    // Next round half hour, at least one hour from now
    private static DateTime NextSlot()
    {
        var t = DateTime.Now.AddHours(1);
        t = new DateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute >= 30 ? 30 : 0, 0);
        if (t.Hour < 8) t = t.Date.AddHours(9);
        if (t.Hour >= 17) t = t.Date.AddDays(1).AddHours(9);
        if (t.DayOfWeek == DayOfWeek.Sunday) t = t.AddDays(1);
        return t;
    }

    private static DateTime? ParseIso(string? s)
    {
        // FullCalendar adds the browser's offset ("…T00:00:00+07:00"); keep the wall-clock time
        return DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dto) ? dto.DateTime : null;
    }

    private Task<List<AdminUser>> ActivePeopleAsync() =>
        _db.AdminUsers.AsNoTracking().Where(u => u.IsActive).OrderBy(u => u.Role == Roles.Admin).ThenBy(u => u.FullName).ToListAsync();

    private async Task LoadFormListsAsync()
    {
        ViewBag.People = await ActivePeopleAsync();
        ViewBag.Applications = await _db.Applications.AsNoTracking().Include(a => a.Job)
            .OrderByDescending(a => a.AppliedAt).ToListAsync();
    }
}
