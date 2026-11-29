using EduPlatform.Application.Profiles;
using EduPlatform.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace EduPlatform.Infrastructure.Services;

/// <summary>IUserProfileService over ASP.NET Identity's UserManager (Ch.21).</summary>
public class UserProfileService : IUserProfileService
{
    private readonly UserManager<ApplicationUser> _users;
    public UserProfileService(UserManager<ApplicationUser> users) => _users = users;

    public async Task<UserProfile?> GetAsync(Guid userId, CancellationToken ct = default)
    {
        var u = await _users.FindByIdAsync(userId.ToString());
        return u is null ? null : new UserProfile(u.Id, u.Email ?? "", u.FullName, u.AvatarUrl, u.FriendsCount);
    }

    public async Task<bool> UpdateAsync(Guid userId, string fullName, string? avatarUrl, CancellationToken ct = default)
    {
        var u = await _users.FindByIdAsync(userId.ToString());
        if (u is null) return false;
        u.FullName = fullName;
        u.AvatarUrl = avatarUrl;
        var result = await _users.UpdateAsync(u);
        return result.Succeeded;
    }
}
