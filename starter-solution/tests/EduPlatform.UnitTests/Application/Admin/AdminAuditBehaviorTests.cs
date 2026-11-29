using Ardalis.Result;
using EduPlatform.Application.Admin.Behaviors;
using EduPlatform.Application.Admin.Commands;
using EduPlatform.Application.Common.Interfaces;
using EduPlatform.Domain.Admin;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace EduPlatform.UnitTests.Application.Admin;

/// <summary>AdminAuditBehavior writes one AdminActionLog per admin command (Ch.20 §20.6).</summary>
public class AdminAuditBehaviorTests
{
    private readonly IRepository<AdminActionLog> _logs = Substitute.For<IRepository<AdminActionLog>>();
    private readonly ICurrentUserService _user = Substitute.For<ICurrentUserService>();

    [Fact]
    public async Task Logs_Action_Entity_And_Admin_After_Running_Command()
    {
        var adminId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        _user.UserId.Returns(adminId);
        AdminActionLog? saved = null;
        await _logs.AddAsync(Arg.Do<AdminActionLog>(l => saved = l), Arg.Any<CancellationToken>());

        var ran = false;
        var sut = new AdminAuditBehavior<ApproveCourseCommand, Result>(_logs, _user);
        var result = await sut.Handle(new ApproveCourseCommand(courseId),
            () => { ran = true; return Task.FromResult(Result.Success()); }, default);

        ran.Should().BeTrue();
        result.IsSuccess.Should().BeTrue();
        saved.Should().NotBeNull();
        saved!.Action.Should().Be("ApproveCourseCommand");
        saved.EntityType.Should().Be("ApproveCourse");
        saved.EntityId.Should().Be(courseId);
        saved.AdminId.Should().Be(adminId);
        saved.Details.Should().Contain(courseId.ToString()).And.Contain("Ok");
    }

    [Fact]
    public async Task Does_Not_Log_When_No_User()
    {
        _user.UserId.Returns((Guid?)null);
        var sut = new AdminAuditBehavior<ApproveCourseCommand, Result>(_logs, _user);

        await sut.Handle(new ApproveCourseCommand(Guid.NewGuid()), () => Task.FromResult(Result.Success()), default);

        await _logs.DidNotReceive().AddAsync(Arg.Any<AdminActionLog>(), Arg.Any<CancellationToken>());
    }
}
