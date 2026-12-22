using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Areas.Admin.Controllers;

// Photos of the home page "Life at NNG" slider
public class SlidesController : AdminControllerBase
{
    private const string EditableFields = "Tag,Title,Description,TagEn,TitleEn,DescriptionEn,SortOrder,IsActive";
    private readonly AppDbContext _db;
    private readonly UploadStorage _storage;

    public SlidesController(AppDbContext db, UploadStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    public async Task<IActionResult> Index() =>
        View(await _db.HomeSlides.OrderBy(s => s.SortOrder).ThenBy(s => s.Id).ToListAsync());

    public async Task<IActionResult> Create()
    {
        var next = (await _db.HomeSlides.MaxAsync(s => (int?)s.SortOrder) ?? 0) + 1;
        return View("Form", new HomeSlide { SortOrder = next, IsActive = true });
    }

    [HttpPost]
    public async Task<IActionResult> Create([Bind(EditableFields)] HomeSlide input, IFormFile? imageFile)
    {
        if (imageFile is not { Length: > 0 }) ModelState.AddModelError(nameof(HomeSlide.ImageUrl), "Vui lòng chọn ảnh");
        ValidateImage(imageFile);
        if (!ModelState.IsValid) return View("Form", input);

        input.ImageUrl = await _storage.SaveSlideImageAsync(imageFile!);
        input.Description ??= "";
        _db.HomeSlides.Add(input);
        await _db.SaveChangesAsync();
        Flash("Đã thêm ảnh vào slider.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var slide = await _db.HomeSlides.FindAsync(id);
        return slide == null ? NotFound() : View("Form", slide);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, [Bind(EditableFields)] HomeSlide input, IFormFile? imageFile)
    {
        var slide = await _db.HomeSlides.FindAsync(id);
        if (slide == null) return NotFound();
        ValidateImage(imageFile);
        if (!ModelState.IsValid)
        {
            input.Id = id;
            input.ImageUrl = slide.ImageUrl;
            return View("Form", input);
        }

        var oldImage = slide.ImageUrl;
        if (imageFile is { Length: > 0 }) slide.ImageUrl = await _storage.SaveSlideImageAsync(imageFile);
        slide.Tag = input.Tag;
        slide.Title = input.Title;
        slide.Description = input.Description ?? "";
        slide.TagEn = input.TagEn;
        slide.TitleEn = input.TitleEn;
        slide.DescriptionEn = input.DescriptionEn;
        slide.SortOrder = input.SortOrder;
        slide.IsActive = input.IsActive;
        await _db.SaveChangesAsync();
        if (oldImage != slide.ImageUrl) _storage.DeleteSlideImage(oldImage);
        Flash("Đã lưu ảnh slider.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var slide = await _db.HomeSlides.FindAsync(id);
        if (slide == null) return NotFound();
        slide.IsActive = !slide.IsActive;
        await _db.SaveChangesAsync();
        Flash(slide.IsActive ? "Đã hiện ảnh trên trang chủ." : "Đã ẩn ảnh khỏi trang chủ.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var slide = await _db.HomeSlides.FindAsync(id);
        if (slide == null) return NotFound();
        _db.HomeSlides.Remove(slide);
        await _db.SaveChangesAsync();
        _storage.DeleteSlideImage(slide.ImageUrl);
        Flash("Đã xóa ảnh khỏi slider.");
        return RedirectToAction(nameof(Index));
    }

    private void ValidateImage(IFormFile? file)
    {
        if (file is not { Length: > 0 }) return;
        if (!UploadStorage.HasExtension(file, UploadStorage.ImageExtensions))
            ModelState.AddModelError(nameof(HomeSlide.ImageUrl), "Ảnh phải là JPG, PNG, WEBP hoặc GIF");
        else if (file.Length > UploadStorage.MaxImageBytes)
            ModelState.AddModelError(nameof(HomeSlide.ImageUrl), "Ảnh tối đa 5 MB");
    }
}
