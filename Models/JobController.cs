using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers;

public class JobController : Controller
{
    private readonly AppDbContext _db;
    private readonly IStringLocalizer<SharedResource> _l;

    public JobController(AppDbContext db, IStringLocalizer<SharedResource> l)
    {
        _db = db;
        _l = l;
    }

    // GET /Job
    public async Task<IActionResult> Index(string? keyword, string? location)
    {
        var q = _db.Jobs
            .Where(j => j.IsActive && j.Deadline >= DateTime.Today);

        if (!string.IsNullOrEmpty(keyword))
            q = q.Where(j => j.Title.Contains(keyword) || (j.TitleEn != null && j.TitleEn.Contains(keyword)));

        if (!string.IsNullOrEmpty(location))
            q = q.Where(j => j.Location == location);

        return View(await q.OrderByDescending(j => j.CreatedAt).ToListAsync());
    }

    // GET /Job/Detail/1
    public async Task<IActionResult> Detail(int id)
    {
        var job = await _db.Jobs.FindAsync(id);
        if (job == null) return NotFound();
        return View(job);
    }

    // POST /Job/Apply
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Apply([Bind("JobId,FullName,Email,Phone")] JobApplication model, IFormFile? cvFile,
        [FromServices] UploadStorage storage)
    {
        if (!await _db.Jobs.AnyAsync(j => j.Id == model.JobId)) return NotFound();
        if (string.IsNullOrWhiteSpace(model.FullName) || string.IsNullOrWhiteSpace(model.Email))
        {
            TempData["Error"] = _l["Vui lòng nhập họ tên và email."].Value;
            return RedirectToAction("Detail", new { id = model.JobId });
        }

        if (cvFile is { Length: > 0 })
        {
            if (!UploadStorage.HasExtension(cvFile, UploadStorage.CvExtensions) || cvFile.Length > UploadStorage.MaxCvBytes)
            {
                TempData["Error"] = _l["CV phải là file PDF/Word và tối đa 10 MB."].Value;
                return RedirectToAction("Detail", new { id = model.JobId });
            }
            // Stored outside wwwroot so only admins can download it
            model.CvFilePath = await storage.SaveCvAsync(cvFile);
        }
        model.Phone ??= "";
        _db.Applications.Add(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = _l["Nộp hồ sơ thành công!"].Value;
        return RedirectToAction("Detail", new { id = model.JobId });
    }
}