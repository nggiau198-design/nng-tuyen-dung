using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;

namespace WebApplication1.Areas.Admin.Controllers;

public class DashboardController : AdminControllerBase
{
    private readonly AppDbContext _db;
    public DashboardController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var today = DateTime.Today;
        ViewBag.OpenJobs = await _db.Jobs.CountAsync(j => j.IsActive && j.Deadline >= today);
        ViewBag.TotalJobs = await _db.Jobs.CountAsync();
        ViewBag.PublishedNews = await _db.News.CountAsync(n => n.IsPublished);
        ViewBag.TotalNews = await _db.News.CountAsync();
        ViewBag.TotalApplications = await _db.Applications.CountAsync();
        ViewBag.PendingApplications = await _db.Applications.CountAsync(a => a.Status == ApplicationStatus.Pending);

        var recent = await _db.Applications
            .Include(a => a.Job)
            .OrderByDescending(a => a.AppliedAt)
            .Take(6)
            .ToListAsync();
        return View(recent);
    }
}
