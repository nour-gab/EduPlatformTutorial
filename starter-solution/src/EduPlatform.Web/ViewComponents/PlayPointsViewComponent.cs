using EduPlatform.Application.Play.Queries.GetMyPlayStats;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace EduPlatform.Web.ViewComponents;

/// <summary>
/// ⭐ points + 🔥 streak in the top bar (as in diagrams/ref_ui/Student_portal.png).
/// A view component, not ViewBag: every page shows it, but no controller should have to fetch it.
/// The ledger can go negative; the badge shows max(0, total).
/// </summary>
public class PlayPointsViewComponent : ViewComponent
{
    private readonly IMediator _mediator;

    public PlayPointsViewComponent(IMediator mediator) => _mediator = mediator;

    public async Task<IViewComponentResult> InvokeAsync()
    {
        try
        {
            var result = await _mediator.Send(new GetMyPlayStatsQuery());
            if (!result.IsSuccess) return Content(string.Empty);
            return View(result.Value with { Points = Math.Max(0, result.Value.Points) });
        }
        catch (Exception)
        {
            // A top-bar badge must never take the page down.
            return Content(string.Empty);
        }
    }
}
