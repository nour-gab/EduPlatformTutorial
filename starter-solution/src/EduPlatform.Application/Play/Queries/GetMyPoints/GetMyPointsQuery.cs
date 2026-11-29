using Ardalis.Result;
using EduPlatform.Application.Common.Caching;
using EduPlatform.Application.Common.Interfaces;
using EduPlatform.Application.Play.Specifications;
using EduPlatform.Domain.Play;
using MediatR;

namespace EduPlatform.Application.Play.Queries.GetMyPoints;

/// <summary>
/// The navbar total. It's the true sum and can be negative (the ledger is honest, for calibration);
/// the view shows max(0, total). Cached per user for 60 s; <c>SubmitGuessCommand</c> invalidates it.
/// </summary>
[Cached(60, Key = "PlayPoints:{UserId}")]
public record GetMyPointsQuery : IRequest<Result<int>>;

public class GetMyPointsQueryHandler : IRequestHandler<GetMyPointsQuery, Result<int>>
{
    private readonly IReadRepository<PuzzleAttempt> _attempts;
    private readonly ICurrentUserService _user;

    public GetMyPointsQueryHandler(IReadRepository<PuzzleAttempt> attempts, ICurrentUserService user)
    {
        _attempts = attempts;
        _user = user;
    }

    public async Task<Result<int>> Handle(GetMyPointsQuery request, CancellationToken ct)
    {
        if (_user.UserId is not { } studentId) return Result.Unauthorized();
        var points = await _attempts.ListAsync(new PointsByStudentSpec(studentId), ct);
        return Result.Success(points.Sum());
    }
}
