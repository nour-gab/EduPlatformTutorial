using EduPlatform.Domain.Common;

namespace EduPlatform.Domain.Play;

/// <summary>
/// A single drill (creative_feature.md §2.5 "Guess the Output"). Aggregate root.
/// Belongs to a course (enrolled students only) or, when <see cref="CourseId"/> is null,
/// to the global practice pool (admin-authored).
/// The expected answer is authored: nothing is ever executed (roadmap §1).
/// </summary>
public class Puzzle : BaseEntity
{
    public const int TitleMax = 200, PromptMax = 2000, CodeMax = 4000, AnswerMax = 1000,
                     TopicMax = 60, LanguageMax = 30, ExplanationMax = 4000, MinChoices = 2, MaxChoices = 6;

    private List<string> _choices = new();

    public Guid? CourseId { get; private set; }
    public Guid AuthorId { get; private set; }
    public PuzzleKind Kind { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Prompt { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;
    public string Language { get; private set; } = string.Empty;
    public string Topic { get; private set; } = string.Empty;
    public int Difficulty { get; private set; }
    public AnswerMode AnswerMode { get; private set; }
    public string ExpectedAnswer { get; private set; } = string.Empty;
    public IReadOnlyList<string> Choices => _choices.AsReadOnly();
    public string? Explanation { get; private set; }
    public PuzzleStatus Status { get; private set; }
    public DateTime? PublishedAt { get; private set; }

    private Puzzle() { } // EF

    public static Puzzle CreateGuessOutput(
        Guid authorId, Guid? courseId,
        string title, string prompt, string code, string language, string topic, int difficulty,
        AnswerMode answerMode, string expectedAnswer, IEnumerable<string>? choices, string? explanation)
    {
        if (authorId == Guid.Empty) throw new DomainException("A puzzle needs an author.");
        if (courseId == Guid.Empty) courseId = null;

        var puzzle = new Puzzle
        {
            AuthorId = authorId,
            CourseId = courseId,
            Kind = PuzzleKind.GuessOutput,
            Status = PuzzleStatus.Draft,
        };
        puzzle.SetText(title, prompt, topic, difficulty, explanation);
        puzzle.SetContent(code, language, answerMode, expectedAnswer, choices);
        return puzzle;
    }

    /// <summary>
    /// Edits a puzzle. Wording (title, prompt, topic, difficulty, explanation) can always be fixed.
    /// The code and the answer are locked once published, because changing them would silently
    /// change the result of every attempt already scored.
    /// </summary>
    public void Edit(
        string title, string prompt, string code, string language, string topic, int difficulty,
        AnswerMode answerMode, string expectedAnswer, IEnumerable<string>? choices, string? explanation)
    {
        if (Status == PuzzleStatus.Archived) throw new DomainException("Archived puzzles can't be edited.");

        var newChoices = CleanChoices(choices, answerMode);
        var contentChanged =
            AnswerText.Normalize(code) != AnswerText.Normalize(Code)
            || (language ?? "").Trim().ToLowerInvariant() != Language
            || answerMode != AnswerMode
            || AnswerText.Normalize(expectedAnswer) != AnswerText.Normalize(ExpectedAnswer)
            || !newChoices.SequenceEqual(_choices);

        if (contentChanged && Status == PuzzleStatus.Published)
            throw new DomainException(
                "This puzzle is published: its code and answer are locked so past results stay valid. " +
                "You can still edit the title, prompt, topic, difficulty and explanation.");

        SetText(title, prompt, topic, difficulty, explanation);
        if (contentChanged) SetContent(code, language ?? string.Empty, answerMode, expectedAnswer, choices);
    }

    public void Publish()
    {
        if (Status == PuzzleStatus.Published) return;
        if (Status == PuzzleStatus.Archived) throw new DomainException("Archived puzzles can't be published.");
        Status = PuzzleStatus.Published;
        PublishedAt = DateTime.UtcNow;
    }

    public void Archive() => Status = PuzzleStatus.Archived;

    /// <summary>True when <paramref name="answer"/> is right for this puzzle's answer mode.</summary>
    public bool IsCorrect(string? answer) => AnswerMode switch
    {
        AnswerMode.Choice => _choices.Any(c => AnswerText.Matches(c, answer)) && AnswerText.Matches(answer, ExpectedAnswer),
        _ => AnswerText.Matches(answer, ExpectedAnswer),
    };

    // ─── Invariants ──────────────────────────────────────────────────────────

    private void SetText(string title, string prompt, string topic, int difficulty, string? explanation)
    {
        Title = Required(title, TitleMax, "Title");
        Prompt = Optional(prompt, PromptMax, "Prompt") ?? string.Empty;
        Topic = Required(topic, TopicMax, "Topic").ToLowerInvariant();
        if (difficulty is < 1 or > 5) throw new DomainException("Difficulty is 1 (easy) to 5 (hard).");
        Difficulty = difficulty;
        Explanation = Optional(explanation, ExplanationMax, "Explanation");
    }

    private void SetContent(string code, string language, AnswerMode mode, string expectedAnswer, IEnumerable<string>? choices)
    {
        if (string.IsNullOrWhiteSpace(code)) throw new DomainException("Code is required.");
        if (code.Length > CodeMax) throw new DomainException($"Code is at most {CodeMax} characters.");
        var expected = AnswerText.Normalize(expectedAnswer);
        if (expected.Length == 0) throw new DomainException("The expected output is required.");
        if (expected.Length > AnswerMax) throw new DomainException($"The expected output is at most {AnswerMax} characters.");

        var cleanChoices = CleanChoices(choices, mode);
        if (mode == AnswerMode.Choice)
        {
            if (cleanChoices.Count is < MinChoices or > MaxChoices)
                throw new DomainException($"A multiple-choice puzzle needs {MinChoices} to {MaxChoices} different choices.");
            if (!cleanChoices.Contains(expected))
                throw new DomainException("The expected output must be one of the choices.");
        }

        Code = code.Replace("\r\n", "\n").TrimEnd();
        Language = Required(language, LanguageMax, "Language").ToLowerInvariant();
        AnswerMode = mode;
        ExpectedAnswer = expected;
        _choices = cleanChoices;
    }

    private static List<string> CleanChoices(IEnumerable<string>? choices, AnswerMode mode) =>
        mode != AnswerMode.Choice || choices is null
            ? new List<string>()
            : choices.Select(AnswerText.Normalize).Where(c => c.Length > 0).Distinct().ToList();

    private static string Required(string? value, int max, string name)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new DomainException($"{name} is required.");
        return Optional(value, max, name)!;
    }

    private static string? Optional(string? value, int max, string name)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var v = value.Trim();
        if (v.Length > max) throw new DomainException($"{name} is at most {max} characters.");
        return v;
    }
}
