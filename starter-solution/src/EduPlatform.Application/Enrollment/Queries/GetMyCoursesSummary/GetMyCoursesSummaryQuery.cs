using Ardalis.Result;
using EduPlatform.Application.Common.Caching;
using EduPlatform.Application.Enrollment.Queries.GetMyCourses;
using EduPlatform.Domain.Enrollment;
using MediatR;

namespace EduPlatform.Application.Enrollment.Queries.GetMyCoursesSummary;

/// <summary>
/// The sidebar's "My courses" card (Ch.21 §21.2): the few most relevant enrollments.
/// Cached 60 s per user; enroll/cancel/complete-lesson invalidate "MyCoursesSummary:{UserId}".
/// (Limit is not in the key — the sidebar is the only caller and always asks for the same number.)
/// </summary>
[Cached(60, Key = "MyCoursesSummary:{UserId}")]
public record GetMyCoursesSummaryQuery(int Limit = 3) : IRequest<Result<IReadOnlyList<MyCourseDto>>>;

public class GetMyCoursesSummaryQueryHandler
    : IRequestHandler<GetMyCoursesSummaryQuery, Result<IReadOnlyList<MyCourseDto>>>
{
    private readonly ISender _sender;
    public GetMyCoursesSummaryQueryHandler(ISender sender) => _sender = sender;

    public async Task<Result<IReadOnlyList<MyCourseDto>>> Handle(GetMyCoursesSummaryQuery req, CancellationToken ct)
    {
        // Reuse the My Courses query rather than duplicating its joins.
        var all = await _sender.Send(new GetMyCoursesQuery(), ct);
        if (!all.IsSuccess) return all;

        var top = all.Value
            .OrderBy(c => c.Status == EnrollmentStatus.Completed) // unfinished first
            .ThenByDescending(c => c.EnrolledAtUtc)
            .Take(req.Limit)
            .ToList();
        return Result.Success<IReadOnlyList<MyCourseDto>>(top);
    }
}
