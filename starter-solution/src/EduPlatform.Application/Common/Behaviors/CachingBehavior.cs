using System.Reflection;
using Ardalis.Result;
using EduPlatform.Application.Common.Caching;
using EduPlatform.Application.Common.Interfaces;
using MediatR;

namespace EduPlatform.Application.Common.Behaviors;

/// <summary>
/// Cache-aside for queries marked [Cached] and key removal for commands marked [InvalidatesCache]
/// (Ch.08, extended in Ch.21 for per-user keys).
/// </summary>
public class CachingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ICacheService _cache;
    private readonly ICurrentUserService _currentUser;

    public CachingBehavior(ICacheService cache, ICurrentUserService currentUser)
    {
        _cache = cache;
        _currentUser = currentUser;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        var requestType = typeof(TRequest);

        // Invalidation path (commands)
        var invalidates = requestType.GetCustomAttributes<InvalidatesCacheAttribute>().ToList();
        if (invalidates.Count > 0)
        {
            var response = await next();
            foreach (var attr in invalidates)
            {
                if (TryBuildKey(attr.Key, request, out var key))
                    await _cache.RemoveAsync(key, ct);
            }
            return response;
        }

        // Cache read path (queries)
        var cached = requestType.GetCustomAttribute<CachedAttribute>();
        if (cached is null) return await next();

        string cacheKey;
        if (cached.Key is not null)
        {
            // Per-user templates with no signed-in user: don't cache at all.
            if (!TryBuildKey(cached.Key, request, out cacheKey)) return await next();
        }
        else
        {
            var props = requestType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            var keyParts = string.Join("_", props.Select(p => $"{p.Name}={p.GetValue(request)}"));
            cacheKey = $"{requestType.FullName}:{keyParts}";
        }

        var hit = await _cache.GetAsync<TResponse>(cacheKey, ct);
        if (hit is not null) return hit;

        var result = await next();

        // Never cache failures (NotFound, Unauthorized, errors) — they'd stick for the whole TTL.
        if (result is IResult r && r.Status != ResultStatus.Ok) return result;

        await _cache.SetAsync(cacheKey, result, TimeSpan.FromSeconds(cached.TtlSeconds), ct);
        return result;
    }

    /// <summary>Fills {Property} from the request and {UserId} from the current user.</summary>
    private bool TryBuildKey(string template, TRequest request, out string key)
    {
        key = template;
        if (key.Contains("{UserId}"))
        {
            if (_currentUser.UserId is not { } userId) return false;
            key = key.Replace("{UserId}", userId.ToString());
        }

        foreach (var p in request.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            key = key.Replace($"{{{p.Name}}}", p.GetValue(request)?.ToString() ?? string.Empty);

        return true;
    }
}
