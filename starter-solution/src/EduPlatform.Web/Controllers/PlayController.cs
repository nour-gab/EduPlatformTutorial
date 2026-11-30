using Ardalis.Result;
using EduPlatform.Application.Play;
using EduPlatform.Application.Play.Commands.SubmitGuess;
using EduPlatform.Application.Play.Queries.GetMyPlayStats;
using EduPlatform.Application.Play.Queries.GetPlayHub;
using EduPlatform.Application.Play.Queries.GetPuzzleForPlay;
using EduPlatform.Web.ViewModels;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduPlatform.Web.Controllers;

/// <summary>
/// DecodeHall "Play" area (DH-1): Guess the Output with Confidence Betting.
/// /play → pick a world · /play/world/{key} → that world's full adventure map (UI-1)
/// /play/{id} → wager + answer, or the reveal once answered.
/// </summary>
[Authorize]
[Route("play")]
public class PlayController : Controller
{
    private readonly IMediator _mediator;

    public PlayController(IMediator mediator) => _mediator = mediator;

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var result = await _mediator.Send(new GetPlayHubQuery());
        if (!result.IsSuccess) return BadRequest();
        var stats = await _mediator.Send(new GetMyPlayStatsQuery());
        return View(new PlayHomeVm(result.Value, PlayMap.Build(result.Value), stats.IsSuccess ? stats.Value.Streak : 0));
    }

    [HttpGet("world/{key}")]
    public async Task<IActionResult> World(string key)
    {
        var result = await _mediator.Send(new GetPlayHubQuery());
        if (!result.IsSuccess) return BadRequest();
        var worlds = PlayMap.Build(result.Value);
        var world = worlds.FirstOrDefault(w => string.Equals(w.Info.Key, key, StringComparison.OrdinalIgnoreCase));
        if (world is null) return NotFound();
        return View(new PlayWorldPageVm(world, worlds));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Puzzle(Guid id) => await PuzzleView(id, new GuessFormVm());

    [HttpPost("{id:guid}/guess"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Guess(Guid id, GuessFormVm form)
    {
        var result = await _mediator.Send(new SubmitGuessCommand(id, form.Chips ?? 0, form.Answer ?? string.Empty));

        switch (result.Status)
        {
            case ResultStatus.Ok:
                TempData["PlayOutcome"] = result.Value.IsCorrect ? "correct" : "wrong";
                return RedirectToAction(nameof(Puzzle), new { id });
            case ResultStatus.NotFound:
                return NotFound();
            case ResultStatus.Forbidden:
                return Forbid();
            case ResultStatus.Conflict:
                TempData["Error"] = "You've already answered this puzzle — one wager per drill.";
                return RedirectToAction(nameof(Puzzle), new { id });
        }

        // Invalid / Error: show the messages and keep what the student typed.
        foreach (var e in result.ValidationErrors) ModelState.AddModelError(string.Empty, e.ErrorMessage);
        foreach (var e in result.Errors) ModelState.AddModelError(string.Empty, e);
        return await PuzzleView(id, form);
    }

    private async Task<IActionResult> PuzzleView(Guid id, GuessFormVm form)
    {
        var result = await _mediator.Send(new GetPuzzleForPlayQuery(id));
        if (result.Status == ResultStatus.NotFound) return NotFound();
        if (result.Status == ResultStatus.Forbidden)
        {
            TempData["Error"] = "This drill belongs to a course you're not enrolled in.";
            return RedirectToAction(nameof(Index));
        }
        if (!result.IsSuccess) return BadRequest();

        // Where this level sits on its world map (breadcrumb + "Next level"). Previews of drafts have none.
        var hub = await _mediator.Send(new GetPlayHubQuery());
        var level = hub.IsSuccess ? PlayMap.Locate(PlayMap.Build(hub.Value), id) : null;
        return View("Puzzle", new PuzzlePageVm(result.Value, form, level));
    }
}

public class GuessFormVm
{
    public int? Chips { get; set; }
    public string? Answer { get; set; }
}

public record PuzzlePageVm(PuzzlePlayDto Puzzle, GuessFormVm Form, LevelContext? Level);
