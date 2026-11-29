using Ardalis.Result;
using EduPlatform.Application.Common.Behaviors;
using EduPlatform.Application.Common.Caching;
using EduPlatform.Application.Common.Interfaces;
using FluentAssertions;
using MediatR;
using NSubstitute;
using Xunit;

namespace EduPlatform.UnitTests.Application.Common;

/// <summary>Per-user cache keys and invalidation (Ch.21 §21.1–21.3).</summary>
public class CachingBehaviorTests
{
    [Cached(60, Key = "Card:{UserId}")]
    public record CardQuery : IRequest<Result<string>>;

    [InvalidatesCache("Card:{UserId}")]
    public record RenameCommand(string Name) : IRequest<Result>;

    private sealed class DictCache : ICacheService
    {
        public readonly Dictionary<string, object?> Items = new();
        public Task<T?> GetAsync<T>(string key, CancellationToken ct = default) =>
            Task.FromResult(Items.TryGetValue(key, out var v) ? (T?)v : default);
        public Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken ct = default)
        { Items[key] = value; return Task.CompletedTask; }
        public Task RemoveAsync(string key, CancellationToken ct = default)
        { Items.Remove(key); return Task.CompletedTask; }
    }

    private readonly DictCache _cache = new();

    private CachingBehavior<TReq, TRes> For<TReq, TRes>(Guid? userId) where TReq : notnull
    {
        var user = Substitute.For<ICurrentUserService>();
        user.UserId.Returns(userId);
        return new CachingBehavior<TReq, TRes>(_cache, user);
    }

    [Fact]
    public async Task Different_Users_Get_Different_Entries()
    {
        var alice = Guid.NewGuid();
        var bob = Guid.NewGuid();

        var a = await For<CardQuery, Result<string>>(alice).Handle(new CardQuery(), () => Task.FromResult(Result.Success("Alice")), default);
        var b = await For<CardQuery, Result<string>>(bob).Handle(new CardQuery(), () => Task.FromResult(Result.Success("Bob")), default);

        a.Value.Should().Be("Alice");
        b.Value.Should().Be("Bob");
        _cache.Items.Keys.Should().BeEquivalentTo($"Card:{alice}", $"Card:{bob}");
    }

    [Fact]
    public async Task Second_Call_Is_A_Cache_Hit()
    {
        var user = Guid.NewGuid();
        var calls = 0;
        Task<Result<string>> Handler() { calls++; return Task.FromResult(Result.Success("x")); }

        await For<CardQuery, Result<string>>(user).Handle(new CardQuery(), Handler, default);
        await For<CardQuery, Result<string>>(user).Handle(new CardQuery(), Handler, default);

        calls.Should().Be(1);
    }

    [Fact]
    public async Task Failures_Are_Not_Cached()
    {
        var user = Guid.NewGuid();

        await For<CardQuery, Result<string>>(user).Handle(new CardQuery(), () => Task.FromResult(Result<string>.NotFound()), default);

        _cache.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Anonymous_PerUser_Query_Is_Not_Cached()
    {
        await For<CardQuery, Result<string>>(null).Handle(new CardQuery(), () => Task.FromResult(Result.Success("x")), default);

        _cache.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Command_Invalidates_Only_The_Current_Users_Entry()
    {
        var alice = Guid.NewGuid();
        var bob = Guid.NewGuid();
        _cache.Items[$"Card:{alice}"] = Result.Success("old");
        _cache.Items[$"Card:{bob}"] = Result.Success("bob");

        await For<RenameCommand, Result>(alice).Handle(new RenameCommand("new"), () => Task.FromResult(Result.Success()), default);

        _cache.Items.Keys.Should().BeEquivalentTo($"Card:{bob}");
    }
}
