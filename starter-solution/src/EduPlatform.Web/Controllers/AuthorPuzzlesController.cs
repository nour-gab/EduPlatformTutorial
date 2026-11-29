using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Ardalis.Result;
using EduPlatform.Application.Play;
using EduPlatform.Application.Play.Commands.AuthorPuzzles;
using EduPlatform.Application.Play.Queries.AuthorPuzzles;
using EduPlatform.Domain.Play;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EduPlatform.Web.Controllers;

/// <summary>
/// DecodeHall DH-1: instructors author Guess-the-Output drills on their courses; admins can also
/// author global practice drills. Ownership is enforced in the command handlers.
/// </summary>
[Authorize(Policy = "InstructorOrAdmin")]
public class AuthorPuzzlesController : Controller
{
    private readonly IMediator _mediator;

    public AuthorPuzzlesController(IMediator mediator) => _mediator = mediator;

    public async Task<IActionResult> Index()
    {
        var result = await _mediator.Send(new GetAuthorPuzzlesQuery());
        if (!result.IsSuccess) return BadRequest();
        return View(result.Value);
    }

    [HttpGet]
    public async Task<IActionResult> Create() => await FormView(new PuzzleFormVm());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PuzzleFormVm vm)
    {
        if (!ModelState.IsValid) return await FormView(vm);

        var result = await _mediator.Send(new CreatePuzzleCommand(vm.CourseId, vm.ToInput()));
        if (result.Status == ResultStatus.Forbidden) return Forbid();
        if (!result.IsSuccess) return await FormView(vm, result);

        TempData["Success"] = "Drill saved as a draft. Preview it, then publish when it's ready.";
        return RedirectToAction(nameof(Edit), new { id = result.Value });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var result = await _mediator.Send(new GetPuzzleForEditQuery(id));
        if (result.Status == ResultStatus.NotFound) return NotFound();
        if (result.Status == ResultStatus.Forbidden) return Forbid();
        if (!result.IsSuccess) return BadRequest();
        return await FormView(PuzzleFormVm.From(result.Value));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(PuzzleFormVm vm)
    {
        if (vm.Id is not { } id) return BadRequest();
        if (!ModelState.IsValid) return await FormView(vm);

        var result = await _mediator.Send(new UpdatePuzzleCommand(id, vm.RowVersion, vm.ToInput()));
        if (result.Status == ResultStatus.NotFound) return NotFound();
        if (result.Status == ResultStatus.Forbidden) return Forbid();
        if (result.Status == ResultStatus.Conflict)
        {
            ModelState.AddModelError(string.Empty, "Someone else saved this drill since you opened it. Reload and try again.");
            return await FormView(vm);
        }
        if (!result.IsSuccess) return await FormView(vm, result);

        TempData["Success"] = "Drill saved.";
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Publish(Guid id)
    {
        var result = await _mediator.Send(new PublishPuzzleCommand(id));
        if (result.Status == ResultStatus.Forbidden) return Forbid();
        if (result.IsSuccess) TempData["Success"] = "Published — students can play it now. Its code and answer are now locked.";
        else TempData["Error"] = result.Errors.FirstOrDefault() ?? "Could not publish.";
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(Guid id)
    {
        var result = await _mediator.Send(new ArchivePuzzleCommand(id));
        if (result.Status == ResultStatus.Forbidden) return Forbid();
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? "Drill archived." : "Could not archive.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> FormView(PuzzleFormVm vm, Ardalis.Result.IResult? failed = null)
    {
        if (failed is not null)
        {
            foreach (var e in failed.ValidationErrors) ModelState.AddModelError(string.Empty, e.ErrorMessage);
            foreach (var e in failed.Errors) ModelState.AddModelError(string.Empty, e);
        }

        var courses = await _mediator.Send(new GetPuzzleCourseOptionsQuery());
        ViewBag.Courses = new SelectList(
            courses.IsSuccess ? courses.Value : Array.Empty<CourseOptionDto>(),
            nameof(CourseOptionDto.Id), nameof(CourseOptionDto.Title), vm.CourseId);
        return View("Edit", vm);
    }
}

public class PuzzleFormVm
{
    /// <summary>Separates choices in the choices textarea (choices may span several lines).</summary>
    public const string ChoiceSeparator = "---";

    public Guid? Id { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public PuzzleStatus Status { get; set; }
    public int Attempts { get; set; }
    public string? CourseTitle { get; set; }

    [Display(Name = "Course")]
    public Guid? CourseId { get; set; }

    [Required, StringLength(Puzzle.TitleMax)]
    public string Title { get; set; } = string.Empty;

    [StringLength(Puzzle.PromptMax), Display(Name = "Prompt (optional)")]
    public string? Prompt { get; set; }

    [Required, StringLength(Puzzle.CodeMax)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(Puzzle.LanguageMax)]
    public string Language { get; set; } = "python";

    [Required, StringLength(Puzzle.TopicMax)]
    public string Topic { get; set; } = string.Empty;

    [Range(1, 5)]
    public int Difficulty { get; set; } = 2;

    [Display(Name = "Answer type")]
    public AnswerMode AnswerMode { get; set; } = AnswerMode.ExactText;

    [Required(ErrorMessage = "The expected output is required."), StringLength(Puzzle.AnswerMax), Display(Name = "Expected output")]
    public string ExpectedAnswer { get; set; } = string.Empty;

    [Display(Name = "Choices")]
    public string? ChoicesText { get; set; }

    [StringLength(Puzzle.ExplanationMax), Display(Name = "Explanation (shown after answering)")]
    public string? Explanation { get; set; }

    public bool IsLocked => Status == PuzzleStatus.Published;

    public PuzzleInput ToInput() => new(
        Title, Prompt ?? string.Empty, Code, Language, Topic, Difficulty, AnswerMode, ExpectedAnswer,
        AnswerMode == AnswerMode.Choice ? SplitChoices(ChoicesText) : null, Explanation);

    public static PuzzleFormVm From(PuzzleForEditDto dto) => new()
    {
        Id = dto.Id,
        RowVersion = dto.RowVersion,
        Status = dto.Status,
        Attempts = dto.Attempts,
        CourseId = dto.CourseId,
        CourseTitle = dto.CourseTitle,
        Title = dto.Input.Title,
        Prompt = dto.Input.Prompt,
        Code = dto.Input.Code,
        Language = dto.Input.Language,
        Topic = dto.Input.Topic,
        Difficulty = dto.Input.Difficulty,
        AnswerMode = dto.Input.AnswerMode,
        ExpectedAnswer = dto.Input.ExpectedAnswer,
        ChoicesText = dto.Input.Choices is { Count: > 0 } c ? string.Join($"\n{ChoiceSeparator}\n", c) : null,
        Explanation = dto.Input.Explanation,
    };

    private static List<string> SplitChoices(string? text) =>
        string.IsNullOrWhiteSpace(text)
            ? new List<string>()
            : Regex.Split(text.Replace("\r\n", "\n"), @"^\s*---\s*$", RegexOptions.Multiline)
                   .Select(c => c.Trim('\n'))
                   .Where(c => !string.IsNullOrWhiteSpace(c))
                   .ToList();
}
