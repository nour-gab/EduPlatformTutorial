using EduPlatform.Application.Play.Queries.GetMyPoints;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace EduPlatform.Web.ViewComponents;

/// <summary>
/// ⭐ points in the navbar (DH-1, look from diagrams/ref_ui/Student_portal.png).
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
            var result = await _mediator.Send(new GetMyPointsQuery());
            if (!result.IsSuccess) return Content(string.Empty);
            return View(Math.Max(0, result.Value));
        }
        catch (Exception)
        {
            // A navbar badge must never take the page down.
            return Content(string.Empty);
        }
    }
}
