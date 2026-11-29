using Ardalis.Result;
using EduPlatform.Application.Enrollment.Commands.CompleteLesson;
using EduPlatform.Application.Enrollment.Commands.UpdateLessonProgress;
using EduPlatform.Application.Enrollment.Queries.GetLearningCourse;
using EduPlatform.Application.Enrollment.Queries.GetMyCourses;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduPlatform.Web.Controllers;

/// <summary>
/// Student dashboard: enrolled courses list + lesson player.
/// As described in Ch.18 §18.2.
/// </summary>
[Authorize]
public class MyCoursesController : Controller
{
    private readonly IMediator _mediator;

    public MyCoursesController(IMediator mediator) => _mediator = mediator;

    public async Task<IActionResult> Index()
    {
        var result = await _mediator.Send(new GetMyCoursesQuery());
        if (!result.IsSuccess)
            return View("Error", result.Errors.FirstOrDefault() ?? "An error occurred.");
        return View(result.Value);
    }

    [HttpGet("learn/{courseSlug}")]
    public async Task<IActionResult> Learn(string courseSlug, int? order = null)
    {
        var result = await _mediator.Send(new GetLearningCourseQuery(courseSlug, order));
        if (!result.IsSuccess)
        {
            return result.Status == ResultStatus.NotFound
                ? NotFound()
                : Forbid();        }
        return View(result.Value);
    }

    [HttpPost("learn/{courseSlug}/complete/{lessonOrder:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkLessonCompleted(string courseSlug, int lessonOrder, bool isLast = false)
    {
        var result = await _mediator.Send(new CompleteLessonCommand(courseSlug, lessonOrder));
        if (result.Status == ResultStatus.Forbidden) return Forbid();
        if (result.Status == ResultStatus.NotFound) return NotFound();
        if (!result.IsSuccess) TempData["Error"] = result.Errors.FirstOrDefault() ?? "Could not save progress.";

        // Move on to the next lesson (stay on the last one).
        return RedirectToAction(nameof(Learn), new { courseSlug, order = isLast ? lessonOrder : lessonOrder + 1 });
    }

    /// <summary>Heartbeat from lesson-progress.js: one minute of study on the open lesson.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordProgress(string courseSlug, Guid lessonId, int minutes = 1)
    {
        var result = await _mediator.Send(new UpdateLessonProgressCommand(courseSlug, lessonId, minutes));
        return result.IsSuccess ? NoContent() : StatusCode(result.Status == ResultStatus.NotFound ? 404 : 400);
    }
}
