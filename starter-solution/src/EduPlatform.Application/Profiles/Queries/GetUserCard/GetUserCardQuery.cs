using Ardalis.Result;
using EduPlatform.Application.Common.Caching;
using EduPlatform.Application.Common.Interfaces;
using MediatR;

namespace EduPlatform.Application.Profiles.Queries.GetUserCard;

/// <summary>
/// Sidebar user card (Ch.21 §21.3). Cached 24 h per user: names rarely change, and
/// UpdateProfileCommand invalidates "UserCard:{UserId}" when they do.
/// </summary>
[Cached(86400, Key = "UserCard:{UserId}")]
public record GetUserCardQuery : IRequest<Result<UserCardDto>>;

/// <summary>
/// The chapter returns ready-made avatar HTML; we return the parts instead and let Razor encode them,
/// because the initials come from user input (Html.Raw of user data = XSS).
/// </summary>
public record UserCardDto(string FullName, string? AvatarUrl, string Initials, int FriendsCount);

public class GetUserCardQueryHandler : IRequestHandler<GetUserCardQuery, Result<UserCardDto>>
{
    private readonly IUserProfileService _profiles;
    private readonly ICurrentUserService _currentUser;

    public GetUserCardQueryHandler(IUserProfileService profiles, ICurrentUserService currentUser)
    {
        _profiles = profiles;
        _currentUser = currentUser;
    }

    public async Task<Result<UserCardDto>> Handle(GetUserCardQuery req, CancellationToken ct)
    {
        if (_currentUser.UserId is not { } userId) return Result.Unauthorized();

        var user = await _profiles.GetAsync(userId, ct);
        if (user is null) return Result.NotFound();

        return Result.Success(new UserCardDto(
            user.FullName,
            string.IsNullOrWhiteSpace(user.AvatarUrl) ? null : user.AvatarUrl,
            Initials(user.FullName),
            user.FriendsCount));
    }

    /// <summary>"Annette Black" → "AB" (§21.3 initials avatar).</summary>
    public static string Initials(string fullName) =>
        string.Concat(fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                              .Take(2)
                              .Select(w => char.ToUpperInvariant(w[0])));
}
