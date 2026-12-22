using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Localization;
using WebApplication1.Models;

namespace WebApplication1.Services;

/// <summary>One editable piece of home page text. DefaultVi is the built-in text (and its SharedResource key).</summary>
public record ContentField(string Key, string Group, string Label, string DefaultVi, bool Multiline = false, bool Translatable = true);

// Home page texts that admins can override per language. Anything left empty uses the built-in text,
// so the site looks exactly as before until someone edits it.
public class SiteContentService
{
    private const string CacheKey = "site-texts";

    public static readonly ContentField[] Fields =
    {
        new("hero.eyebrow", "Phần đầu trang", "Dòng nhỏ phía trên", "Cơ hội nghề nghiệp 2026"),
        new("hero.line1", "Phần đầu trang", "Tiêu đề — dòng 1", "Xây dựng"),
        new("hero.line2", "Phần đầu trang", "Tiêu đề — dòng 2 (chữ màu)", "sự nghiệp"),
        new("hero.line3", "Phần đầu trang", "Tiêu đề — dòng 3", "cùng chúng tôi"),
        new("hero.sub", "Phần đầu trang", "Đoạn giới thiệu", "Công ty NNG — môi trường làm việc năng động, chính sách đãi ngộ hấp dẫn và lộ trình thăng tiến rõ ràng.", Multiline: true),

        new("stat1.value", "Con số", "Số liệu 1", "500+", Translatable: false),
        new("stat1.label", "Con số", "Nhãn 1", "Nhân viên toàn quốc"),
        new("stat2.value", "Con số", "Số liệu 2", "15+", Translatable: false),
        new("stat2.label", "Con số", "Nhãn 2", "Năm kinh nghiệm"),
        new("stat3.value", "Con số", "Số liệu 3", "50+", Translatable: false),
        new("stat3.label", "Con số", "Nhãn 3", "Dự án hoàn thành"),
        new("stat4.value", "Con số", "Số liệu 4", "10+", Translatable: false),
        new("stat4.label", "Con số", "Nhãn 4", "Văn phòng"),
        new("stat5.value", "Con số", "Số liệu 5", "98%", Translatable: false),
        new("stat5.label", "Con số", "Nhãn 5", "Nhân viên hài lòng"),

        new("feat1.title", "Tại sao chọn chúng tôi", "Thẻ 1 — tiêu đề", "Thu nhập cạnh tranh"),
        new("feat1.desc", "Tại sao chọn chúng tôi", "Thẻ 1 — mô tả", "Lương thưởng hấp dẫn, review 2 lần/năm, thưởng hiệu suất và các phúc lợi bổ sung.", Multiline: true),
        new("feat2.title", "Tại sao chọn chúng tôi", "Thẻ 2 — tiêu đề", "Sức khỏe & Phúc lợi"),
        new("feat2.desc", "Tại sao chọn chúng tôi", "Thẻ 2 — mô tả", "Bảo hiểm sức khỏe cao cấp, khám sức khỏe định kỳ, nghỉ phép linh hoạt.", Multiline: true),
        new("feat3.title", "Tại sao chọn chúng tôi", "Thẻ 3 — tiêu đề", "Phát triển sự nghiệp"),
        new("feat3.desc", "Tại sao chọn chúng tôi", "Thẻ 3 — mô tả", "Đào tạo chuyên sâu, lộ trình thăng tiến rõ ràng, cơ hội làm việc quốc tế.", Multiline: true),

        new("reason1", "Lý do gia nhập", "Ý 1", "Làm việc hybrid linh hoạt, work-life balance thực sự"),
        new("reason2", "Lý do gia nhập", "Ý 2", "Team building, du lịch hàng năm trong và ngoài nước"),
        new("reason3", "Lý do gia nhập", "Ý 3", "Đồng nghiệp thân thiện, văn hóa cởi mở đa dạng"),
        new("reason4", "Lý do gia nhập", "Ý 4", "Văn phòng hiện đại, trang thiết bị đầy đủ"),
        new("reason5", "Lý do gia nhập", "Ý 5", "Môi trường quốc tế, tôn trọng sự khác biệt"),

        new("step1.title", "Quy trình ứng tuyển", "Bước 1 — tiêu đề", "Nộp hồ sơ online"),
        new("step1.desc", "Quy trình ứng tuyển", "Bước 1 — mô tả", "Chọn vị trí phù hợp và gửi CV chỉ trong 1 phút."),
        new("step2.title", "Quy trình ứng tuyển", "Bước 2 — tiêu đề", "Sàng lọc & liên hệ"),
        new("step2.desc", "Quy trình ứng tuyển", "Bước 2 — mô tả", "Bộ phận tuyển dụng phản hồi trong vòng 3–5 ngày làm việc."),
        new("step3.title", "Quy trình ứng tuyển", "Bước 3 — tiêu đề", "Phỏng vấn"),
        new("step3.desc", "Quy trình ứng tuyển", "Bước 3 — mô tả", "Trao đổi cùng quản lý trực tiếp, online hoặc tại văn phòng."),
        new("step4.title", "Quy trình ứng tuyển", "Bước 4 — tiêu đề", "Nhận offer & Onboarding"),
        new("step4.desc", "Quy trình ứng tuyển", "Bước 4 — mô tả", "Chào mừng bạn trở thành một phần của đội ngũ NNG."),

        new("cta.title", "Kêu gọi cuối trang", "Tiêu đề", "Sẵn sàng gia nhập?"),
        new("cta.sub", "Kêu gọi cuối trang", "Mô tả", "Khám phá các vị trí đang tuyển dụng và nộp hồ sơ ngay hôm nay."),
    };

    private static readonly Dictionary<string, ContentField> FieldMap = Fields.ToDictionary(f => f.Key);

    private readonly AppDbContext _db;
    private readonly IMemoryCache _cache;
    private readonly IStringLocalizer<SharedResource> _l;

    public SiteContentService(AppDbContext db, IMemoryCache cache, IStringLocalizer<SharedResource> l)
    {
        _db = db;
        _cache = cache;
        _l = l;
    }

    /// <summary>Text for the current language: admin override if set, otherwise the built-in (translated) default.</summary>
    public string this[string key] => Get(key);

    public string Get(string key)
    {
        if (!FieldMap.TryGetValue(key, out var field)) return key;
        if (Overrides().TryGetValue(key, out var t))
        {
            var value = field.Translatable && Lang.IsEnglish ? t.En : t.Vi;
            if (!string.IsNullOrWhiteSpace(value)) return value.Trim();
        }
        return field.Translatable ? _l[field.DefaultVi] : field.DefaultVi;
    }

    /// <summary>The English built-in default (shown as a hint in the admin form).</summary>
    public string DefaultEn(ContentField field)
    {
        if (!field.Translatable) return field.DefaultVi;
        var previous = System.Globalization.CultureInfo.CurrentUICulture;
        try
        {
            System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo("en");
            return _l[field.DefaultVi];
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentUICulture = previous;
        }
    }

    /// <summary>"500+" → (500, "+") for the count-up animation; null when the value isn't a number.</summary>
    public static (int Number, string Suffix)? SplitNumber(string value)
    {
        var m = Regex.Match(value.Trim(), @"^(\d{1,9})(\D{0,8})$");
        return m.Success ? (int.Parse(m.Groups[1].Value), m.Groups[2].Value) : null;
    }

    public IReadOnlyDictionary<string, SiteText> Overrides() =>
        _cache.GetOrCreate(CacheKey, e =>
        {
            e.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
            return (IReadOnlyDictionary<string, SiteText>)_db.SiteTexts.AsNoTracking().ToDictionary(t => t.Key);
        })!;

    /// <summary>Saves the submitted values (empty = use default) and refreshes the cache.</summary>
    public async Task SaveAsync(IDictionary<string, (string? Vi, string? En)> values)
    {
        var existing = await _db.SiteTexts.ToDictionaryAsync(t => t.Key);
        foreach (var field in Fields)
        {
            values.TryGetValue(field.Key, out var v);
            var vi = string.IsNullOrWhiteSpace(v.Vi) ? null : v.Vi.Trim();
            var en = !field.Translatable || string.IsNullOrWhiteSpace(v.En) ? null : v.En.Trim();
            existing.TryGetValue(field.Key, out var row);

            if (vi == null && en == null)
            {
                if (row != null) _db.SiteTexts.Remove(row);
            }
            else if (row == null)
            {
                _db.SiteTexts.Add(new SiteText { Key = field.Key, Vi = vi, En = en });
            }
            else
            {
                row.Vi = vi;
                row.En = en;
            }
        }
        await _db.SaveChangesAsync();
        _cache.Remove(CacheKey);
    }
}
