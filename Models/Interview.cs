using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebApplication1.Models;

// One interview round with a candidate (a job application)
public class Interview
{
    [Key]
    public int Id { get; set; }

    [Display(Name = "Ứng viên")]
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn ứng viên")]
    public int ApplicationId { get; set; }
    public JobApplication? Application { get; set; }

    [Display(Name = "Bắt đầu")]
    public DateTime StartAt { get; set; }

    [Display(Name = "Thời lượng")]
    [Range(15, 480, ErrorMessage = "Thời lượng từ 15 phút đến 8 giờ")]
    public int DurationMinutes { get; set; } = 60;

    [Display(Name = "Vòng")]
    [Range(1, 10, ErrorMessage = "Vòng từ 1 đến 10")]
    public int Round { get; set; } = 1;

    [Display(Name = "Hình thức")]
    [MaxLength(20)]
    public string Mode { get; set; } = InterviewMode.Onsite;

    [Display(Name = "Địa điểm / link họp")]
    [MaxLength(300)]
    public string? Location { get; set; }

    [Display(Name = "Người phỏng vấn")]
    public int? InterviewerId { get; set; }
    public AdminUser? Interviewer { get; set; }

    [MaxLength(20)]
    public string Status { get; set; } = InterviewStatus.Scheduled;

    /// <summary>InterviewResult value once the interview took place, otherwise null.</summary>
    [MaxLength(20)]
    public string? Result { get; set; }

    [Display(Name = "Ghi chú chuẩn bị")]
    [MaxLength(2000)]
    public string? Note { get; set; }

    [Display(Name = "Nhận xét sau phỏng vấn")]
    [MaxLength(4000)]
    public string? Feedback { get; set; }

    public int CreatedById { get; set; }
    public AdminUser? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [NotMapped]
    public DateTime EndAt => StartAt.AddMinutes(DurationMinutes);

    /// <summary>The time has passed but nobody recorded what happened.</summary>
    [NotMapped]
    public bool NeedsResult => Status == InterviewStatus.Scheduled && EndAt < DateTime.Now;
}

public static class InterviewStatus
{
    public const string Scheduled = "Scheduled";
    public const string Done = "Done";
    public const string NoShow = "NoShow";
    public const string Cancelled = "Cancelled";
    public static readonly string[] All = { Scheduled, Done, NoShow, Cancelled };

    public static string Label(string s) => s switch
    {
        Scheduled => "Đã lên lịch",
        Done => "Đã phỏng vấn",
        NoShow => "Vắng mặt",
        Cancelled => "Đã hủy",
        _ => s,
    };
}

public static class InterviewMode
{
    public const string Onsite = "Onsite";
    public const string Online = "Online";
    public const string Phone = "Phone";
    public static readonly string[] All = { Onsite, Online, Phone };

    public static string Label(string m) => m switch
    {
        Onsite => "Trực tiếp",
        Online => "Online",
        Phone => "Điện thoại",
        _ => m,
    };

    public static string Icon(string m) => m switch
    {
        Online => "fa-video",
        Phone => "fa-phone",
        _ => "fa-building",
    };
}

public static class InterviewResult
{
    public const string Pass = "Pass";
    public const string Hold = "Hold";
    public const string Fail = "Fail";
    public static readonly string[] All = { Pass, Hold, Fail };

    public static string Label(string? r) => r switch
    {
        Pass => "Đạt",
        Hold => "Cân nhắc",
        Fail => "Không đạt",
        _ => "",
    };

    public static string Chip(string? r) => r switch
    {
        Pass => "chip-green",
        Hold => "chip-amber",
        Fail => "chip-pink",
        _ => "",
    };
}
