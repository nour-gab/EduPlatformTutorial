using Ardalis.Result;
using Ardalis.Specification;
using EduPlatform.Application.Common.Behaviors;
using EduPlatform.Application.Common.Interfaces;
using EduPlatform.Application.Play.Commands.SubmitGuess;
using EduPlatform.Domain.Play;
using EduPlatform.UnitTests.Domain.Play;
using FluentAssertions;
using MediatR;
using NSubstitute;
using Xunit;
using EnrollmentAggregate = EduPlatform.Domain.Enrollment.Enrollment;

namespace EduPlatform.UnitTests.Application.Play;

/// <summary>DecodeHall DH-1: access, one-try rule and scoring for SubmitGuessCommand.</summary>
public class SubmitGuessCommandHandlerTests
{
    private readonly Guid _studentId = Guid.NewGuid();
    private readonly IReadRepository<Puzzle> _puzzles = Substitute.For<IReadRepository<Puzzle>>();
    private readonly IRepository<PuzzleAttempt> _attempts = Substitute.For<IRepository<PuzzleAttempt>>();
    private readonly IReadRepository<EnrollmentAggregate> _enrollments = Substitute.For<IReadRepository<EnrollmentAggregate>>();
    private readonly ICurrentUserService _user = Substitute.For<ICurrentUserService>();

    public SubmitGuessCommandHandlerTests()
    {
        _user.UserId.Returns(_studentId);
        _user.IsAuthenticated.Returns(true);
    }

    private SubmitGuessCommandHandler Sut() => new(_puzzles, _attempts, _enrollments, _user, new DefaultPayoutTable());

    private void Returns(Puzzle? p) =>
        _puzzles.FirstOrDefaultAsync(Arg.Any<ISpecification<Puzzle>>(), Arg.Any<CancellationToken>()).Returns(p);

    private static Puzzle CoursePuzzle()
    {
        var p = Puzzle.CreateGuessOutput(Guid.NewGuid(), Guid.NewGuid(), "T", "", "code", "python", "t", 1,
            AnswerMode.ExactText, "42", null, null);
        p.Publish();
        return p;
    }

    [Fact]
    public async Task Correct_High_Wager_Scores_50_And_Stores_The_Attempt()
    {
        Returns(PlayDomainTests.TextPuzzle());

        var result = await Sut().Handle(new SubmitGuessCommand(Guid.NewGuid(), 3, "[4, 6]"), default);

        result.IsSuccess.Should().BeTrue();
        result.Value.Points.Should().Be(50);
        result.Value.ExpectedAnswer.Should().Be("[4, 6]");
        await _attempts.Received(1).AddAsync(Arg.Is<PuzzleAttempt>(a => a.StudentId == _studentId && a.Points == 50), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Second_Attempt_Is_A_Conflict()
    {
        var puzzle = PlayDomainTests.TextPuzzle();
        Returns(puzzle);
        _attempts.FirstOrDefaultAsync(Arg.Any<ISpecification<PuzzleAttempt>>(), Arg.Any<CancellationToken>())
            .Returns(PuzzleAttempt.Record(puzzle, _studentId, Wager.Low, "x", new DefaultPayoutTable()));

        var result = await Sut().Handle(new SubmitGuessCommand(puzzle.Id, 3, "[4, 6]"), default);

        result.Status.Should().Be(ResultStatus.Conflict);
        await _attempts.DidNotReceive().AddAsync(Arg.Any<PuzzleAttempt>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Course_Puzzle_Without_Enrollment_Is_Forbidden()
    {
        Returns(CoursePuzzle());
        _enrollments.FirstOrDefaultAsync(Arg.Any<ISpecification<EnrollmentAggregate>>(), Arg.Any<CancellationToken>())
            .Returns((EnrollmentAggregate?)null);

        var result = await Sut().Handle(new SubmitGuessCommand(Guid.NewGuid(), 1, "42"), default);

        result.Status.Should().Be(ResultStatus.Forbidden);
    }

    [Fact]
    public async Task Course_Puzzle_With_Enrollment_Is_Allowed()
    {
        var puzzle = CoursePuzzle();
        Returns(puzzle);
        _enrollments.FirstOrDefaultAsync(Arg.Any<ISpecification<EnrollmentAggregate>>(), Arg.Any<CancellationToken>())
            .Returns(EnrollmentAggregate.Enroll(puzzle.CourseId!.Value, _studentId));

        var result = await Sut().Handle(new SubmitGuessCommand(puzzle.Id, 2, "41"), default);

        result.IsSuccess.Should().BeTrue();
        result.Value.Points.Should().Be(-10);
    }

    [Fact]
    public async Task Draft_Puzzle_Is_Not_Found()
    {
        Returns(PlayDomainTests.TextPuzzle(publish: false));
        var result = await Sut().Handle(new SubmitGuessCommand(Guid.NewGuid(), 1, "[4, 6]"), default);
        result.Status.Should().Be(ResultStatus.NotFound);
    }

    [Fact]
    public async Task ValidationBehavior_Returns_Invalid_Result_Instead_Of_Throwing()
    {
        var behavior = new ValidationBehavior<SubmitGuessCommand, Result<EduPlatform.Application.Play.GuessResultDto>>(
            new[] { new SubmitGuessCommandValidator() });
        var handlerCalled = false;

        var result = await behavior.Handle(new SubmitGuessCommand(Guid.NewGuid(), 0, ""),
            () => { handlerCalled = true; return Task.FromResult(Result<EduPlatform.Application.Play.GuessResultDto>.Success(null!)); },
            default);

        handlerCalled.Should().BeFalse();
        result.Status.Should().Be(ResultStatus.Invalid);
        result.ValidationErrors.Select(e => e.ErrorMessage).Should()
            .Contain("Place your wager: 1, 2 or 3 chips.").And.Contain("Type an answer before submitting.");
    }
}
