using Ardalis.Result;
using EduPlatform.Application.Common.Caching;
using EduPlatform.Application.Common.Interfaces;
using EduPlatform.Application.Play.Specifications;
using EduPlatform.Domain.Common;
using EduPlatform.Domain.Play;
using FluentValidation;
using MediatR;
using EnrollmentAggregate = EduPlatform.Domain.Enrollment.Enrollment;

namespace EduPlatform.Application.Play.Commands.SubmitGuess;

/// <summary>
/// Wager + answer in one request (creative_feature.md §2.1 + §2.5). One solo attempt per puzzle:
/// what stops "change the wager after seeing the answer" is that the answer is only revealed by
/// this command, after the attempt is stored.
/// </summary>
[InvalidatesCache("PlayPoints:{UserId}")]
public record SubmitGuessCommand(Guid PuzzleId, int Chips, string Answer) : IRequest<Result<GuessResultDto>>;

public class SubmitGuessCommandValidator : AbstractValidator<SubmitGuessCommand>
{
    public SubmitGuessCommandValidator()
    {
        RuleFor(x => x.PuzzleId).NotEmpty();
        RuleFor(x => x.Chips).InclusiveBetween(Wager.MinChips, Wager.MaxChips)
            .WithMessage("Place your wager: 1, 2 or 3 chips.");
        RuleFor(x => x.Answer).NotEmpty().WithMessage("Type an answer before submitting.")
            .MaximumLength(Puzzle.AnswerMax);
    }
}

public class SubmitGuessCommandHandler : IRequestHandler<SubmitGuessCommand, Result<GuessResultDto>>
{
    private readonly IReadRepository<Puzzle> _puzzles;
    private readonly IRepository<PuzzleAttempt> _attempts;
    private readonly IReadRepository<EnrollmentAggregate> _enrollments;
    private readonly ICurrentUserService _user;
    private readonly IPayoutTable _payouts;

    public SubmitGuessCommandHandler(
        IReadRepository<Puzzle> puzzles,
        IRepository<PuzzleAttempt> attempts,
        IReadRepository<EnrollmentAggregate> enrollments,
        ICurrentUserService user,
        IPayoutTable payouts)
    {
        _puzzles = puzzles;
        _attempts = attempts;
        _enrollments = enrollments;
        _user = user;
        _payouts = payouts;
    }

    public async Task<Result<GuessResultDto>> Handle(SubmitGuessCommand req, CancellationToken ct)
    {
        if (_user.UserId is not { } studentId) return Result.Unauthorized();

        var puzzle = await _puzzles.FirstOrDefaultAsync(new PuzzleByIdSpec(req.PuzzleId), ct);
        if (puzzle is null || puzzle.Status != PuzzleStatus.Published) return Result.NotFound();

        if (!await PlayAccess.CanPlayAsync(puzzle, studentId, _enrollments, ct)) return Result.Forbidden();

        if (await _attempts.FirstOrDefaultAsync(new AttemptByStudentAndPuzzleSpec(studentId, puzzle.Id), ct) is not null)
            return Result.Conflict("You've already answered this puzzle.");

        PuzzleAttempt attempt;
        try
        {
            attempt = PuzzleAttempt.Record(puzzle, studentId, new Wager(req.Chips), req.Answer, _payouts);
        }
        catch (DomainException ex)
        {
            return Result.Error(new ErrorList(new[] { ex.Message }, null));
        }

        await _attempts.AddAsync(attempt, ct); // TransactionBehavior saves
        return Result.Success(new GuessResultDto(attempt.IsCorrect, attempt.Points, puzzle.ExpectedAnswer));
    }
}
