using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;

namespace WebApplication1.Controllers;

public class NewsController : Controller
{
    private readonly AppDbContext _db;
    public NewsController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var list = await _db.News
            .Where(n => n.IsPublished)
            .OrderByDescending(n => n.PublishedAt)
            .ToListAsync();
        return View(list);
    }

    public async Task<IActionResult> Detail(int id)
    {
        var n = await _db.News.FindAsync(id);
        if (n == null || !n.IsPublished) return NotFound();
        return View(n);
    }
}