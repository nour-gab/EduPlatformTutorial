using Ardalis.Result;
using EduPlatform.Application.Common.Interfaces;
using EduPlatform.Application.Play.Specifications;
using EduPlatform.Domain.Play;
using MediatR;
using EnrollmentAggregate = EduPlatform.Domain.Enrollment.Enrollment;

namespace EduPlatform.Application.Play.Queries.GetPlayHub;

/// <summary>The /play page: every drill I can play, with my result on the ones I've answered.</summary>
public record GetPlayHubQuery : IRequest<Result<PlayHubDto>>;

public class GetPlayHubQueryHandler : IRequestHandler<GetPlayHubQuery, Result<PlayHubDto>>
{
    private readonly IReadRepository<Puzzle> _puzzles;
    private readonly IReadRepository<PuzzleAttempt> _attempts;
    private readonly IReadRepository<EnrollmentAggregate> _enrollments;
    private readonly IReadRepository<Domain.Courses.Course> _courses;
    private readonly ICurrentUserService _user;

    public GetPlayHubQueryHandler(
        IReadRepository<Puzzle> puzzles,
        IReadRepository<PuzzleAttempt> attempts,
        IReadRepository<EnrollmentAggregate> enrollments,
        IReadRepository<Domain.Courses.Course> courses,
        ICurrentUserService user)
    {
        _puzzles = puzzles;
        _attempts = attempts;
        _enrollments = enrollments;
        _courses = courses;
        _user = user;
    }

    public async Task<Result<PlayHubDto>> Handle(GetPlayHubQuery request, CancellationToken ct)
    {
        if (_user.UserId is not { } studentId) return Result.Unauthorized();

        var enrolled = await _enrollments.ListAsync(new ActiveCourseIdsForStudentSpec(studentId), ct);
        var puzzles = await _puzzles.ListAsync(new PlayablePuzzlesSpec(enrolled), ct);
        var attempts = (await _attempts.ListAsync(new AttemptsByStudentSpec(studentId), ct))
            .ToDictionary(a => a.PuzzleId);

        var courseIds = puzzles.Where(p => p.CourseId.HasValue).Select(p => p.CourseId!.Value).Distinct().ToList();
        var courses = courseIds.Count == 0
            ? new Dictionary<Guid, CourseRef>()
            : (await _courses.ListAsync(new CourseRefsSpec(courseIds), ct)).ToDictionary(c => c.Id);

        var cards = puzzles.Select(p =>
        {
            attempts.TryGetValue(p.Id, out var a);
            CourseRef? c = p.CourseId is { } cid && courses.TryGetValue(cid, out var found) ? found : null;
            return new PuzzleCardDto(p.Id, p.Title, p.Topic, p.Difficulty, p.Language,
                c?.Title, c?.Slug, a is not null, a?.IsCorrect, a?.Points, a?.Wager.Chips);
        })
        // Unanswered first, so the next drill is always at the top.
        .OrderBy(c => c.Answered)
        .ToList();

        return Result.Success(new PlayHubDto(
            cards,
            attempts.Values.Sum(a => a.Points),
            attempts.Count,
            attempts.Values.Count(a => a.IsCorrect)));
    }
}
