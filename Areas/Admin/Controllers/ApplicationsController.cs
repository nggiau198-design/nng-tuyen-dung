using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Areas.Admin.Controllers;

public class ApplicationsController : AdminControllerBase
{
    private readonly AppDbContext _db;
    private readonly UploadStorage _storage;

    public ApplicationsController(AppDbContext db, UploadStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    // Same filters for the list and the Excel export
    private IQueryable<JobApplication> Filter(int? jobId, string? status, string? q, int? minRating)
    {
        var apps = _db.Applications.Include(a => a.Job).AsQueryable();
        if (jobId != null) apps = apps.Where(a => a.JobId == jobId);
        if (!string.IsNullOrEmpty(status)) apps = apps.Where(a => a.Status == status);
        if (!string.IsNullOrWhiteSpace(q)) apps = apps.Where(a => a.FullName.Contains(q) || a.Email.Contains(q) || a.Phone.Contains(q) || (a.Note != null && a.Note.Contains(q)));
        if (minRating == 0) apps = apps.Where(a => a.Rating == 0);
        else if (minRating > 0) apps = apps.Where(a => a.Rating >= minRating);
        return apps.OrderByDescending(a => a.AppliedAt);
    }

    public async Task<IActionResult> Index(int? jobId, string? status, string? q, int? minRating)
    {
        var apps = Filter(jobId, status, q, minRating);

        ViewBag.MinRating = minRating;
        ViewBag.Jobs = await _db.Jobs.OrderBy(j => j.Title).ToListAsync();
        ViewBag.StatusCounts = await _db.Applications
            .GroupBy(a => a.Status)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
        // Next scheduled interview per candidate, shown under the name
        var now = DateTime.Now;
        ViewBag.NextInterviews = await _db.Interviews
            .Where(i => i.Status == InterviewStatus.Scheduled && i.StartAt >= now)
            .GroupBy(i => i.ApplicationId)
            .Select(g => g.OrderBy(i => i.StartAt).Select(i => new { i.ApplicationId, i.Id, i.StartAt }).First())
            .ToDictionaryAsync(x => x.ApplicationId, x => (x.Id, x.StartAt));
        ViewBag.JobId = jobId;
        ViewBag.Status = status;
        ViewBag.Query = q;
        return View(await apps.ToListAsync());
    }

    // Star rating (0 clears), saved from the list without a page reload
    [HttpPost]
    public async Task<IActionResult> Rate(int id, int rating)
    {
        var app = await _db.Applications.FindAsync(id);
        if (app == null) return NotFound();
        if (rating is < 0 or > 5) return BadRequest();
        app.Rating = rating;
        await _db.SaveChangesAsync();
        return Json(new { rating = app.Rating });
    }

    // Recruiter's private note, saved from the list without a page reload
    [HttpPost]
    public async Task<IActionResult> SaveNote(int id, string? note)
    {
        var app = await _db.Applications.FindAsync(id);
        if (app == null) return NotFound();
        note = note?.Trim();
        if (note is { Length: > 2000 }) note = note[..2000];
        app.Note = string.IsNullOrEmpty(note) ? null : note;
        await _db.SaveChangesAsync();
        return Json(new { note = app.Note ?? "" });
    }

    // Excel file of the applications currently filtered on the list
    public async Task<IActionResult> Export(int? jobId, string? status, string? q, int? minRating)
    {
        var apps = await Filter(jobId, status, q, minRating).ToListAsync();

        using var wb = new ClosedXML.Excel.XLWorkbook();
        var ws = wb.Worksheets.Add("Hồ sơ ứng tuyển");
        string[] headers = { "Họ tên", "Email", "Số điện thoại", "Vị trí", "Ngày nộp", "Trạng thái", "Đánh giá (sao)", "Ghi chú", "CV" };
        for (var c = 0; c < headers.Length; c++) ws.Cell(1, c + 1).Value = headers[c];

        var row = 2;
        foreach (var a in apps)
        {
            ws.Cell(row, 1).Value = a.FullName;
            ws.Cell(row, 2).Value = a.Email;
            ws.Cell(row, 3).Value = a.Phone; // stays text, keeps the leading 0
            ws.Cell(row, 4).Value = a.Job?.Title ?? "";
            ws.Cell(row, 5).Value = a.AppliedAt;
            ws.Cell(row, 5).Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
            ws.Cell(row, 6).Value = a.Status;
            if (a.Rating > 0) ws.Cell(row, 7).Value = a.Rating;
            ws.Cell(row, 8).Value = a.Note ?? "";
            if (_storage.ResolveCv(a.CvFilePath) != null)
            {
                var url = Url.Action(nameof(Cv), "Applications", new { area = "Admin", id = a.Id }, Request.Scheme)!;
                ws.Cell(row, 9).Value = "Tải CV";
                ws.Cell(row, 9).SetHyperlink(new ClosedXML.Excel.XLHyperlink(url));
            }
            row++;
        }

        var header = ws.Range(1, 1, 1, headers.Length);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.FromHtml("#EDE9FE");
        ws.SheetView.FreezeRows(1);
        ws.Range(1, 1, Math.Max(row - 1, 1), headers.Length).SetAutoFilter();
        ws.Columns().AdjustToContents(1, Math.Max(row - 1, 1), 10, 60);
        ws.Column(8).Style.Alignment.WrapText = true;

        await using var stream = new MemoryStream();
        wb.SaveAs(stream);
        return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"ho-so-ung-tuyen-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
    }

    [HttpPost]
    public async Task<IActionResult> UpdateStatus(int id, string status, string? returnUrl)
    {
        var app = await _db.Applications.FindAsync(id);
        if (app == null) return NotFound();
        if (!ApplicationStatus.All.Contains(status)) return BadRequest();

        app.Status = status;
        await _db.SaveChangesAsync();
        Flash($"{app.FullName}: {status}");
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Cv(int id)
    {
        var app = await _db.Applications.FindAsync(id);
        var path = _storage.ResolveCv(app?.CvFilePath);
        if (app == null || path == null) return NotFound();

        if (!new FileExtensionContentTypeProvider().TryGetContentType(path, out var contentType))
            contentType = "application/octet-stream";
        return PhysicalFile(path, contentType, $"CV - {app.FullName}{Path.GetExtension(path)}");
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, string? returnUrl)
    {
        var app = await _db.Applications.FindAsync(id);
        if (app == null) return NotFound();
        _db.Applications.Remove(app);
        await _db.SaveChangesAsync();
        _storage.DeleteCv(app.CvFilePath);
        Flash($"Đã xóa hồ sơ của {app.FullName}.");
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction(nameof(Index));
    }
}
