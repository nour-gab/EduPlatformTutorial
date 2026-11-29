using EduPlatform.Application.Common.Interfaces;
using EduPlatform.Domain.Activity;
using EduPlatform.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduPlatform.Persistence.Activity;

/// <summary>
/// Adds study minutes to the student's WeeklyActivity row for the current UTC week (Ch.18 §18.6).
/// Replaces the Ch.18 no-op stub. Lives in Persistence because it writes through the DbContext;
/// the caller's TransactionBehavior saves it together with the progress change.
/// </summary>
public class WeeklyActivityService : IWeeklyActivityService
{
    private readonly ApplicationDbContext _db;
    public WeeklyActivityService(ApplicationDbContext db) => _db = db;

    public async Task AddMinutesAsync(Guid studentId, int minutes, CancellationToken ct = default)
    {
        if (minutes <= 0) return;

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var dayIndex = ((int)today.DayOfWeek + 6) % 7; // Monday = 0 … Sunday = 6
        var weekStart = today.AddDays(-dayIndex);

        // Check the change tracker first so two calls in one request don't insert twice.
        var row = _db.Set<WeeklyActivity>().Local
                      .FirstOrDefault(w => w.StudentId == studentId && w.WeekStartUtc == weekStart)
                  ?? await _db.Set<WeeklyActivity>()
                      .FirstOrDefaultAsync(w => w.StudentId == studentId && w.WeekStartUtc == weekStart, ct);

        if (row is null)
        {
            row = new WeeklyActivity { StudentId = studentId, WeekStartUtc = weekStart };
            _db.Add(row);
        }

        var days = row.MinutesByDay.ToArray();
        days[dayIndex] += minutes;
        row.MinutesByDay = days;
    }
}
