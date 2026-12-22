using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Areas.Admin.Models;
using WebApplication1.Models;

namespace WebApplication1.Areas.Admin.Controllers;

// Accounts for administrators and staff. Accounts are locked instead of deleted so their task history stays.
public class UsersController : AdminControllerBase
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher<AdminUser> _hasher;

    public UsersController(AppDbContext db, IPasswordHasher<AdminUser> hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    public async Task<IActionResult> Index()
    {
        var users = await _db.AdminUsers.AsNoTracking()
            .OrderByDescending(u => u.IsActive).ThenBy(u => u.Role).ThenBy(u => u.FullName)
            .ToListAsync();
        ViewBag.OpenTasks = await _db.WorkTasks
            .Where(t => t.Status != WorkStatus.Done)
            .GroupBy(t => t.AssigneeId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
        return View(users);
    }

    public IActionResult Create() => View("Form", new UserFormModel { Role = Roles.Staff, IsActive = true });

    [HttpPost]
    public async Task<IActionResult> Create(UserFormModel input)
    {
        input.Username = input.Username?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(input.Password) || input.Password.Length < 8)
            ModelState.AddModelError(nameof(input.Password), "Mật khẩu cần ít nhất 8 ký tự");
        if (await _db.AdminUsers.AnyAsync(u => u.Username == input.Username))
            ModelState.AddModelError(nameof(input.Username), "Tên đăng nhập đã có người dùng");
        if (!ModelState.IsValid) return View("Form", input);

        var user = new AdminUser
        {
            Username = input.Username,
            FullName = input.FullName.Trim(),
            Email = input.Email?.Trim(),
            Department = input.Department?.Trim(),
            Role = input.Role == Roles.Admin ? Roles.Admin : Roles.Staff,
            IsActive = true,
        };
        user.PasswordHash = _hasher.HashPassword(user, input.Password!);
        _db.AdminUsers.Add(user);
        await _db.SaveChangesAsync();
        Flash($"Đã tạo tài khoản {user.DisplayName}.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var u = await _db.AdminUsers.FindAsync(id);
        if (u == null) return NotFound();
        return View("Form", new UserFormModel
        {
            Id = u.Id, Username = u.Username, FullName = u.FullName, Email = u.Email,
            Department = u.Department, Role = u.Role, IsActive = u.IsActive,
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, UserFormModel input)
    {
        var user = await _db.AdminUsers.FindAsync(id);
        if (user == null) return NotFound();
        input.Id = id;
        input.Username = user.Username; // not editable
        ModelState.Remove(nameof(input.Username));

        var role = input.Role == Roles.Admin ? Roles.Admin : Roles.Staff;
        if (id == CurrentUserId && (role != Roles.Admin || !input.IsActive))
            ModelState.AddModelError("", "Bạn không thể tự hạ quyền hoặc khóa tài khoản của chính mình.");
        else if (user.Role == Roles.Admin && (role != Roles.Admin || !input.IsActive) && !await HasAnotherActiveAdminAsync(id))
            ModelState.AddModelError("", "Phải còn ít nhất một quản trị viên đang hoạt động.");
        if (!string.IsNullOrEmpty(input.Password) && input.Password.Length < 8)
            ModelState.AddModelError(nameof(input.Password), "Mật khẩu cần ít nhất 8 ký tự");
        if (!ModelState.IsValid) return View("Form", input);

        user.FullName = input.FullName.Trim();
        user.Email = input.Email?.Trim();
        user.Department = input.Department?.Trim();
        user.Role = role;
        user.IsActive = input.IsActive;
        if (!string.IsNullOrEmpty(input.Password)) user.PasswordHash = _hasher.HashPassword(user, input.Password);
        await _db.SaveChangesAsync();
        Flash(string.IsNullOrEmpty(input.Password) ? "Đã lưu tài khoản." : "Đã lưu tài khoản và đặt mật khẩu mới.");
        return RedirectToAction(nameof(Index));
    }

    private Task<bool> HasAnotherActiveAdminAsync(int exceptId) =>
        _db.AdminUsers.AnyAsync(u => u.Id != exceptId && u.Role == Roles.Admin && u.IsActive);
}
