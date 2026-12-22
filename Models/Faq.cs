using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models;

// A question/answer the chat assistant can give. Keywords (both languages, comma-separated) drive matching.
public class Faq
{
    [Key]
    public int Id { get; set; }

    [Display(Name = "Câu hỏi")]
    [Required(ErrorMessage = "Vui lòng nhập câu hỏi")]
    public string Question { get; set; } = "";

    [Display(Name = "Câu trả lời")]
    [Required(ErrorMessage = "Vui lòng nhập câu trả lời")]
    public string Answer { get; set; } = "";

    [Display(Name = "Question (English)")]
    public string? QuestionEn { get; set; }

    [Display(Name = "Answer (English)")]
    public string? AnswerEn { get; set; }

    [Display(Name = "Từ khóa")]
    public string Keywords { get; set; } = "";

    [Display(Name = "Thứ tự")]
    public int SortOrder { get; set; }

    [Display(Name = "Đang dùng")]
    public bool IsActive { get; set; } = true;
}
