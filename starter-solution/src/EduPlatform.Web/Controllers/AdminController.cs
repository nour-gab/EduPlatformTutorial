using Ardalis.Result;
using EduPlatform.Application.Admin.Commands;
using EduPlatform.Application.Admin.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduPlatform.Web.Controllers;

/// <summary>
/// Admin dashboard (Ch.20 §20.2). Uses the Ch.10 "AdminDashboard" policy
/// (Admin role + active in the last 24 h) — stricter than the chapter's "AdminOnly".
/// Approve/Reject are IAdminCommands, so AdminAuditBehavior logs them automatically.
/// </summary>
[Authorize(Policy = "AdminDashboard")]
public class AdminController : Controller
{
    private readonly IMediator _mediator;

    public AdminController(IMediator mediator) => _mediator = mediator;

    // GET /Admin — no [Cached]: freshness matters here (§20.3). The chapter's [ResponseCache(30)] is
    // omitted: pages containing antiforgery tokens (the navbar's sign-out form) are always no-store.
    public async Task<IActionResult> Index()
    {
        var stats = await _mediator.Send(new GetDashboardStatsQuery());
        var enrollments = await _mediator.Send(new GetEnrollmentsTimeSeriesQuery(Days: 30));
        var topCategories = await _mediator.Send(new GetTopCategoriesQuery());
        var recent = await _mediator.Send(new GetRecentAdminActionsQuery(Take: 10));

        if (!stats.IsSuccess || !enrollments.IsSuccess || !topCategories.IsSuccess || !recent.IsSuccess)
            return View("Error");

        return View(new AdminDashboardVm(stats.Value, enrollments.Value, topCategories.Value, recent.Value));
    }

    [HttpGet("admin/courses/pending")]
    public async Task<IActionResult> PendingCourses()
    {
        var result = await _mediator.Send(new GetPendingCoursesQuery());
        return View(result.IsSuccess ? result.Value : Array.Empty<PendingCourseDto>());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveCourse(Guid courseId)
    {
        var result = await _mediator.Send(new ApproveCourseCommand(courseId));
        SetFlash(result, "Course approved and published.");
        return RedirectToAction(nameof(PendingCourses));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectCourse(Guid courseId, string? reason)
    {
        var result = await _mediator.Send(new RejectCourseCommand(courseId, reason));
        SetFlash(result, "Course sent back to the instructor as a draft.");
        return RedirectToAction(nameof(PendingCourses));
    }

    private void SetFlash(Result result, string success)
    {
        if (result.IsSuccess) TempData["Success"] = success;
        else TempData["Error"] = result.Errors.FirstOrDefault()
                                 ?? result.ValidationErrors.FirstOrDefault()?.ErrorMessage
                                 ?? "The action failed.";
    }
}

public record AdminDashboardVm(
    DashboardStatsDto Stats,
    TimeSeriesDto Enrollments,
    IReadOnlyList<TopCategoryDto> TopCategories,
    IReadOnlyList<AdminActionDto> RecentActions);
