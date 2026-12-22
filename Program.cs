using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Threading.RateLimiting;
using WebApplication1.Models;
using WebApplication1.Services;

var builder = WebApplication.CreateBuilder(args);

// Passwords and API keys live in appsettings.Secrets.json, which is not committed to Git
// (copy appsettings.Secrets.example.json to create it)
builder.Configuration.AddJsonFile("appsettings.Secrets.json", optional: true, reloadOnChange: true);

// Đăng ký DbContext — đọc connection string từ appsettings.json
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlServer(
        builder.Configuration.GetConnectionString("Default")));

// Translations: Resources/SharedResource.en.resx, embedded as "WebApplication1.SharedResource" (named after the class next to it)
builder.Services.AddLocalization();
// Only explicit [Required] attributes validate (e.g. News.ThumbnailUrl may be empty)
builder.Services.AddControllersWithViews(opt =>
    {
        opt.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
        // Expired form token → back to the form with a message, not a blank 400 page
        opt.Filters.Add<AntiforgeryFailureFilter>();
    })
    .AddViewLocalization()
    .AddDataAnnotationsLocalization();

builder.Services.Configure<RequestLocalizationOptions>(opt =>
{
    var supported = new[] {
        new CultureInfo("vi"),
        new CultureInfo("en")
    };
    opt.DefaultRequestCulture = new RequestCulture("vi");
    opt.SupportedCultures = supported;
    opt.SupportedUICultures = supported;
});

// Đăng nhập trang quản trị bằng cookie
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opt =>
    {
        opt.LoginPath = "/Admin/Account/Login";
        opt.LogoutPath = "/Admin/Account/Logout";
        opt.AccessDeniedPath = "/Admin/Account/Denied";
        opt.Cookie.Name = "NNG.Admin";
        opt.Cookie.HttpOnly = true;
        opt.Cookie.SameSite = SameSiteMode.Strict;
        opt.ExpireTimeSpan = TimeSpan.FromHours(8);
        opt.SlidingExpiration = true;
    });

// Chống dò mật khẩu: tối đa 10 lần đăng nhập / 5 phút / IP
builder.Services.AddRateLimiter(opt =>
{
    opt.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    opt.OnRejected = async (ctx, token) =>
    {
        ctx.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await ctx.HttpContext.Response.WriteAsync("Bạn đã thử đăng nhập quá nhiều lần. Vui lòng thử lại sau 5 phút.", token);
    };
    opt.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(5) }));
    // Chat: 20 questions / minute / IP
    opt.AddPolicy("chat", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
});

builder.Services.AddSingleton<UploadStorage>();
// Chat assistant: FAQ + job search; Claude answers too when an API key is configured
builder.Services.AddSingleton<ClaudeChat>();
builder.Services.AddScoped<ChatbotService>();
// Editable home page texts (cached)
builder.Services.AddMemoryCache();
builder.Services.AddScoped<SiteContentService>();
// Tasks & monthly KPI
builder.Services.AddScoped<KpiService>();
builder.Services.AddScoped<IPasswordHasher<AdminUser>, PasswordHasher<AdminUser>>();

var app = builder.Build();

// Cập nhật database và tạo tài khoản admin đầu tiên nếu chưa có
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    if (!db.AdminUsers.Any())
    {
        var username = app.Configuration["Admin:DefaultUsername"] ?? "admin";
        var password = app.Configuration["Admin:DefaultPassword"];
        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("Thiếu Admin:DefaultPassword trong appsettings.json để tạo tài khoản quản trị đầu tiên.");

        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<AdminUser>>();
        var admin = new AdminUser { Username = username, FullName = "Quản trị viên", Role = Roles.Admin };
        admin.PasswordHash = hasher.HashPassword(admin, password);
        db.AdminUsers.Add(admin);
        db.SaveChanges();
        app.Logger.LogWarning("Đã tạo tài khoản quản trị '{User}'. Hãy đăng nhập /Admin và đổi mật khẩu.", username);
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseRequestLocalization();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "admin",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
