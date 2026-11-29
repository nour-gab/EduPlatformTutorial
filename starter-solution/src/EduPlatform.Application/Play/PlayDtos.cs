using EduPlatform.Domain.Play;

namespace EduPlatform.Application.Play;

// ─── Student side ─────────────────────────────────────────────────────────────

public sealed record PuzzleCardDto(
    Guid Id, string Title, string Topic, int Difficulty, string Language,
    string? CourseTitle, string? CourseSlug,
    bool Answered, bool? Correct, int? Points, int? Chips);

public sealed record PlayHubDto(IReadOnlyList<PuzzleCardDto> Puzzles, int TotalPoints, int Answered, int Correct);

/// <summary>
/// What the player page gets. It carries <b>no expected answer</b> until <see cref="Reveal"/> is set,
/// i.e. after the student has answered: hiding it in the view wouldn't be enough (view source).
/// </summary>
public sealed record PuzzlePlayDto(
    Guid Id, string Title, string Prompt, string Code, string Language, string Topic, int Difficulty,
    AnswerMode AnswerMode, IReadOnlyList<string> Choices,
    string? CourseTitle, string? CourseSlug,
    bool CanAnswer, bool IsPreview, PuzzleRevealDto? Reveal);

public sealed record PuzzleRevealDto(string MyAnswer, int Chips, bool IsCorrect, int Points, string ExpectedAnswer, string? Explanation);

public sealed record GuessResultDto(bool IsCorrect, int Points, string ExpectedAnswer);

// ─── Author side ──────────────────────────────────────────────────────────────

/// <summary>Fields shared by create and update (the course can't change after creation).</summary>
public sealed record PuzzleInput(
    string Title, string Prompt, string Code, string Language, string Topic, int Difficulty,
    AnswerMode AnswerMode, string ExpectedAnswer, IReadOnlyList<string>? Choices, string? Explanation);

public sealed record AuthorPuzzleListDto(
    Guid Id, string Title, string Topic, int Difficulty, PuzzleStatus Status,
    string? CourseTitle, int Attempts, int? CorrectPercent);

public sealed record PuzzleForEditDto(
    Guid Id, byte[] RowVersion, Guid? CourseId, string? CourseTitle, PuzzleStatus Status, int Attempts, PuzzleInput Input);

public sealed record CourseOptionDto(Guid Id, string Title);
