using Ardalis.Result;
using EduPlatform.Application.Common.Interfaces;
using EduPlatform.Application.Play.Specifications;
using EduPlatform.Domain.Common;
using EduPlatform.Domain.Courses;
using EduPlatform.Domain.Play;
using FluentValidation;
using MediatR;

namespace EduPlatform.Application.Play.Commands.AuthorPuzzles;

// Ownership rules (same idea as UpdateCourseCommand, Ch.19):
//  • a course puzzle can be created by that course's instructor (or an admin);
//  • a global puzzle (no course) only by an admin;
//  • edit/publish/archive: the author or an admin.

public record CreatePuzzleCommand(Guid? CourseId, PuzzleInput Input) : IRequest<Result<Guid>>;
public record UpdatePuzzleCommand(Guid Id, byte[] RowVersion, PuzzleInput Input) : IRequest<Result>;
public record PublishPuzzleCommand(Guid Id) : IRequest<Result>;
public record ArchivePuzzleCommand(Guid Id) : IRequest<Result>;

// ─── Validation (runs in ValidationBehavior, enabled in DH-1.2) ───────────────

public class PuzzleInputValidator : AbstractValidator<PuzzleInput>
{
    public PuzzleInputValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(Puzzle.TitleMax);
        RuleFor(x => x.Prompt).MaximumLength(Puzzle.PromptMax);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(Puzzle.CodeMax);
        RuleFor(x => x.Language).NotEmpty().MaximumLength(Puzzle.LanguageMax);
        RuleFor(x => x.Topic).NotEmpty().MaximumLength(Puzzle.TopicMax);
        RuleFor(x => x.Difficulty).InclusiveBetween(1, 5);
        RuleFor(x => x.ExpectedAnswer).NotEmpty().WithMessage("The expected output is required.")
            .MaximumLength(Puzzle.AnswerMax);
        RuleFor(x => x.Explanation).MaximumLength(Puzzle.ExplanationMax);
        RuleFor(x => x.Choices)
            .Must(c => c is { Count: >= Puzzle.MinChoices and <= Puzzle.MaxChoices })
            .When(x => x.AnswerMode == AnswerMode.Choice)
            .WithMessage($"A multiple-choice puzzle needs {Puzzle.MinChoices} to {Puzzle.MaxChoices} choices.");
    }
}

public class CreatePuzzleCommandValidator : AbstractValidator<CreatePuzzleCommand>
{
    public CreatePuzzleCommandValidator() => RuleFor(x => x.Input).SetValidator(new PuzzleInputValidator());
}

public class UpdatePuzzleCommandValidator : AbstractValidator<UpdatePuzzleCommand>
{
    public UpdatePuzzleCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Input).SetValidator(new PuzzleInputValidator());
    }
}

// ─── Handlers ─────────────────────────────────────────────────────────────────

public class CreatePuzzleCommandHandler : IRequestHandler<CreatePuzzleCommand, Result<Guid>>
{
    private readonly IRepository<Puzzle> _puzzles;
    private readonly IReadRepository<Course> _courses;
    private readonly ICurrentUserService _user;

    public CreatePuzzleCommandHandler(IRepository<Puzzle> puzzles, IReadRepository<Course> courses, ICurrentUserService user)
    {
        _puzzles = puzzles;
        _courses = courses;
        _user = user;
    }

    public async Task<Result<Guid>> Handle(CreatePuzzleCommand req, CancellationToken ct)
    {
        if (_user.UserId is not { } userId) return Result.Unauthorized();
        var isAdmin = _user.IsInRole("Admin");

        if (req.CourseId is { } courseId && courseId != Guid.Empty)
        {
            var course = (await _courses.ListAsync(new CourseRefsSpec(new[] { courseId }), ct)).FirstOrDefault();
            if (course is null) return Result.Invalid(new ValidationError("CourseId", "Course not found.", null, ValidationSeverity.Error));
            if (course.InstructorId != userId && !isAdmin) return Result.Forbidden();
        }
        else if (!isAdmin)
        {
            return Result.Invalid(new ValidationError("CourseId",
                "Choose one of your courses. Only admins can add puzzles to the global practice pool.", null, ValidationSeverity.Error));
        }

        try
        {
            var i = req.Input;
            var puzzle = Puzzle.CreateGuessOutput(userId, req.CourseId, i.Title, i.Prompt, i.Code, i.Language, i.Topic,
                i.Difficulty, i.AnswerMode, i.ExpectedAnswer, i.Choices, i.Explanation);
            await _puzzles.AddAsync(puzzle, ct);
            return Result.Success(puzzle.Id);
        }
        catch (DomainException ex)
        {
            return Result.Error(new ErrorList(new[] { ex.Message }, null));
        }
    }
}

public class UpdatePuzzleCommandHandler : IRequestHandler<UpdatePuzzleCommand, Result>
{
    private readonly IRepository<Puzzle> _puzzles;
    private readonly ICurrentUserService _user;

    public UpdatePuzzleCommandHandler(IRepository<Puzzle> puzzles, ICurrentUserService user)
    {
        _puzzles = puzzles;
        _user = user;
    }

    public async Task<Result> Handle(UpdatePuzzleCommand req, CancellationToken ct)
    {
        var (puzzle, denied) = await PuzzleOwnership.LoadOwnedAsync(_puzzles, _user, req.Id, ct);
        if (denied is not null) return denied;

        if (req.RowVersion is { Length: > 0 } && !req.RowVersion.SequenceEqual(puzzle!.RowVersion))
            return Result.Conflict();

        try
        {
            var i = req.Input;
            puzzle!.Edit(i.Title, i.Prompt, i.Code, i.Language, i.Topic, i.Difficulty, i.AnswerMode,
                         i.ExpectedAnswer, i.Choices, i.Explanation);
            await _puzzles.UpdateAsync(puzzle, ct);
            return Result.Success();
        }
        catch (DomainException ex)
        {
            return Result.Error(new ErrorList(new[] { ex.Message }, null));
        }
    }
}

public class PublishPuzzleCommandHandler : IRequestHandler<PublishPuzzleCommand, Result>
{
    private readonly IRepository<Puzzle> _puzzles;
    private readonly ICurrentUserService _user;

    public PublishPuzzleCommandHandler(IRepository<Puzzle> puzzles, ICurrentUserService user)
    {
        _puzzles = puzzles;
        _user = user;
    }

    public async Task<Result> Handle(PublishPuzzleCommand req, CancellationToken ct)
    {
        var (puzzle, denied) = await PuzzleOwnership.LoadOwnedAsync(_puzzles, _user, req.Id, ct);
        if (denied is not null) return denied;
        try
        {
            puzzle!.Publish();
            return Result.Success();
        }
        catch (DomainException ex)
        {
            return Result.Error(new ErrorList(new[] { ex.Message }, null));
        }
    }
}

public class ArchivePuzzleCommandHandler : IRequestHandler<ArchivePuzzleCommand, Result>
{
    private readonly IRepository<Puzzle> _puzzles;
    private readonly ICurrentUserService _user;

    public ArchivePuzzleCommandHandler(IRepository<Puzzle> puzzles, ICurrentUserService user)
    {
        _puzzles = puzzles;
        _user = user;
    }

    public async Task<Result> Handle(ArchivePuzzleCommand req, CancellationToken ct)
    {
        var (puzzle, denied) = await PuzzleOwnership.LoadOwnedAsync(_puzzles, _user, req.Id, ct);
        if (denied is not null) return denied;
        puzzle!.Archive();
        return Result.Success();
    }
}

internal static class PuzzleOwnership
{
    /// <summary>Loads a puzzle the current user may change (author or admin), or the Result to return instead.</summary>
    public static async Task<(Puzzle? Puzzle, Result? Denied)> LoadOwnedAsync(
        IReadRepository<Puzzle> puzzles, ICurrentUserService user, Guid id, CancellationToken ct)
    {
        if (user.UserId is not { } userId) return (null, Result.Unauthorized());
        var puzzle = await puzzles.FirstOrDefaultAsync(new PuzzleByIdSpec(id), ct);
        if (puzzle is null) return (null, Result.NotFound());
        if (puzzle.AuthorId != userId && !user.IsInRole("Admin")) return (null, Result.Forbidden());
        return (puzzle, null);
    }
}
