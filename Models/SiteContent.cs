using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models;

// An admin override for one piece of home page text (see Services/SiteContentService for the list of keys).
// Empty values fall back to the built-in text.
public class SiteText
{
    [Key]
    [MaxLength(100)]
    public string Key { get; set; } = "";
    public string? Vi { get; set; }
    public string? En { get; set; }
}

// A photo in the home page "Life at NNG" slider
public class HomeSlide
{
    [Key]
    public int Id { get; set; }

    [Display(Name = "Ảnh")]
    public string ImageUrl { get; set; } = "";

    [Display(Name = "Nhãn")]
    [Required(ErrorMessage = "Vui lòng nhập nhãn")]
    public string Tag { get; set; } = "";

    [Display(Name = "Tiêu đề")]
    [Required(ErrorMessage = "Vui lòng nhập tiêu đề")]
    public string Title { get; set; } = "";

    [Display(Name = "Mô tả")]
    public string Description { get; set; } = "";

    [Display(Name = "Tag (English)")]
    public string? TagEn { get; set; }

    [Display(Name = "Title (English)")]
    public string? TitleEn { get; set; }

    [Display(Name = "Description (English)")]
    public string? DescriptionEn { get; set; }

    [Display(Name = "Thứ tự")]
    public int SortOrder { get; set; }

    [Display(Name = "Hiển thị")]
    public bool IsActive { get; set; } = true;
}

// A visitor question the chat assistant could not answer — shown to admins so they can add an FAQ
public class ChatQuestion
{
    [Key]
    public int Id { get; set; }
    [MaxLength(300)]
    public string Text { get; set; } = "";
    [MaxLength(300)]
    public string NormalizedText { get; set; } = "";
    [MaxLength(5)]
    public string Lang { get; set; } = "vi";
    public int Count { get; set; } = 1;
    public DateTime FirstAskedAt { get; set; } = DateTime.Now;
    public DateTime LastAskedAt { get; set; } = DateTime.Now;
    public bool IsResolved { get; set; }
}
