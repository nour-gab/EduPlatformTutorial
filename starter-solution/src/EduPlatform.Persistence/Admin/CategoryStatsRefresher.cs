using EduPlatform.Domain.Enrollment;
using EduPlatform.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduPlatform.Persistence.Admin;

/// <summary>
/// Rebuilds the CategoryStats rollup table (Ch.20 §20.5) with one set-based statement
/// pair inside a transaction, so readers never see a half-empty table.
/// Called by the CategoryStatsHostedService (Web) at startup and every 15 minutes.
/// </summary>
public class CategoryStatsRefresher
{
    private readonly ApplicationDbContext _db;
    public CategoryStatsRefresher(ApplicationDbContext db) => _db = db;

    public async Task<int> RefreshAsync(CancellationToken ct = default)
    {
        var cancelled = (int)EnrollmentStatus.Cancelled;

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        await _db.Database.ExecuteSqlRawAsync("DELETE FROM CategoryStats;", ct);
        var rows = await _db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO CategoryStats (CategoryId, TotalRevenue, TotalEnrollments, TotalReviews, AverageRating, UpdatedAtUtc)
            SELECT cat.Id,
                   COALESCE(e.Revenue, 0),
                   COALESCE(e.Cnt, 0),
                   COALESCE(r.Cnt, 0),
                   CAST(COALESCE(r.AvgRating, 0) AS decimal(2,1)),
                   SYSUTCDATETIME()
            FROM Categories cat
            LEFT JOIN (
                SELECT c.CategoryId, SUM(c.Price) AS Revenue, COUNT(*) AS Cnt
                FROM Enrollments en JOIN Courses c ON c.Id = en.CourseId
                WHERE en.IsDeleted = 0 AND en.Status <> {cancelled} AND c.IsDeleted = 0
                GROUP BY c.CategoryId) e ON e.CategoryId = cat.Id
            LEFT JOIN (
                SELECT c.CategoryId, COUNT(*) AS Cnt, AVG(CAST(rv.Rating AS float)) AS AvgRating
                FROM Reviews rv JOIN Courses c ON c.Id = rv.CourseId
                WHERE rv.IsDeleted = 0 AND c.IsDeleted = 0
                GROUP BY c.CategoryId) r ON r.CategoryId = cat.Id
            WHERE cat.IsDeleted = 0;
            """, ct);
        await tx.CommitAsync(ct);
        return rows;
    }
}
