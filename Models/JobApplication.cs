using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models;

public class JobApplication
{
    [Key]
    public int Id { get; set; }
    public int JobId { get; set; }
    public Job? Job { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string CvFilePath { get; set; } = "";
    public string Status { get; set; } = ApplicationStatus.Pending;
    public DateTime AppliedAt { get; set; } = DateTime.Now;

    // Recruiter's own notes and 0–5 star rating (0 = not rated)
    public string? Note { get; set; }
    public int Rating { get; set; }
}

public static class ApplicationStatus
{
    public const string Pending = "Chờ xét";
    public static readonly string[] All = { Pending, "Đã liên hệ", "Phỏng vấn", "Đạt", "Không đạt" };
}