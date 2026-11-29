using Ardalis.Result;
using EduPlatform.Application.Common.Interfaces;
using EduPlatform.Application.Play.Specifications;
using EduPlatform.Domain.Courses;
using EduPlatform.Domain.Play;
using MediatR;

namespace EduPlatform.Application.Play.Queries.AuthorPuzzles;

/// <summary>Instructor: my puzzles. Admin: every puzzle. With attempt counts and success rate.</summary>
public record GetAuthorPuzzlesQuery : IRequest<Result<IReadOnlyList<AuthorPuzzleListDto>>>;

public record GetPuzzleForEditQuery(Guid Id) : IRequest<Result<PuzzleForEditDto>>;

/// <summary>Courses the current user may attach a puzzle to (instructor: own courses; admin: all).</summary>
public record GetPuzzleCourseOptionsQuery : IRequest<Result<IReadOnlyList<CourseOptionDto>>>;

public class PuzzleAuthoringQueryHandlers :
    IRequestHandler<GetAuthorPuzzlesQuery, Result<IReadOnlyList<AuthorPuzzleListDto>>>,
    IRequestHandler<GetPuzzleForEditQuery, Result<PuzzleForEditDto>>,
    IRequestHandler<GetPuzzleCourseOptionsQuery, Result<IReadOnlyList<CourseOptionDto>>>
{
    private readonly IReadRepository<Puzzle> _puzzles;
    private readonly IReadRepository<PuzzleAttempt> _attempts;
    private readonly IReadRepository<Course> _courses;
    private readonly ICurrentUserService _user;

    public PuzzleAuthoringQueryHandlers(
        IReadRepository<Puzzle> puzzles, IReadRepository<PuzzleAttempt> attempts,
        IReadRepository<Course> courses, ICurrentUserService user)
    {
        _puzzles = puzzles;
        _attempts = attempts;
        _courses = courses;
        _user = user;
    }

    public async Task<Result<IReadOnlyList<AuthorPuzzleListDto>>> Handle(GetAuthorPuzzlesQuery request, CancellationToken ct)
    {
        if (_user.UserId is not { } userId) return Result.Unauthorized();
        var isAdmin = _user.IsInRole("Admin");

        var puzzles = await _puzzles.ListAsync(new PuzzlesByAuthorSpec(isAdmin ? null : userId), ct);
        if (puzzles.Count == 0) return Result.Success<IReadOnlyList<AuthorPuzzleListDto>>(Array.Empty<AuthorPuzzleListDto>());

        var ids = puzzles.Select(p => p.Id).ToList();
        var stats = (await _attempts.ListAsync(new AttemptStatsForPuzzlesSpec(ids), ct))
            .GroupBy(s => s.PuzzleId)
            .ToDictionary(g => g.Key, g => (Total: g.Count(), Correct: g.Count(s => s.IsCorrect)));
        var courses = await CourseTitlesAsync(puzzles, ct);

        IReadOnlyList<AuthorPuzzleListDto> list = puzzles.Select(p =>
        {
            stats.TryGetValue(p.Id, out var s);
            return new AuthorPuzzleListDto(p.Id, p.Title, p.Topic, p.Difficulty, p.Status,
                p.CourseId is { } cid ? courses.GetValueOrDefault(cid) : null,
                s.Total, s.Total > 0 ? (int)Math.Round(100.0 * s.Correct / s.Total) : null);
        }).ToList();
        return Result.Success(list);
    }

    public async Task<Result<PuzzleForEditDto>> Handle(GetPuzzleForEditQuery request, CancellationToken ct)
    {
        if (_user.UserId is not { } userId) return Result.Unauthorized();
        var p = await _puzzles.FirstOrDefaultAsync(new PuzzleByIdSpec(request.Id), ct);
        if (p is null) return Result.NotFound();
        if (p.AuthorId != userId && !_user.IsInRole("Admin")) return Result.Forbidden();

        var attempts = await _attempts.CountAsync(new AttemptsForPuzzleSpec(p.Id), ct);
        var courses = await CourseTitlesAsync(new[] { p }, ct);
        return Result.Success(new PuzzleForEditDto(
            p.Id, p.RowVersion, p.CourseId, p.CourseId is { } cid ? courses.GetValueOrDefault(cid) : null,
            p.Status, attempts,
            new PuzzleInput(p.Title, p.Prompt, p.Code, p.Language, p.Topic, p.Difficulty, p.AnswerMode,
                            p.ExpectedAnswer, p.Choices.ToList(), p.Explanation)));
    }

    public async Task<Result<IReadOnlyList<CourseOptionDto>>> Handle(GetPuzzleCourseOptionsQuery request, CancellationToken ct)
    {
        if (_user.UserId is not { } userId) return Result.Unauthorized();
        var refs = await _courses.ListAsync(new CourseRefsSpec(instructorId: _user.IsInRole("Admin") ? null : userId), ct);
        IReadOnlyList<CourseOptionDto> options = refs.Select(c => new CourseOptionDto(c.Id, c.Title)).ToList();
        return Result.Success(options);
    }

    private async Task<Dictionary<Guid, string>> CourseTitlesAsync(IEnumerable<Puzzle> puzzles, CancellationToken ct)
    {
        var ids = puzzles.Where(p => p.CourseId.HasValue).Select(p => p.CourseId!.Value).Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<Guid, string>();
        return (await _courses.ListAsync(new CourseRefsSpec(ids), ct)).ToDictionary(c => c.Id, c => c.Title);
    }
}
