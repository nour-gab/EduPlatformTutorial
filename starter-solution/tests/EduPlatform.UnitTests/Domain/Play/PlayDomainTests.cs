using EduPlatform.Domain.Common;
using EduPlatform.Domain.Play;
using EduPlatform.Domain.Play.Events;
using FluentAssertions;
using Xunit;

namespace EduPlatform.UnitTests.Domain.Play;

/// <summary>DecodeHall DH-1: wagers, payouts, answer normalization, puzzle invariants.</summary>
public class PlayDomainTests
{
    private static readonly Guid Author = Guid.NewGuid();

    internal static Puzzle TextPuzzle(string expected = "[4, 6]", bool publish = true)
    {
        var p = Puzzle.CreateGuessOutput(Author, null, "Slicing", "", "print(x)", "Python", "Slicing", 2,
            AnswerMode.ExactText, expected, null, "because");
        if (publish) p.Publish();
        return p;
    }

    // ─── Wager + payout table (§2.1) ─────────────────────────────────────────

    [Theory]
    [InlineData(1, true, 10)]
    [InlineData(1, false, -2)]
    [InlineData(2, true, 25)]
    [InlineData(2, false, -10)]
    [InlineData(3, true, 50)]
    [InlineData(3, false, -30)]
    public void DefaultPayoutTable_Matches_The_Design(int chips, bool correct, int expected) =>
        new DefaultPayoutTable().Payout(new Wager(chips), correct).Should().Be(expected);

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(-1)]
    public void Wager_Outside_1_To_3_Is_Rejected(int chips) =>
        FluentActions.Invoking(() => new Wager(chips)).Should().Throw<DomainException>();

    [Fact]
    public void Wager_Declares_Probability_Per_Level()
    {
        Wager.Low.DeclaredProbability.Should().Be(0.5);
        Wager.Medium.DeclaredProbability.Should().Be(0.7);
        Wager.High.DeclaredProbability.Should().Be(0.9);
    }

    // ─── Answer normalization ────────────────────────────────────────────────

    [Theory]
    [InlineData("[4, 6]", "[4, 6]", true)]
    [InlineData("[4, 6]\n", "[4, 6]", true)]
    [InlineData("  \r\n[4, 6]   \r\n\r\n", "[4, 6]", true)]
    [InlineData("1\r\n2", "1\n2", true)]
    [InlineData("[4,6]", "[4, 6]", false)]
    [InlineData(" [4, 6]", "[4, 6]", false)] // leading spaces inside a line matter
    [InlineData("True", "true", false)]
    public void AnswerText_Forgives_Line_Endings_Only(string given, string expected, bool match) =>
        AnswerText.Matches(given, expected).Should().Be(match);

    // ─── Puzzle invariants ───────────────────────────────────────────────────

    [Fact]
    public void Create_Normalizes_And_Starts_As_Draft()
    {
        var p = TextPuzzle("[4, 6]\r\n", publish: false);

        p.Status.Should().Be(PuzzleStatus.Draft);
        p.ExpectedAnswer.Should().Be("[4, 6]");
        p.Language.Should().Be("python");
        p.Topic.Should().Be("slicing");
    }

    [Fact]
    public void Choice_Puzzle_Requires_Expected_Among_Choices()
    {
        var act = () => Puzzle.CreateGuessOutput(Author, null, "T", "", "code", "js", "t", 1,
            AnswerMode.Choice, "c", new[] { "a", "b" }, null);
        act.Should().Throw<DomainException>().WithMessage("*one of the choices*");
    }

    [Fact]
    public void Choice_Puzzle_Only_Accepts_A_Listed_Choice()
    {
        var p = Puzzle.CreateGuessOutput(Author, null, "T", "", "code", "js", "t", 1,
            AnswerMode.Choice, "true", new[] { "true", "false" }, null);

        p.IsCorrect("true").Should().BeTrue();
        p.IsCorrect("false").Should().BeFalse();
        p.IsCorrect("TRUE").Should().BeFalse();
    }

    [Fact]
    public void Published_Puzzle_Locks_Code_And_Answer_But_Not_Wording()
    {
        var p = TextPuzzle();

        p.Edit("Better title", "New prompt", p.Code, p.Language, p.Topic, 3, p.AnswerMode, p.ExpectedAnswer, null, "Clearer");
        p.Title.Should().Be("Better title");
        p.Difficulty.Should().Be(3);

        var changeAnswer = () => p.Edit(p.Title, p.Prompt, p.Code, p.Language, p.Topic, 3, p.AnswerMode, "[2, 4, 6]", null, null);
        changeAnswer.Should().Throw<DomainException>().WithMessage("*locked*");
        p.ExpectedAnswer.Should().Be("[4, 6]");
    }

    [Fact]
    public void Draft_Puzzle_Can_Change_Its_Answer()
    {
        var p = TextPuzzle(publish: false);
        p.Edit(p.Title, p.Prompt, "print(y)", p.Language, p.Topic, 2, p.AnswerMode, "[2, 4, 6]", null, null);
        p.ExpectedAnswer.Should().Be("[2, 4, 6]");
        p.Code.Should().Be("print(y)");
    }

    // ─── Attempts ────────────────────────────────────────────────────────────

    [Fact]
    public void Record_Scores_With_The_Payout_Table_And_Raises_Event()
    {
        var p = TextPuzzle();
        var student = Guid.NewGuid();

        var attempt = PuzzleAttempt.Record(p, student, Wager.High, "[4, 6]\n", new DefaultPayoutTable());

        attempt.IsCorrect.Should().BeTrue();
        attempt.Points.Should().Be(50);
        attempt.Answer.Should().Be("[4, 6]");
        attempt.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<PuzzleAnsweredEvent>()
            .Which.Should().Match<PuzzleAnsweredEvent>(e => e.StudentId == student && e.Points == 50 && e.Chips == 3);
    }

    [Fact]
    public void Confident_And_Wrong_Costs_30()
    {
        var attempt = PuzzleAttempt.Record(TextPuzzle(), Guid.NewGuid(), Wager.High, "[2, 4, 6]", new DefaultPayoutTable());
        attempt.IsCorrect.Should().BeFalse();
        attempt.Points.Should().Be(-30);
    }

    [Fact]
    public void Cannot_Answer_A_Draft_Or_With_An_Empty_Answer()
    {
        var table = new DefaultPayoutTable();
        FluentActions.Invoking(() => PuzzleAttempt.Record(TextPuzzle(publish: false), Guid.NewGuid(), Wager.Low, "x", table))
            .Should().Throw<DomainException>();
        FluentActions.Invoking(() => PuzzleAttempt.Record(TextPuzzle(), Guid.NewGuid(), Wager.Low, "  \n ", table))
            .Should().Throw<DomainException>();
    }

    // ─── Streak (UI-1) ───────────────────────────────────────────────────────

    private static readonly DateOnly Today = new(2026, 11, 29);

    [Fact]
    public void Streak_Counts_Consecutive_Days_Ending_Today() =>
        Streak.Count(new[] { Today, Today.AddDays(-1), Today.AddDays(-2), Today.AddDays(-4) }, Today).Should().Be(3);

    [Fact]
    public void Streak_Stays_Alive_Until_End_Of_Today() =>
        Streak.Count(new[] { Today.AddDays(-1), Today.AddDays(-2) }, Today).Should().Be(2);

    [Fact]
    public void Streak_Breaks_After_A_Missed_Day() =>
        Streak.Count(new[] { Today.AddDays(-2), Today.AddDays(-3) }, Today).Should().Be(0);

    [Fact]
    public void Streak_Counts_Several_Answers_On_One_Day_Once() =>
        Streak.Count(new[] { Today, Today, Today }, Today).Should().Be(1);
}
