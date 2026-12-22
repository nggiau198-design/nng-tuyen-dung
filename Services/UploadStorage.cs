namespace WebApplication1.Services;

// Stores uploaded files. CVs go to App_Data (not publicly reachable, served only to admins);
// news images go to wwwroot/uploads/news so the public site can show them.
public class UploadStorage
{
    public static readonly string[] CvExtensions = { ".pdf", ".doc", ".docx" };
    public static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
    public const long MaxCvBytes = 10 * 1024 * 1024;
    public const long MaxImageBytes = 5 * 1024 * 1024;

    private const string NewsImagePrefix = "/uploads/news/";
    private readonly IWebHostEnvironment _env;

    public UploadStorage(IWebHostEnvironment env) => _env = env;

    private string CvDir => Path.Combine(_env.ContentRootPath, "App_Data", "cv");
    private string NewsImageDir => Path.Combine(_env.WebRootPath, "uploads", "news");

    public static bool HasExtension(IFormFile file, string[] allowed) =>
        allowed.Contains(Path.GetExtension(file.FileName).ToLowerInvariant());

    /// <summary>Saves a CV and returns the stored path ("cv/&lt;file&gt;").</summary>
    public async Task<string> SaveCvAsync(IFormFile file)
    {
        Directory.CreateDirectory(CvDir);
        var name = Guid.NewGuid() + Path.GetExtension(file.FileName).ToLowerInvariant();
        await using var s = File.Create(Path.Combine(CvDir, name));
        await file.CopyToAsync(s);
        return $"cv/{name}";
    }

    /// <summary>Physical path of a stored CV, or null if missing. Older CVs were saved under wwwroot/uploads.</summary>
    public string? ResolveCv(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored)) return null;
        var name = Path.GetFileName(stored);
        var path = stored.StartsWith("/uploads/")
            ? Path.Combine(_env.WebRootPath, "uploads", name)
            : Path.Combine(CvDir, name);
        return File.Exists(path) ? path : null;
    }

    public void DeleteCv(string? stored)
    {
        var path = ResolveCv(stored);
        if (path != null) File.Delete(path);
    }

    /// <summary>Saves a news image and returns its public URL.</summary>
    public async Task<string> SaveNewsImageAsync(IFormFile file)
    {
        Directory.CreateDirectory(NewsImageDir);
        var name = Guid.NewGuid() + Path.GetExtension(file.FileName).ToLowerInvariant();
        await using var s = File.Create(Path.Combine(NewsImageDir, name));
        await file.CopyToAsync(s);
        return NewsImagePrefix + name;
    }

    private const string SlideImagePrefix = "/uploads/slides/";
    private string SlideImageDir => Path.Combine(_env.WebRootPath, "uploads", "slides");

    /// <summary>Saves a home page slider photo and returns its public URL.</summary>
    public async Task<string> SaveSlideImageAsync(IFormFile file)
    {
        Directory.CreateDirectory(SlideImageDir);
        var name = Guid.NewGuid() + Path.GetExtension(file.FileName).ToLowerInvariant();
        await using var s = File.Create(Path.Combine(SlideImageDir, name));
        await file.CopyToAsync(s);
        return SlideImagePrefix + name;
    }

    /// <summary>Deletes a slider photo only if it was uploaded through the admin (the built-in /img photos stay).</summary>
    public void DeleteSlideImage(string? url)
    {
        if (string.IsNullOrEmpty(url) || !url.StartsWith(SlideImagePrefix)) return;
        var path = Path.Combine(SlideImageDir, Path.GetFileName(url));
        if (File.Exists(path)) File.Delete(path);
    }

    /// <summary>Deletes a news image only if it was uploaded through the admin (leaves external/static URLs alone).</summary>
    public void DeleteNewsImage(string? url)
    {
        if (string.IsNullOrEmpty(url) || !url.StartsWith(NewsImagePrefix)) return;
        var path = Path.Combine(NewsImageDir, Path.GetFileName(url));
        if (File.Exists(path)) File.Delete(path);
    }
}
