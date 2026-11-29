using System.ComponentModel.DataAnnotations;
using Ardalis.Result;
using EduPlatform.Application.Courses.Commands.ArchiveCourse;
using EduPlatform.Application.Courses.Commands.CreateCourse;
using EduPlatform.Application.Courses.Commands.SubmitCourseForReview;
using EduPlatform.Application.Courses.Commands.UpdateCourse;
using EduPlatform.Application.Courses.Queries.GetCategories;
using EduPlatform.Application.Courses.Queries.GetCourseForEdit;
using EduPlatform.Application.Courses.Queries.GetInstructorCourses;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EduPlatform.Web.Controllers;

/// <summary>
/// Instructor portal (Ch.19 §19.2).
/// Controller-level "InstructorOnly" policy; per-course actions add the resource-based
/// "CourseOwner" policy (Edit GET) or an ownership check inside the command handler.
/// </summary>
[Authorize(Policy = "InstructorOnly")]
public class InstructorController : Controller
{
    private readonly IMediator _mediator;
    private readonly IAuthorizationService _auth;

    public InstructorController(IMediator mediator, IAuthorizationService auth)
    {
        _mediator = mediator;
        _auth = auth;
    }

    // GET /Instructor — authorization by construction: the query only returns my courses (§19.7)
    public async Task<IActionResult> Index()
    {
        var result = await _mediator.Send(new GetInstructorCoursesQuery());
        if (!result.IsSuccess) return BadRequest();
        return View(result.Value);
    }

    [HttpGet]
    public async Task<IActionResult> Create() => await WizardView(new CreateCourseVm());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateCourseVm vm)
    {
        if (!ModelState.IsValid) return await WizardView(vm);

        var result = await _mediator.Send(new CreateCourseCommand(
            vm.Slug, vm.Title, vm.Description,
            vm.PriceAmount, vm.PriceCurrency, vm.CategoryId,
            ToLessonInputs(vm.Lessons)));

        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, ErrorMessage(result));
            return await WizardView(vm);
        }

        TempData["Success"] = "Course created as a draft. Submit it for review from My courses when it's ready.";
        return RedirectToAction(nameof(Edit), new { id = result.Value });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var result = await _mediator.Send(new GetCourseForEditQuery(id));
        if (result.Status == ResultStatus.NotFound) return NotFound();
        if (!result.IsSuccess) return BadRequest();

        // Resource-based authorization (Ch.10 / §19.2): only the owner (or Admin) may edit.
        var authResult = await _auth.AuthorizeAsync(User, result.Value, "CourseOwner");
        if (!authResult.Succeeded) return Forbid();

        return await WizardView(MapToEditVm(result.Value));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditCourseVm vm)
    {
        if (!ModelState.IsValid) return await WizardView(vm);

        var result = await _mediator.Send(new UpdateCourseCommand(
            vm.Id, vm.RowVersion,
            vm.Slug, vm.Title, vm.Description,
            vm.PriceAmount, vm.PriceCurrency, vm.CategoryId,
            ToLessonInputs(vm.Lessons)));

        if (result.Status == ResultStatus.Forbidden) return Forbid();
        if (result.Status == ResultStatus.NotFound) return NotFound();
        if (result.Status == ResultStatus.Conflict)
        {
            // §19.3: concurrency conflicts are user errors, not bugs.
            ModelState.AddModelError(string.Empty,
                "This course was modified by someone else since you opened it. Reload the page and try again.");
            return await WizardView(vm);
        }
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, ErrorMessage(result));
            return await WizardView(vm);
        }

        TempData["Success"] = "Course saved.";
        return RedirectToAction(nameof(Index));
    }

    // Ch.20: instructors no longer publish directly — an admin approves the submission.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitForReview(Guid id)
    {
        var result = await _mediator.Send(new SubmitCourseForReviewCommand(id));
        if (result.Status == ResultStatus.Forbidden) return Forbid();
        if (result.IsSuccess) TempData["Success"] = "Course submitted for review. An admin will approve it shortly.";
        else TempData["Error"] = ErrorMessage(result, "Could not submit course.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(Guid id)
    {
        var result = await _mediator.Send(new ArchiveCourseCommand(id));
        if (result.Status == ResultStatus.Forbidden) return Forbid();
        if (result.IsSuccess) TempData["Success"] = "Course archived.";
        else TempData["Error"] = ErrorMessage(result, "Could not archive course.");
        return RedirectToAction(nameof(Index));
    }

    // ─── Helpers ──────────────────────────────────────────────────────────────

    private async Task<IActionResult> WizardView(CreateCourseVm vm)
    {
        var categories = await _mediator.Send(new GetCategoriesQuery());
        ViewBag.Categories = new SelectList(
            categories.IsSuccess ? categories.Value : Array.Empty<CategoryDto>(),
            nameof(CategoryDto.Id), nameof(CategoryDto.Name), vm.CategoryId);
        return View("Wizard", vm);
    }

    private static string ErrorMessage(Ardalis.Result.IResult result, string fallback = "An error occurred.") =>
        result.ValidationErrors.FirstOrDefault()?.ErrorMessage
        ?? result.Errors.FirstOrDefault()
        ?? fallback;

    /// <summary>Row position = lesson order. Completely blank rows are ignored.</summary>
    private static List<LessonInput> ToLessonInputs(IEnumerable<LessonRowVm> rows) =>
        rows.Where(r => !string.IsNullOrWhiteSpace(r.Title) || !string.IsNullOrWhiteSpace(r.ContentMarkdown))
            .Select(r => new LessonInput(r.Id, r.Title ?? string.Empty, r.ContentMarkdown ?? string.Empty, r.IsPreview))
            .ToList();

    private static EditCourseVm MapToEditVm(CourseForEditDto dto) => new()
    {
        Id            = dto.Id,
        RowVersion    = dto.RowVersion,
        Slug          = dto.Slug,
        Title         = dto.Title,
        Description   = dto.Description,
        PriceAmount   = dto.PriceAmount,
        PriceCurrency = dto.PriceCurrency,
        CategoryId    = dto.CategoryId,
        Status        = dto.Status.ToString(),
        Lessons       = dto.Lessons.Select(l => new LessonRowVm
        {
            Id              = l.Id,
            Title           = l.Title,
            Order           = l.Order,
            ContentMarkdown = l.ContentMarkdown,
            IsPreview       = l.IsPreview,
        }).ToList(),
    };
}

// ─── ViewModels ───────────────────────────────────────────────────────────────

public class CreateCourseVm
{
    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(80, MinimumLength = 3)]
    [RegularExpression("^[a-z0-9-]+$", ErrorMessage = "Slug may contain only lowercase letters, digits and hyphens.")]
    public string Slug { get; set; } = string.Empty;

    [Required, StringLength(5000)]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Price"), Range(0, 100000)]
    public decimal PriceAmount { get; set; }

    [Display(Name = "Currency"), Required]
    public string PriceCurrency { get; set; } = "USD";

    [Display(Name = "Category"), Required(ErrorMessage = "Choose a category.")]
    public Guid CategoryId { get; set; }

    public List<LessonRowVm> Lessons { get; set; } = new();
}

public class EditCourseVm : CreateCourseVm
{
    public Guid Id { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public string Status { get; set; } = string.Empty;
}

public class LessonRowVm
{
    public Guid? Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int Order { get; set; }
    public string ContentMarkdown { get; set; } = string.Empty;

    [Display(Name = "Free preview")]
    public bool IsPreview { get; set; }
}
