using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models;

public class Job
{
    [Key]
    public int Id { get; set; }

    [Display(Name = "Vị trí tuyển dụng")]
    [Required(ErrorMessage = "Vui lòng nhập vị trí tuyển dụng")]
    public string Title { get; set; } = "";

    [Display(Name = "Phòng ban")]
    [Required(ErrorMessage = "Vui lòng nhập phòng ban")]
    public string Department { get; set; } = "";

    [Display(Name = "Địa điểm")]
    [Required(ErrorMessage = "Vui lòng nhập địa điểm")]
    public string Location { get; set; } = "";

    [Display(Name = "Mức lương")]
    [Required(ErrorMessage = "Vui lòng nhập mức lương")]
    public string SalaryRange { get; set; } = "";

    [Display(Name = "Mô tả công việc")]
    [Required(ErrorMessage = "Vui lòng nhập mô tả công việc")]
    public string Description { get; set; } = "";

    [Display(Name = "Yêu cầu")]
    [Required(ErrorMessage = "Vui lòng nhập yêu cầu")]
    public string Requirements { get; set; } = "";

    // Optional English versions; the site falls back to the Vietnamese text when empty
    [Display(Name = "Vị trí (English)")]
    public string? TitleEn { get; set; }

    [Display(Name = "Mức lương (English)")]
    public string? SalaryRangeEn { get; set; }

    [Display(Name = "Mô tả công việc (English)")]
    public string? DescriptionEn { get; set; }

    [Display(Name = "Yêu cầu (English)")]
    public string? RequirementsEn { get; set; }

    [Display(Name = "Hạn nộp")]
    [DataType(DataType.Date)]
    public DateTime Deadline { get; set; }

    [Display(Name = "Đang tuyển")]
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
