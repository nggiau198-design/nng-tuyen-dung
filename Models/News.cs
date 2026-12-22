using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models;

public class News
{
    [Key]
    public int Id { get; set; }

    [Display(Name = "Tiêu đề")]
    [Required(ErrorMessage = "Vui lòng nhập tiêu đề")]
    public string Title { get; set; } = "";

    [Display(Name = "Tóm tắt")]
    [Required(ErrorMessage = "Vui lòng nhập tóm tắt")]
    public string Summary { get; set; } = "";

    [Display(Name = "Nội dung")]
    [Required(ErrorMessage = "Vui lòng nhập nội dung")]
    public string Content { get; set; } = "";

    // Optional English versions; the site falls back to the Vietnamese text when empty
    [Display(Name = "Tiêu đề (English)")]
    public string? TitleEn { get; set; }

    [Display(Name = "Tóm tắt (English)")]
    public string? SummaryEn { get; set; }

    [Display(Name = "Nội dung (English)")]
    public string? ContentEn { get; set; }

    [Display(Name = "Ảnh bìa")]
    public string ThumbnailUrl { get; set; } = "";

    [Display(Name = "Ngày đăng")]
    public DateTime PublishedAt { get; set; } = DateTime.Now;

    [Display(Name = "Hiển thị")]
    public bool IsPublished { get; set; } = true;
}
