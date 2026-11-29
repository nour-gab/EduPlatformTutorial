using Ardalis.Result;
using MediatR;

namespace EduPlatform.Application.Admin.Queries;

// Ch.20 admin read side. These are contracts only: the handlers live in
// EduPlatform.Persistence/Admin and use ApplicationDbContext directly (Ch.07 §7.8
// repository bypass), because Application must not reference Persistence.

/// <summary>KPI cards (§20.3). Flagged reviews intentionally omitted.</summary>
public record GetDashboardStatsQuery : IRequest<Result<DashboardStatsDto>>;

public record DashboardStatsDto(
    int TotalStudents,
    int TotalCourses,
    int TotalEnrollments,
    decimal TotalRevenueUsd,
    int PendingCourses);

/// <summary>Enrollments per day for the last <paramref name="Days"/> days, gaps filled with 0 (§20.4).</summary>
public record GetEnrollmentsTimeSeriesQuery(int Days) : IRequest<Result<TimeSeriesDto>>;

public record TimeSeriesDto(DateTime[] Dates, int[] Counts, string Label);

/// <summary>Top categories by revenue, read from the CategoryStats rollup table (§20.5).</summary>
public record GetTopCategoriesQuery(int Take = 10) : IRequest<Result<IReadOnlyList<TopCategoryDto>>>;

public record TopCategoryDto(
    string Name,
    string ColorHex,
    decimal TotalRevenue,
    int TotalEnrollments,
    int TotalReviews,
    decimal AverageRating,
    DateTime UpdatedAtUtc);

/// <summary>Courses instructors submitted for review (§20.2).</summary>
public record GetPendingCoursesQuery : IRequest<Result<IReadOnlyList<PendingCourseDto>>>;

public record PendingCourseDto(
    Guid Id,
    string Slug,
    string Title,
    string InstructorName,
    string CategoryName,
    int LessonCount,
    decimal Price,
    DateTime SubmittedAtUtc);

/// <summary>Latest rows of the admin audit trail (§20.6), shown on the dashboard.</summary>
public record GetRecentAdminActionsQuery(int Take = 10) : IRequest<Result<IReadOnlyList<AdminActionDto>>>;

public record AdminActionDto(DateTime OccurredAtUtc, string AdminName, string Action, Guid? EntityId, string Details);
