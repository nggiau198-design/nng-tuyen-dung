using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models;

// A piece of internal work assigned to one person
public class WorkTask
{
    [Key]
    public int Id { get; set; }

    [Display(Name = "Tên công việc")]
    [Required(ErrorMessage = "Vui lòng nhập tên công việc")]
    [MaxLength(200)]
    public string Title { get; set; } = "";

    [Display(Name = "Mô tả")]
    public string? Description { get; set; }

    [Display(Name = "Người thực hiện")]
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn người thực hiện")]
    public int AssigneeId { get; set; }
    public AdminUser? Assignee { get; set; }

    public int CreatedById { get; set; }
    public AdminUser? CreatedBy { get; set; }

    [Display(Name = "Độ ưu tiên")]
    [MaxLength(20)]
    public string Priority { get; set; } = WorkPriority.Normal;

    [MaxLength(20)]
    public string Status { get; set; } = WorkStatus.Todo;

    [Display(Name = "Tiến độ")]
    [Range(0, 100)]
    public int Progress { get; set; }

    [Display(Name = "Hạn hoàn thành")]
    [DataType(DataType.Date)]
    public DateTime DueDate { get; set; }

    [Display(Name = "Gắn với vị trí tuyển dụng")]
    public int? JobId { get; set; }
    public Job? Job { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    /// <summary>When the assignee reported it finished (used for on-time KPI).</summary>
    public DateTime? SubmittedAt { get; set; }
    /// <summary>When an administrator approved it.</summary>
    public DateTime? CompletedAt { get; set; }

    public List<TaskComment> Comments { get; set; } = new();

    public bool IsOverdue => Status != WorkStatus.Done && Status != WorkStatus.Review && DueDate.Date < DateTime.Today;
}

// A comment or an automatic note about a change (status, progress…)
public class TaskComment
{
    [Key]
    public int Id { get; set; }
    public int TaskId { get; set; }
    public WorkTask? Task { get; set; }
    public int AuthorId { get; set; }
    public AdminUser? Author { get; set; }
    [MaxLength(2000)]
    public string Text { get; set; } = "";
    /// <summary>true for system notes such as "moved to In progress".</summary>
    public bool IsEvent { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

// A numeric monthly target for one person, e.g. "Process 30 applications"
public class KpiTarget
{
    [Key]
    public int Id { get; set; }
    public int UserId { get; set; }
    public AdminUser? User { get; set; }

    /// <summary>Month as "yyyy-MM".</summary>
    [MaxLength(7)]
    public string Period { get; set; } = "";

    [Display(Name = "Chỉ tiêu")]
    [Required(ErrorMessage = "Vui lòng nhập tên chỉ tiêu")]
    [MaxLength(200)]
    public string Name { get; set; } = "";

    [Display(Name = "Đơn vị")]
    [MaxLength(30)]
    public string? Unit { get; set; }

    [Display(Name = "Mục tiêu")]
    public decimal TargetValue { get; set; }

    [Display(Name = "Thực tế")]
    public decimal ActualValue { get; set; }

    [Display(Name = "Trọng số")]
    [Range(1, 10)]
    public int Weight { get; set; } = 1;
}

public static class WorkStatus
{
    public const string Todo = "Todo";
    public const string InProgress = "InProgress";
    public const string Review = "Review";
    public const string Done = "Done";
    public static readonly string[] All = { Todo, InProgress, Review, Done };

    public static string Label(string s) => s switch
    {
        Todo => "Cần làm",
        InProgress => "Đang làm",
        Review => "Chờ duyệt",
        Done => "Hoàn thành",
        _ => s,
    };
}

public static class WorkPriority
{
    public const string Low = "Low";
    public const string Normal = "Normal";
    public const string High = "High";
    public const string Urgent = "Urgent";
    public static readonly string[] All = { Low, Normal, High, Urgent };

    public static string Label(string p) => p switch
    {
        Low => "Thấp",
        Normal => "Bình thường",
        High => "Cao",
        Urgent => "Khẩn cấp",
        _ => p,
    };

    /// <summary>KPI weight: more urgent work counts more.</summary>
    public static int Weight(string p) => p switch { Low => 1, High => 3, Urgent => 4, _ => 2 };
}
