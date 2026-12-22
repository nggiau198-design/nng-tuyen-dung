using Microsoft.AspNetCore.Mvc;
using WebApplication1.Services;

namespace WebApplication1.Areas.Admin.Controllers;

// Home page texts and figures (VI + EN). Slider photos are managed by SlidesController.
public class HomeContentController : AdminControllerBase
{
    private readonly SiteContentService _content;
    public HomeContentController(SiteContentService content) => _content = content;

    public IActionResult Index() => View(_content);

    [HttpPost]
    public async Task<IActionResult> Index(IFormCollection form)
    {
        var values = SiteContentService.Fields.ToDictionary(
            f => f.Key,
            f => ((string?)form[$"vi[{f.Key}]"], (string?)form[$"en[{f.Key}]"]));
        await _content.SaveAsync(values);
        Flash("Đã lưu nội dung trang chủ.");
        return RedirectToAction(nameof(Index));
    }
}
