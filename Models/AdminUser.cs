using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models;

// An account for the internal portal (/Admin): administrators manage everything,
// staff only see their own tasks and KPI.
public class AdminUser
{
    [Key]
    public int Id { get; set; }

    [Display(Name = "Tên đăng nhập")]
    public string Username { get; set; } = "";

    public string PasswordHash { get; set; } = "";

    [Display(Name = "Họ tên")]
    public string FullName { get; set; } = "";

    [Display(Name = "Email")]
    public string? Email { get; set; }

    [Display(Name = "Phòng ban")]
    public string? Department { get; set; }

    [Display(Name = "Vai trò")]
    public string Role { get; set; } = Roles.Staff;

    [Display(Name = "Đang hoạt động")]
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public string DisplayName => string.IsNullOrWhiteSpace(FullName) ? Username : FullName;
}

public static class Roles
{
    public const string Admin = "Admin";
    public const string Staff = "Staff";

    public static string Label(string role) => role == Admin ? "Quản trị" : "Nhân viên";
}
