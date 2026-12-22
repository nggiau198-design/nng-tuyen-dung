using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;

namespace WebApplication1.Areas.Admin.Controllers;

public class JobsController : AdminControllerBase
{
    private const string EditableFields = "Title,Department,Location,SalaryRange,Description,Requirements,TitleEn,SalaryRangeEn,DescriptionEn,RequirementsEn,Deadline,IsActive";
    private readonly AppDbContext _db;
    public JobsController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? q)
    {
        var jobs = _db.Jobs.AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
            jobs = jobs.Where(j => j.Title.Contains(q) || (j.TitleEn != null && j.TitleEn.Contains(q)) || j.Department.Contains(q) || j.Location.Contains(q));

        ViewBag.Query = q;
        ViewBag.ApplicationCounts = await _db.Applications
            .GroupBy(a => a.JobId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
        return View(await jobs.OrderByDescending(j => j.CreatedAt).ToListAsync());
    }

    public IActionResult Create() =>
        View("Form", new Job { Deadline = DateTime.Today.AddDays(30), IsActive = true });

    [HttpPost]
    public async Task<IActionResult> Create([Bind(EditableFields)] Job input)
    {
        if (!ModelState.IsValid) return View("Form", input);

        input.CreatedAt = DateTime.Now;
        _db.Jobs.Add(input);
        await _db.SaveChangesAsync();
        Flash($"Đã thêm vị trí \"{input.Title}\".");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var job = await _db.Jobs.FindAsync(id);
        return job == null ? NotFound() : View("Form", job);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, [Bind(EditableFields)] Job input)
    {
        var job = await _db.Jobs.FindAsync(id);
        if (job == null) return NotFound();
        if (!ModelState.IsValid)
        {
            input.Id = id;
            return View("Form", input);
        }

        job.Title = input.Title;
        job.Department = input.Department;
        job.Location = input.Location;
        job.SalaryRange = input.SalaryRange;
        job.Description = input.Description;
        job.Requirements = input.Requirements;
        job.TitleEn = input.TitleEn;
        job.SalaryRangeEn = input.SalaryRangeEn;
        job.DescriptionEn = input.DescriptionEn;
        job.RequirementsEn = input.RequirementsEn;
        job.Deadline = input.Deadline;
        job.IsActive = input.IsActive;
        await _db.SaveChangesAsync();
        Flash($"Đã lưu \"{job.Title}\".");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var job = await _db.Jobs.FindAsync(id);
        if (job == null) return NotFound();
        job.IsActive = !job.IsActive;
        await _db.SaveChangesAsync();
        Flash(job.IsActive ? $"Đã mở tuyển \"{job.Title}\"." : $"Đã ẩn \"{job.Title}\".");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, [FromServices] Services.UploadStorage storage)
    {
        var job = await _db.Jobs.FindAsync(id);
        if (job == null) return NotFound();

        // Applications are removed by the cascade delete; remove their CV files too
        var cvs = await _db.Applications.Where(a => a.JobId == id).Select(a => a.CvFilePath).ToListAsync();
        // Tasks linked to this job stay, just without the link
        await _db.WorkTasks.Where(t => t.JobId == id).ExecuteUpdateAsync(s => s.SetProperty(t => t.JobId, (int?)null));
        _db.Jobs.Remove(job);
        await _db.SaveChangesAsync();
        cvs.ForEach(storage.DeleteCv);

        Flash($"Đã xóa \"{job.Title}\".");
        return RedirectToAction(nameof(Index));
    }
}
