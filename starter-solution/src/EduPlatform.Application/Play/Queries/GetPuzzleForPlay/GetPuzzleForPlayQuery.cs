using Ardalis.Result;
using EduPlatform.Application.Common.Interfaces;
using EduPlatform.Application.Play.Specifications;
using EduPlatform.Domain.Play;
using MediatR;
using EnrollmentAggregate = EduPlatform.Domain.Enrollment.Enrollment;

namespace EduPlatform.Application.Play.Queries.GetPuzzleForPlay;

/// <summary>
/// The player page. Students get it if the puzzle is published and global or in a course they're
/// enrolled in. The author (or an admin) can open any of their puzzles as a read-only preview.
/// </summary>
public record GetPuzzleForPlayQuery(Guid PuzzleId) : IRequest<Result<PuzzlePlayDto>>;

public class GetPuzzleForPlayQueryHandler : IRequestHandler<GetPuzzleForPlayQuery, Result<PuzzlePlayDto>>
{
    private readonly IReadRepository<Puzzle> _puzzles;
    private readonly IReadRepository<PuzzleAttempt> _attempts;
    private readonly IReadRepository<EnrollmentAggregate> _enrollments;
    private readonly IReadRepository<Domain.Courses.Course> _courses;
    private readonly ICurrentUserService _user;

    public GetPuzzleForPlayQueryHandler(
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

    public async Task<Result<PuzzlePlayDto>> Handle(GetPuzzleForPlayQuery request, CancellationToken ct)
    {
        if (_user.UserId is not { } userId) return Result.Unauthorized();

        var puzzle = await _puzzles.FirstOrDefaultAsync(new PuzzleByIdSpec(request.PuzzleId), ct);
        if (puzzle is null) return Result.NotFound();

        var canPlay = await PlayAccess.CanPlayAsync(puzzle, userId, _enrollments, ct);
        var canPreview = puzzle.AuthorId == userId || _user.IsInRole("Admin");
        if (!canPlay && !canPreview)
            return puzzle.Status == PuzzleStatus.Published ? Result.Forbidden() : Result.NotFound();

        CourseRef? course = puzzle.CourseId is { } cid
            ? (await _courses.ListAsync(new CourseRefsSpec(new[] { cid }), ct)).FirstOrDefault()
            : null;

        var attempt = await _attempts.FirstOrDefaultAsync(new AttemptByStudentAndPuzzleSpec(userId, puzzle.Id), ct);
        PuzzleRevealDto? reveal = attempt is null
            ? null
            : new PuzzleRevealDto(attempt.Answer, attempt.Wager.Chips, attempt.IsCorrect, attempt.Points,
                                  puzzle.ExpectedAnswer, puzzle.Explanation);

        // Preview: the author sees the answer; nobody else ever gets it before answering.
        if (reveal is null && !canPlay && canPreview)
            reveal = new PuzzleRevealDto(string.Empty, 0, false, 0, puzzle.ExpectedAnswer, puzzle.Explanation);

        return Result.Success(new PuzzlePlayDto(
            puzzle.Id, puzzle.Title, puzzle.Prompt, puzzle.Code, puzzle.Language, puzzle.Topic, puzzle.Difficulty,
            puzzle.AnswerMode, puzzle.Choices,
            course?.Title, course?.Slug,
            CanAnswer: canPlay && attempt is null,
            IsPreview: !canPlay,
            Reveal: reveal));
    }
}
