using EduPlatform.Application.Play.Queries.GetMyPlayStats;
using EduPlatform.Application.Activity.Queries.GetWeeklyActivity;
using EduPlatform.Application.Enrollment.Queries.GetMyCourses;
using EduPlatform.Application.Enrollment.Queries.GetMyCoursesSummary;
using EduPlatform.Application.Profiles.Queries.GetUserCard;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace EduPlatform.Web.ViewComponents;

/// <summary>
/// Right sidebar (Ch.21 §21.2): user card + weekly activity + "My courses".
/// Each section is its own query with its own per-user cache TTL (24 h / 5 min / 60 s).
/// A failing section renders as missing instead of breaking the page.
/// </summary>
public class ProfileSidebarViewComponent : ViewComponent
{
    private readonly IMediator _mediator;
    private readonly ILogger<ProfileSidebarViewComponent> _logger;

    public ProfileSidebarViewComponent(IMediator mediator, ILogger<ProfileSidebarViewComponent> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (UserClaimsPrincipal?.FindFirst("sub")?.Value is null)
            return View(new ProfileSidebarVm(null, null, Array.Empty<MyCourseDto>(), null));

        // Awaited one by one (the chapter uses Task.WhenAll): all three share the request's scoped
        // DbContext, which EF Core can't use concurrently. On warm caches these cost ~0 ms anyway.
        var userCard = await TrySend(new GetUserCardQuery());
        var activity = await TrySend(new GetWeeklyActivityQuery());
        var myCourses = await TrySend(new GetMyCoursesSummaryQuery(Limit: 3));
        var play = await TrySend(new GetMyPlayStatsQuery()); // UI-1 stats card (cached, shared with the top bar)

        return View(new ProfileSidebarVm(userCard, activity, myCourses ?? Array.Empty<MyCourseDto>(), play));
    }

    private async Task<T?> TrySend<T>(IRequest<Ardalis.Result.Result<T>> query) where T : class
    {
        try
        {
            var result = await _mediator.Send(query);
            return result.IsSuccess ? result.Value : null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Sidebar section {Query} failed", query.GetType().Name);
            return null;
        }
    }
}

public record ProfileSidebarVm(
    UserCardDto? UserCard,
    WeeklyActivityDto? Activity,
    IReadOnlyList<MyCourseDto> MyCourses,
    PlayStatsDto? Play);
