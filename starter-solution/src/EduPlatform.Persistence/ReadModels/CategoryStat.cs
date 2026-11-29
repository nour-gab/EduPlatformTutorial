using EduPlatform.Domain.Courses;

namespace EduPlatform.Persistence.ReadModels;

/// <summary>
/// Rollup row per category (Ch.20 §20.5) — rebuilt by CategoryStatsRefresher every 15 min.
/// A persistence read model, not a domain entity: nothing in Domain/Application writes it.
/// </summary>
public class CategoryStat
{
    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = default!;
    public decimal TotalRevenue { get; set; }
    public int TotalEnrollments { get; set; }
    public int TotalReviews { get; set; }
    public decimal AverageRating { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
