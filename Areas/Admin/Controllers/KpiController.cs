using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Areas.Admin.Controllers;

// Monthly KPI: the team overview for administrators, a personal page for everyone.
public class KpiController : PortalControllerBase
{
    private readonly AppDbContext _db;
    private readonly KpiService _kpi;

    public KpiController(AppDbContext db, KpiService kpi)
    {
        _db = db;
        _kpi = kpi;
    }

    public async Task<IActionResult> Index(string? period)
    {
        if (!IsAdmin) return RedirectToAction(nameof(Person), new { period });
        var month = KpiService.MonthStart(period);
        ViewBag.Month = month;
        return View(await _kpi.ForPeriodAsync(month));
    }

    // One person's KPI (staff: always themselves)
    public async Task<IActionResult> Person(int? id, string? period)
    {
        var userId = IsAdmin && id != null ? id.Value : CurrentUserId;
        var month = KpiService.MonthStart(period);
        var kpi = (await _kpi.ForPeriodAsync(month, userId)).FirstOrDefault();
        if (kpi == null) return NotFound();

        ViewBag.Month = month;
        ViewBag.Tasks = await _db.WorkTasks.AsNoTracking()
            .Where(t => t.AssigneeId == userId && t.DueDate >= month && t.DueDate < month.AddMonths(1))
            .OrderBy(t => t.DueDate)
            .ToListAsync();
        return View(kpi);
    }

    [HttpPost, Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> AddTarget(int userId, string period, string? name, string? unit, string? targetValue, int weight = 1)
    {
        var month = KpiService.MonthStart(period);
        if (!await _db.AdminUsers.AnyAsync(u => u.Id == userId)) return NotFound();
        var target = ParseNumber(targetValue);
        if (string.IsNullOrWhiteSpace(name) || target is not > 0)
        {
            FlashError("Chỉ tiêu cần có tên và mục tiêu lớn hơn 0.");
        }
        else
        {
            _db.KpiTargets.Add(new KpiTarget
            {
                UserId = userId,
                Period = month.ToString("yyyy-MM"),
                Name = name.Trim(),
                Unit = unit?.Trim(),
                TargetValue = target.Value,
                Weight = Math.Clamp(weight, 1, 10),
            });
            await _db.SaveChangesAsync();
            Flash("Đã thêm chỉ tiêu.");
        }
        return RedirectToAction(nameof(Person), new { id = userId, period = month.ToString("yyyy-MM") });
    }

    // Administrators edit everything; staff only enter the actual figure of their own targets
    [HttpPost]
    public async Task<IActionResult> UpdateTarget(int id, string? actualValue, string? name, string? unit, string? targetValue, int? weight)
    {
        var target = await _db.KpiTargets.FindAsync(id);
        if (target == null) return NotFound();
        if (!IsAdmin && target.UserId != CurrentUserId) return Forbid();

        target.ActualValue = Math.Max(0, ParseNumber(actualValue) ?? target.ActualValue);
        if (IsAdmin)
        {
            if (!string.IsNullOrWhiteSpace(name)) target.Name = name.Trim();
            target.Unit = unit?.Trim();
            if (ParseNumber(targetValue) is decimal t and > 0) target.TargetValue = t;
            if (weight != null) target.Weight = Math.Clamp(weight.Value, 1, 10);
        }
        await _db.SaveChangesAsync();
        Flash("Đã cập nhật chỉ tiêu.");
        return RedirectToAction(nameof(Person), new { id = target.UserId, period = target.Period });
    }

    [HttpPost, Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> DeleteTarget(int id)
    {
        var target = await _db.KpiTargets.FindAsync(id);
        if (target == null) return NotFound();
        _db.KpiTargets.Remove(target);
        await _db.SaveChangesAsync();
        Flash("Đã xóa chỉ tiêu.");
        return RedirectToAction(nameof(Person), new { id = target.UserId, period = target.Period });
    }

    // Number inputs send "12.5"; read them the same way whatever the page language (in Vietnamese "." groups thousands)
    private static decimal? ParseNumber(string? s) =>
        decimal.TryParse(s?.Trim().Replace(',', '.'), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : null;

    // Start a month from last month's targets (actual figures reset to 0)
    [HttpPost, Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> CopyTargets(int userId, string period)
    {
        var month = KpiService.MonthStart(period);
        var to = month.ToString("yyyy-MM");
        var from = month.AddMonths(-1).ToString("yyyy-MM");
        var previous = await _db.KpiTargets.AsNoTracking().Where(k => k.UserId == userId && k.Period == from).ToListAsync();
        var existing = await _db.KpiTargets.Where(k => k.UserId == userId && k.Period == to).Select(k => k.Name).ToListAsync();
        var added = 0;
        foreach (var k in previous.Where(k => !existing.Contains(k.Name)))
        {
            _db.KpiTargets.Add(new KpiTarget { UserId = userId, Period = to, Name = k.Name, Unit = k.Unit, TargetValue = k.TargetValue, Weight = k.Weight });
            added++;
        }
        await _db.SaveChangesAsync();
        if (added > 0) Flash($"Đã chép {added} chỉ tiêu từ tháng trước."); else FlashError("Tháng trước không có chỉ tiêu nào để chép.");
        return RedirectToAction(nameof(Person), new { id = userId, period = to });
    }
}
