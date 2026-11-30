namespace EduPlatform.Domain.Play;

/// <summary>
/// 🔥 Daily streak: consecutive days (UTC) with at least one drill answered.
/// A streak stays alive until the end of today, so "answered yesterday, not yet today" still counts.
/// Pure function: no clock inside, the caller passes "today".
/// </summary>
public static class Streak
{
    public static int Count(IEnumerable<DateOnly> activeDays, DateOnly today)
    {
        var days = activeDays.ToHashSet();
        var cursor = days.Contains(today) ? today : today.AddDays(-1);
        var streak = 0;
        while (days.Contains(cursor))
        {
            streak++;
            cursor = cursor.AddDays(-1);
        }
        return streak;
    }
}
