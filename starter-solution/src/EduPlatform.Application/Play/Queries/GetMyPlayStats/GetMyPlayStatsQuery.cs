using Ardalis.Result;
using EduPlatform.Application.Common.Caching;
using EduPlatform.Application.Common.Interfaces;
using EduPlatform.Application.Play.Specifications;
using EduPlatform.Domain.Play;
using MediatR;

namespace EduPlatform.Application.Play.Queries.GetMyPlayStats;

/// <summary>Top-bar stats: ⭐ points (true sum, may be negative) and 🔥 daily streak.</summary>
public sealed record PlayStatsDto(int Points, int Streak, int Solved);

/// <summary>
/// Cached per user for 60 s; <c>SubmitGuessCommand</c> invalidates it.
/// (UI-1: replaces DH-1's GetMyPointsQuery so the top bar makes one call.)
/// </summary>
[Cached(60, Key = "PlayStats:{UserId}")]
public record GetMyPlayStatsQuery : IRequest<Result<PlayStatsDto>>;

public class GetMyPlayStatsQueryHandler : IRequestHandler<GetMyPlayStatsQuery, Result<PlayStatsDto>>
{
    private readonly IReadRepository<PuzzleAttempt> _attempts;
    private readonly ICurrentUserService _user;

    public GetMyPlayStatsQueryHandler(IReadRepository<PuzzleAttempt> attempts, ICurrentUserService user)
    {
        _attempts = attempts;
        _user = user;
    }

    public async Task<Result<PlayStatsDto>> Handle(GetMyPlayStatsQuery request, CancellationToken ct)
    {
        if (_user.UserId is not { } studentId) return Result.Unauthorized();

        var rows = await _attempts.ListAsync(new AttemptScoreRowsSpec(studentId), ct);
        var streak = Streak.Count(rows.Select(r => DateOnly.FromDateTime(r.AnsweredAt)), DateOnly.FromDateTime(DateTime.UtcNow));
        return Result.Success(new PlayStatsDto(rows.Sum(r => r.Points), streak, rows.Count(r => r.IsCorrect)));
    }
}
