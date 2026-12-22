using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;

namespace WebApplication1.Areas.Admin.Controllers;

// Task board. Administrators assign, review and approve; staff work on their own tasks.
public class TasksController : PortalControllerBase
{
    private const string EditableFields = "Title,Description,AssigneeId,Priority,DueDate,JobId";
    private readonly AppDbContext _db;
    public TasksController(AppDbContext db) => _db = db;

    private bool IsAjax => Request.Headers["X-Requested-With"] == "fetch";

    public async Task<IActionResult> Index(int? assigneeId, string? priority, string? q, bool overdue = false)
    {
        var tasks = _db.WorkTasks.Include(t => t.Assignee).AsNoTracking().AsQueryable();
        if (!IsAdmin) tasks = tasks.Where(t => t.AssigneeId == CurrentUserId);
        else if (assigneeId != null) tasks = tasks.Where(t => t.AssigneeId == assigneeId);
        if (!string.IsNullOrEmpty(priority)) tasks = tasks.Where(t => t.Priority == priority);
        if (!string.IsNullOrWhiteSpace(q)) tasks = tasks.Where(t => t.Title.Contains(q) || (t.Description != null && t.Description.Contains(q)));
        if (overdue) tasks = tasks.Where(t => t.Status != WorkStatus.Done && t.Status != WorkStatus.Review && t.DueDate < DateTime.Today);

        // The Done column only keeps recently finished work
        var doneSince = DateTime.Today.AddDays(-30);
        tasks = tasks.Where(t => t.Status != WorkStatus.Done || t.CompletedAt >= doneSince);

        ViewBag.AssigneeId = assigneeId;
        ViewBag.Priority = priority;
        ViewBag.Query = q;
        ViewBag.Overdue = overdue;
        ViewBag.People = IsAdmin ? await ActivePeopleAsync() : new List<AdminUser>();
        return View(await tasks.OrderBy(t => t.DueDate).ThenByDescending(t => t.Priority == WorkPriority.Urgent).ToListAsync());
    }

    public async Task<IActionResult> Detail(int id)
    {
        var task = await _db.WorkTasks
            .Include(t => t.Assignee).Include(t => t.CreatedBy).Include(t => t.Job)
            .Include(t => t.Comments.OrderBy(c => c.CreatedAt)).ThenInclude(c => c.Author)
            .FirstOrDefaultAsync(t => t.Id == id);
        if (task == null) return NotFound();
        if (!CanSee(task)) return Forbid();
        return View(task);
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Create(int? assigneeId)
    {
        await LoadFormListsAsync();
        return View("Form", new WorkTask { DueDate = DateTime.Today.AddDays(7), AssigneeId = assigneeId ?? 0 });
    }

    [HttpPost, Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Create([Bind(EditableFields)] WorkTask input)
    {
        await ValidateAsync(input);
        if (!ModelState.IsValid)
        {
            await LoadFormListsAsync();
            return View("Form", input);
        }
        input.CreatedById = CurrentUserId;
        input.CreatedAt = DateTime.Now;
        input.Status = WorkStatus.Todo;
        _db.WorkTasks.Add(input);
        await _db.SaveChangesAsync();
        Flash($"Đã giao việc \"{input.Title}\".");
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var task = await _db.WorkTasks.FindAsync(id);
        if (task == null) return NotFound();
        await LoadFormListsAsync();
        return View("Form", task);
    }

    [HttpPost, Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Edit(int id, [Bind(EditableFields)] WorkTask input)
    {
        var task = await _db.WorkTasks.FindAsync(id);
        if (task == null) return NotFound();
        await ValidateAsync(input);
        if (!ModelState.IsValid)
        {
            input.Id = id;
            await LoadFormListsAsync();
            return View("Form", input);
        }

        var changes = new List<string>();
        if (task.AssigneeId != input.AssigneeId)
        {
            var name = (await _db.AdminUsers.FindAsync(input.AssigneeId))?.DisplayName;
            changes.Add($"giao lại cho {name}");
        }
        if (task.DueDate.Date != input.DueDate.Date) changes.Add($"đổi hạn sang {input.DueDate:dd/MM/yyyy}");
        if (task.Priority != input.Priority) changes.Add($"đổi ưu tiên sang {WorkPriority.Label(input.Priority)}");

        task.Title = input.Title;
        task.Description = input.Description;
        task.AssigneeId = input.AssigneeId;
        task.Priority = input.Priority;
        task.DueDate = input.DueDate.Date;
        task.JobId = input.JobId;
        if (changes.Count > 0) AddEvent(task, string.Join(", ", changes));
        await _db.SaveChangesAsync();
        Flash("Đã lưu công việc.");
        return RedirectToAction(nameof(Detail), new { id });
    }

    // Change status: drag & drop on the board (JSON) or the buttons on the detail page (redirect)
    [HttpPost]
    public async Task<IActionResult> Move(int id, string status, string? note)
    {
        var task = await _db.WorkTasks.FindAsync(id);
        if (task == null) return NotFound();
        if (!WorkStatus.All.Contains(status)) return BadRequest();
        if (!CanMove(task, status)) return IsAjax ? StatusCode(403, new { error = "Bạn không thể chuyển công việc sang trạng thái này." }) : Forbid();

        if (task.Status != status)
        {
            var from = task.Status;
            task.Status = status;
            switch (status)
            {
                case WorkStatus.Review:
                    task.SubmittedAt = DateTime.Now;
                    task.Progress = 100;
                    task.CompletedAt = null;
                    break;
                case WorkStatus.Done:
                    task.SubmittedAt ??= DateTime.Now;
                    task.CompletedAt = DateTime.Now;
                    task.Progress = 100;
                    break;
                default:
                    task.CompletedAt = null;
                    task.SubmittedAt = null;
                    if (task.Progress == 100) task.Progress = 90;
                    break;
            }
            var text = (from, status) switch
            {
                (_, WorkStatus.Review) => "báo hoàn thành, chờ duyệt",
                (WorkStatus.Review, WorkStatus.Done) => "đã duyệt hoàn thành",
                (_, WorkStatus.Done) => "đánh dấu hoàn thành",
                (WorkStatus.Review, WorkStatus.InProgress) when IsAdmin => "yêu cầu làm lại",
                _ => $"chuyển sang \"{WorkStatus.Label(status)}\"",
            };
            if (!string.IsNullOrWhiteSpace(note)) text += $": {note.Trim()}";
            AddEvent(task, text);
            await _db.SaveChangesAsync();
        }

        if (IsAjax) return Json(new { status = task.Status, label = WorkStatus.Label(task.Status), progress = task.Progress });
        Flash($"Công việc: {WorkStatus.Label(task.Status)}.");
        return RedirectToAction(nameof(Detail), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Progress(int id, int progress)
    {
        var task = await _db.WorkTasks.FindAsync(id);
        if (task == null) return NotFound();
        if (!CanSee(task) || task.Status is WorkStatus.Done or WorkStatus.Review) return Forbid();
        progress = Math.Clamp(progress, 0, 100);
        if (progress != task.Progress)
        {
            task.Progress = progress;
            if (task.Status == WorkStatus.Todo && progress > 0) task.Status = WorkStatus.InProgress;
            AddEvent(task, $"cập nhật tiến độ {progress}%");
            await _db.SaveChangesAsync();
        }
        if (IsAjax) return Json(new { progress = task.Progress, status = task.Status, label = WorkStatus.Label(task.Status) });
        return RedirectToAction(nameof(Detail), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Comment(int id, string? text)
    {
        var task = await _db.WorkTasks.FindAsync(id);
        if (task == null) return NotFound();
        if (!CanSee(task)) return Forbid();
        text = text?.Trim();
        if (!string.IsNullOrEmpty(text))
        {
            _db.TaskComments.Add(new TaskComment { TaskId = id, AuthorId = CurrentUserId, Text = text.Length > 2000 ? text[..2000] : text });
            await _db.SaveChangesAsync();
        }
        return Redirect(Url.Action(nameof(Detail), new { id }) + "#comments");
    }

    [HttpPost, Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var task = await _db.WorkTasks.FindAsync(id);
        if (task == null) return NotFound();
        _db.WorkTasks.Remove(task);
        await _db.SaveChangesAsync();
        Flash($"Đã xóa công việc \"{task.Title}\".");
        return RedirectToAction(nameof(Index));
    }

    // ---------- Rules ----------

    private bool CanSee(WorkTask t) => IsAdmin || t.AssigneeId == CurrentUserId;

    // Staff: Todo ⇄ In progress → Review (and take back a review). Only administrators approve (Done).
    private bool CanMove(WorkTask t, string to)
    {
        if (IsAdmin) return true;
        if (t.AssigneeId != CurrentUserId || t.Status == WorkStatus.Done) return false;
        return to is WorkStatus.Todo or WorkStatus.InProgress or WorkStatus.Review;
    }

    private void AddEvent(WorkTask task, string text) =>
        task.Comments.Add(new TaskComment { AuthorId = CurrentUserId, Text = text, IsEvent = true });

    private async Task ValidateAsync(WorkTask input)
    {
        if (!WorkPriority.All.Contains(input.Priority)) ModelState.AddModelError(nameof(input.Priority), "Độ ưu tiên không hợp lệ");
        if (input.AssigneeId > 0 && !await _db.AdminUsers.AnyAsync(u => u.Id == input.AssigneeId && u.IsActive))
            ModelState.AddModelError(nameof(input.AssigneeId), "Người thực hiện không tồn tại hoặc đã bị khóa");
        if (input.DueDate == default) ModelState.AddModelError(nameof(input.DueDate), "Vui lòng chọn hạn hoàn thành");
    }

    private Task<List<AdminUser>> ActivePeopleAsync() =>
        _db.AdminUsers.AsNoTracking().Where(u => u.IsActive).OrderBy(u => u.Role == Roles.Admin).ThenBy(u => u.FullName).ToListAsync();

    private async Task LoadFormListsAsync()
    {
        ViewBag.People = await ActivePeopleAsync();
        ViewBag.Jobs = await _db.Jobs.AsNoTracking().OrderBy(j => j.Title).ToListAsync();
    }
}
