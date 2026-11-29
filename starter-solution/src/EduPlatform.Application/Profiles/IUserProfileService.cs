namespace EduPlatform.Application.Profiles;

/// <summary>
/// Reads/updates the profile fields of ApplicationUser. Implemented in Infrastructure with
/// UserManager, so Application stays free of ASP.NET Identity (same idea as IUserLookupService).
/// </summary>
public interface IUserProfileService
{
    Task<UserProfile?> GetAsync(Guid userId, CancellationToken ct = default);
    Task<bool> UpdateAsync(Guid userId, string fullName, string? avatarUrl, CancellationToken ct = default);
}

public record UserProfile(Guid Id, string Email, string FullName, string? AvatarUrl, int FriendsCount);
