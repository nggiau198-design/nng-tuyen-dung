using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Areas.Admin.Controllers;

public class NewsController : AdminControllerBase
{
    private const string EditableFields = "Title,Summary,Content,TitleEn,SummaryEn,ContentEn,ThumbnailUrl,PublishedAt,IsPublished";
    private readonly AppDbContext _db;
    private readonly UploadStorage _storage;

    public NewsController(AppDbContext db, UploadStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    public async Task<IActionResult> Index(string? q)
    {
        var news = _db.News.AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
            news = news.Where(n => n.Title.Contains(q) || n.Summary.Contains(q));
        ViewBag.Query = q;
        return View(await news.OrderByDescending(n => n.PublishedAt).ToListAsync());
    }

    public IActionResult Create() => View("Form", new News { PublishedAt = DateTime.Now, IsPublished = true });

    [HttpPost]
    public async Task<IActionResult> Create([Bind(EditableFields)] News input, IFormFile? thumbnailFile)
    {
        ValidateThumbnail(thumbnailFile);
        if (!ModelState.IsValid) return View("Form", input);

        if (thumbnailFile is { Length: > 0 })
            input.ThumbnailUrl = await _storage.SaveNewsImageAsync(thumbnailFile);
        input.ThumbnailUrl ??= "";

        _db.News.Add(input);
        await _db.SaveChangesAsync();
        Flash($"Đã đăng tin \"{input.Title}\".");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var news = await _db.News.FindAsync(id);
        return news == null ? NotFound() : View("Form", news);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, [Bind(EditableFields)] News input, IFormFile? thumbnailFile, bool removeThumbnail)
    {
        var news = await _db.News.FindAsync(id);
        if (news == null) return NotFound();

        ValidateThumbnail(thumbnailFile);
        if (!ModelState.IsValid)
        {
            input.Id = id;
            return View("Form", input);
        }

        var oldThumbnail = news.ThumbnailUrl;
        if (thumbnailFile is { Length: > 0 })
            news.ThumbnailUrl = await _storage.SaveNewsImageAsync(thumbnailFile);
        else if (removeThumbnail)
            news.ThumbnailUrl = "";
        else
            news.ThumbnailUrl = input.ThumbnailUrl ?? "";

        news.Title = input.Title;
        news.Summary = input.Summary;
        news.Content = input.Content;
        news.TitleEn = input.TitleEn;
        news.SummaryEn = input.SummaryEn;
        news.ContentEn = input.ContentEn;
        news.PublishedAt = input.PublishedAt;
        news.IsPublished = input.IsPublished;
        await _db.SaveChangesAsync();

        if (oldThumbnail != news.ThumbnailUrl) _storage.DeleteNewsImage(oldThumbnail);
        Flash($"Đã lưu \"{news.Title}\".");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> TogglePublished(int id)
    {
        var news = await _db.News.FindAsync(id);
        if (news == null) return NotFound();
        news.IsPublished = !news.IsPublished;
        await _db.SaveChangesAsync();
        Flash(news.IsPublished ? $"Đã hiển thị \"{news.Title}\"." : $"Đã ẩn \"{news.Title}\".");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var news = await _db.News.FindAsync(id);
        if (news == null) return NotFound();
        _db.News.Remove(news);
        await _db.SaveChangesAsync();
        _storage.DeleteNewsImage(news.ThumbnailUrl);
        Flash($"Đã xóa \"{news.Title}\".");
        return RedirectToAction(nameof(Index));
    }

    // Image upload for the rich-text editor; returns { url }
    [HttpPost]
    public async Task<IActionResult> UploadImage(IFormFile? file)
    {
        if (file is not { Length: > 0 }) return BadRequest(new { error = "Chưa chọn ảnh" });
        if (!UploadStorage.HasExtension(file, UploadStorage.ImageExtensions)) return BadRequest(new { error = "Chỉ nhận ảnh JPG, PNG, WEBP, GIF" });
        if (file.Length > UploadStorage.MaxImageBytes) return BadRequest(new { error = "Ảnh tối đa 5 MB" });
        return Json(new { url = await _storage.SaveNewsImageAsync(file) });
    }

    private void ValidateThumbnail(IFormFile? file)
    {
        if (file is not { Length: > 0 }) return;
        if (!UploadStorage.HasExtension(file, UploadStorage.ImageExtensions))
            ModelState.AddModelError(nameof(News.ThumbnailUrl), "Ảnh bìa phải là JPG, PNG, WEBP hoặc GIF");
        else if (file.Length > UploadStorage.MaxImageBytes)
            ModelState.AddModelError(nameof(News.ThumbnailUrl), "Ảnh bìa tối đa 5 MB");
    }
}
