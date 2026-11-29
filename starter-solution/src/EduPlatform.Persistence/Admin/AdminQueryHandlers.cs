using Ardalis.Result;
using EduPlatform.Application.Admin.Queries;
using EduPlatform.Domain.Courses;
using EduPlatform.Domain.Enrollment;
using EduPlatform.Persistence.Context;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace EduPlatform.Persistence.Admin;

// Ch.20 admin read handlers. They inject ApplicationDbContext directly — the
// repository bypass Ch.07 §7.8 sanctions for read-only, cross-table aggregates.
// They live in Persistence (not Application) so Application never references EF Core;
// Program.cs registers this assembly with MediatR.
//
// Note: the chapter runs the KPI queries with Task.WhenAll. EF Core does not allow
// concurrent operations on one DbContext instance, so we await them one by one.

public class GetDashboardStatsQueryHandler : IRequestHandler<GetDashboardStatsQuery, Result<DashboardStatsDto>>
{
    private readonly ApplicationDbContext _db;
    public GetDashboardStatsQueryHandler(ApplicationDbContext db) => _db = db;

    public async Task<Result<DashboardStatsDto>> Handle(GetDashboardStatsQuery req, CancellationToken ct)
    {
        var students = await (
            from ur in _db.UserRoles
            join r in _db.Roles on ur.RoleId equals r.Id
            where r.Name == "Student"
            select ur.UserId).Distinct().CountAsync(ct);

        var courses = await _db.Courses.CountAsync(ct); // soft-deleted rows excluded by the query filter

        var enrollments = await _db.Enrollments
            .CountAsync(e => !e.IsDeleted && e.Status != EnrollmentStatus.Cancelled, ct);

        // Price is a value-converted Money, which LINQ can't SUM through — raw SQL is the
        // simplest correct tool here (also a Ch.07 §7.8 case).
        var cancelled = (int)EnrollmentStatus.Cancelled;
        var revenue = await _db.Database.SqlQuery<decimal>($"""
            SELECT COALESCE(SUM(c.Price), 0) AS [Value]
            FROM Enrollments e
            JOIN Courses c ON c.Id = e.CourseId
            WHERE e.IsDeleted = 0 AND e.Status <> {cancelled}
            """).SingleAsync(ct);

        var pending = await _db.Courses.CountAsync(c => c.Status == CourseStatus.PendingReview, ct);

        return Result.Success(new DashboardStatsDto(students, courses, enrollments, revenue, pending));
    }
}

public class GetEnrollmentsTimeSeriesQueryHandler : IRequestHandler<GetEnrollmentsTimeSeriesQuery, Result<TimeSeriesDto>>
{
    private readonly ApplicationDbContext _db;
    public GetEnrollmentsTimeSeriesQueryHandler(ApplicationDbContext db) => _db = db;

    public async Task<Result<TimeSeriesDto>> Handle(GetEnrollmentsTimeSeriesQuery req, CancellationToken ct)
    {
        var today = DateTime.UtcNow.Date;
        var startDate = today.AddDays(-req.Days + 1);

        var raw = await _db.Enrollments
            .Where(e => !e.IsDeleted && e.EnrolledAtUtc >= startDate && e.Status != EnrollmentStatus.Cancelled)
            .GroupBy(e => e.EnrolledAtUtc!.Value.Date)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        // Fill missing days with 0 in C# — the chart needs a continuous axis (§20.4 note).
        var byDate = raw.ToDictionary(x => x.Date, x => x.Count);
        var dates = new List<DateTime>();
        var counts = new List<int>();
        for (var d = startDate; d <= today; d = d.AddDays(1))
        {
            dates.Add(d);
            counts.Add(byDate.TryGetValue(d, out var c) ? c : 0);
        }

        return Result.Success(new TimeSeriesDto(dates.ToArray(), counts.ToArray(), "Enrollments per day"));
    }
}

public class GetTopCategoriesQueryHandler : IRequestHandler<GetTopCategoriesQuery, Result<IReadOnlyList<TopCategoryDto>>>
{
    private readonly ApplicationDbContext _db;
    public GetTopCategoriesQueryHandler(ApplicationDbContext db) => _db = db;

    public async Task<Result<IReadOnlyList<TopCategoryDto>>> Handle(GetTopCategoriesQuery req, CancellationToken ct)
    {
        // Reads the small rollup table instead of joining Enrollments × Courses × Categories (§20.5).
        var top = await _db.CategoryStats
            .OrderByDescending(s => s.TotalRevenue)
            .Take(req.Take)
            .Select(s => new TopCategoryDto(
                s.Category.Name, s.Category.ColorHex, s.TotalRevenue, s.TotalEnrollments,
                s.TotalReviews, s.AverageRating, s.UpdatedAtUtc))
            .ToListAsync(ct);

        return Result.Success<IReadOnlyList<TopCategoryDto>>(top);
    }
}

public class GetPendingCoursesQueryHandler : IRequestHandler<GetPendingCoursesQuery, Result<IReadOnlyList<PendingCourseDto>>>
{
    private readonly ApplicationDbContext _db;
    public GetPendingCoursesQueryHandler(ApplicationDbContext db) => _db = db;

    public async Task<Result<IReadOnlyList<PendingCourseDto>>> Handle(GetPendingCoursesQuery req, CancellationToken ct)
    {
        var rows = await (
            from c in _db.Courses.AsNoTracking()
            join u in _db.Users on c.InstructorId equals u.Id into instructors
            from u in instructors.DefaultIfEmpty()
            where c.Status == CourseStatus.PendingReview
            orderby c.UpdatedAt ?? c.CreatedAt
            select new
            {
                c.Id, c.Slug, c.Title,
                Instructor = u != null ? u.FullName : "(unknown)",
                Category = c.Category.Name,
                Lessons = c.Lessons.Count,
                c.Price,
                Submitted = c.UpdatedAt ?? c.CreatedAt,
            }).ToListAsync(ct);

        var dtos = rows.Select(r => new PendingCourseDto(
            r.Id, r.Slug.Value, r.Title, r.Instructor, r.Category, r.Lessons, r.Price.Amount, r.Submitted)).ToList();
        return Result.Success<IReadOnlyList<PendingCourseDto>>(dtos);
    }
}

public class GetRecentAdminActionsQueryHandler : IRequestHandler<GetRecentAdminActionsQuery, Result<IReadOnlyList<AdminActionDto>>>
{
    private readonly ApplicationDbContext _db;
    public GetRecentAdminActionsQueryHandler(ApplicationDbContext db) => _db = db;

    public async Task<Result<IReadOnlyList<AdminActionDto>>> Handle(GetRecentAdminActionsQuery req, CancellationToken ct)
    {
        var rows = await (
            from l in _db.AdminActionLogs.AsNoTracking()
            join u in _db.Users on l.AdminId equals u.Id into admins
            from u in admins.DefaultIfEmpty()
            orderby l.OccurredAtUtc descending
            select new AdminActionDto(l.OccurredAtUtc, u != null ? u.FullName : "(unknown)", l.Action, l.EntityId, l.Details))
            .Take(req.Take)
            .ToListAsync(ct);

        return Result.Success<IReadOnlyList<AdminActionDto>>(rows);
    }
}
