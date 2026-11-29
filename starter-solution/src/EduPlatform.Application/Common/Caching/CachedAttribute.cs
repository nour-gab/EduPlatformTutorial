namespace EduPlatform.Application.Common.Caching;

/// <summary>
/// Put on a query (request) type to cache its successful result via CachingBehavior.
/// <para>
/// <see cref="Key"/> is an optional template. <c>{PropertyName}</c> is replaced from the request and
/// <c>{UserId}</c> from the current user — use it for per-user data (e.g. <c>"UserCard:{UserId}"</c>),
/// and use the same template in <see cref="InvalidatesCacheAttribute"/> on the commands that change it.
/// Without a Key, the key is the request type + its property values (shared by all users).
/// </para>
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public sealed class CachedAttribute : Attribute
{
    public CachedAttribute(int ttlSeconds = 60) => TtlSeconds = ttlSeconds;
    public int TtlSeconds { get; }
    public string? Key { get; init; }
}
