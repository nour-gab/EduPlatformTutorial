using Ardalis.Result;
using EduPlatform.Application.Common.Caching;
using EduPlatform.Application.Common.Interfaces;
using MediatR;

namespace EduPlatform.Application.Profiles.Commands.UpdateProfile;

/// <summary>Updates the current user's display name / avatar and refreshes the cached user card (§21.3).</summary>
[InvalidatesCache("UserCard:{UserId}")]
public record UpdateProfileCommand(string FullName, string? AvatarUrl) : IRequest<Result>;

public class UpdateProfileCommandHandler : IRequestHandler<UpdateProfileCommand, Result>
{
    private readonly IUserProfileService _profiles;
    private readonly ICurrentUserService _currentUser;

    public UpdateProfileCommandHandler(IUserProfileService profiles, ICurrentUserService currentUser)
    {
        _profiles = profiles;
        _currentUser = currentUser;
    }

    public async Task<Result> Handle(UpdateProfileCommand req, CancellationToken ct)
    {
        if (_currentUser.UserId is not { } userId) return Result.Unauthorized();

        // Validated here: FluentValidation validators aren't registered in DI in this codebase yet.
        var errors = new List<ValidationError>();
        if (string.IsNullOrWhiteSpace(req.FullName) || req.FullName.Trim().Length > 200)
            errors.Add(new ValidationError(nameof(req.FullName), "Full name is required (max 200 characters).", null, ValidationSeverity.Error));
        if (!string.IsNullOrWhiteSpace(req.AvatarUrl)
            && (req.AvatarUrl.Length > 500
                || !Uri.TryCreate(req.AvatarUrl.Trim(), UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)))
            errors.Add(new ValidationError(nameof(req.AvatarUrl), "Avatar URL must be an absolute http(s) URL.", null, ValidationSeverity.Error));
        if (errors.Count > 0) return Result.Invalid(errors);

        var ok = await _profiles.UpdateAsync(
            userId, req.FullName.Trim(),
            string.IsNullOrWhiteSpace(req.AvatarUrl) ? null : req.AvatarUrl.Trim(), ct);
        return ok ? Result.Success() : Result.NotFound();
    }
}
