using EduPlatform.Domain.Common;
using EduPlatform.Domain.Play.Events;

namespace EduPlatform.Domain.Play;

/// <summary>
/// One wagered answer. Immutable once recorded: the points are computed here, at answer time,
/// with the payout table in force then. Totals are SUM(Points), so nothing can drift (roadmap §5).
/// </summary>
public class PuzzleAttempt : BaseEntity
{
    public Guid PuzzleId { get; private set; }
    public Guid StudentId { get; private set; }
    public Wager Wager { get; private set; }
    public string Answer { get; private set; } = string.Empty;
    public bool IsCorrect { get; private set; }
    public int Points { get; private set; }
    public DateTime AnsweredAt { get; private set; }

    private PuzzleAttempt() { } // EF

    public static PuzzleAttempt Record(Puzzle puzzle, Guid studentId, Wager wager, string? answer, IPayoutTable payouts)
    {
        ArgumentNullException.ThrowIfNull(puzzle);
        ArgumentNullException.ThrowIfNull(payouts);
        if (studentId == Guid.Empty) throw new DomainException("An attempt needs a student.");
        if (puzzle.Status != PuzzleStatus.Published) throw new DomainException("This puzzle is not open for answers.");

        var normalized = AnswerText.Normalize(answer);
        if (normalized.Length == 0) throw new DomainException("Type an answer before submitting.");
        if (normalized.Length > Puzzle.AnswerMax) throw new DomainException($"Answers are at most {Puzzle.AnswerMax} characters.");

        var correct = puzzle.IsCorrect(normalized);
        var attempt = new PuzzleAttempt
        {
            PuzzleId = puzzle.Id,
            StudentId = studentId,
            Wager = wager,
            Answer = normalized,
            IsCorrect = correct,
            Points = payouts.Payout(wager, correct),
            AnsweredAt = DateTime.UtcNow,
        };
        attempt.AddDomainEvent(new PuzzleAnsweredEvent(puzzle.Id, studentId, wager.Chips, correct, attempt.Points));
        return attempt;
    }
}
