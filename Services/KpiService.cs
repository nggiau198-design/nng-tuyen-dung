using System.Globalization;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;

namespace WebApplication1.Services;

public record TaskScore(int Total, int OnTime, int Late, int Missed, int Waiting, int Open, double? Score);
public record TargetScore(List<KpiTarget> Targets, double? Score);
public record UserKpi(AdminUser User, TaskScore Tasks, TargetScore Targets, double? Overall)
{
    public string Band => KpiService.Band(Overall);
}

// Monthly KPI = average of
//   • task score: tasks due that month, weighted by priority — approved on time 100%, approved late 50%,
//     past due and not approved 0%; tasks still open before their deadline (or waiting for review) don't count yet
//   • target score: weighted average of min(actual / target, 100%) over the month's numeric targets
// When only one part has data, it is the whole score.
public class KpiService
{
    private readonly AppDbContext _db;
    public KpiService(AppDbContext db) => _db = db;

    public static string CurrentPeriod => DateTime.Today.ToString("yyyy-MM");

    /// <summary>"2026-11" → first day of that month; invalid input → this month.</summary>
    public static DateTime MonthStart(string? period) =>
        DateTime.TryParseExact(period, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? d : new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

    public static string Band(double? score) => score switch
    {
        null => "Chưa có dữ liệu",
        >= 0.9 => "Xuất sắc",
        >= 0.75 => "Tốt",
        >= 0.5 => "Đạt",
        _ => "Cần cải thiện",
    };

    public static string BandClass(double? score) => score switch
    {
        null => "",
        >= 0.9 => "chip-green",
        >= 0.75 => "chip-violet",
        >= 0.5 => "chip-amber",
        _ => "chip-pink",
    };

    public async Task<List<UserKpi>> ForPeriodAsync(DateTime monthStart, int? userId = null)
    {
        var monthEnd = monthStart.AddMonths(1);
        var period = monthStart.ToString("yyyy-MM");

        var users = await _db.AdminUsers.AsNoTracking()
            .Where(u => userId == null ? u.IsActive && u.Role == Roles.Staff : u.Id == userId)
            .OrderBy(u => u.FullName).ThenBy(u => u.Username)
            .ToListAsync();
        var ids = users.Select(u => u.Id).ToList();

        var tasks = await _db.WorkTasks.AsNoTracking()
            .Where(t => ids.Contains(t.AssigneeId) && t.DueDate >= monthStart && t.DueDate < monthEnd)
            .ToListAsync();
        var targets = await _db.KpiTargets.AsNoTracking()
            .Where(k => ids.Contains(k.UserId) && k.Period == period)
            .OrderBy(k => k.Id)
            .ToListAsync();

        return users.Select(u =>
        {
            var ts = ScoreTasks(tasks.Where(t => t.AssigneeId == u.Id));
            var tg = ScoreTargets(targets.Where(k => k.UserId == u.Id).ToList());
            var parts = new[] { ts.Score, tg.Score }.Where(s => s != null).Select(s => s!.Value).ToList();
            return new UserKpi(u, ts, tg, parts.Count == 0 ? null : parts.Average());
        }).ToList();
    }

    public static TaskScore ScoreTasks(IEnumerable<WorkTask> tasks)
    {
        int onTime = 0, late = 0, missed = 0, waiting = 0, open = 0, total = 0;
        double weighted = 0, weights = 0;
        foreach (var t in tasks)
        {
            total++;
            var w = WorkPriority.Weight(t.Priority);
            if (t.Status == WorkStatus.Done)
            {
                var finished = (t.SubmittedAt ?? t.CompletedAt ?? DateTime.Now).Date;
                if (finished <= t.DueDate.Date) { onTime++; weighted += w; }
                else { late++; weighted += w * 0.5; }
                weights += w;
            }
            else if (t.Status == WorkStatus.Review)
            {
                waiting++;
            }
            else if (t.DueDate.Date < DateTime.Today)
            {
                missed++;
                weights += w;
            }
            else
            {
                open++;
            }
        }
        return new TaskScore(total, onTime, late, missed, waiting, open, weights > 0 ? weighted / weights : null);
    }

    public static TargetScore ScoreTargets(List<KpiTarget> targets)
    {
        double weighted = 0, weights = 0;
        foreach (var k in targets.Where(k => k.TargetValue > 0))
        {
            weighted += k.Weight * Math.Min((double)(k.ActualValue / k.TargetValue), 1.0);
            weights += k.Weight;
        }
        return new TargetScore(targets, weights > 0 ? weighted / weights : null);
    }
}
