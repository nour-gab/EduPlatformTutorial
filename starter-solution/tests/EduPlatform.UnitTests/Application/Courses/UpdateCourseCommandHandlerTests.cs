using Ardalis.Result;
using Ardalis.Specification;
using EduPlatform.Application.Common.Interfaces;
using EduPlatform.Application.Courses.Commands.CreateCourse;
using EduPlatform.Application.Courses.Commands.UpdateCourse;
using EduPlatform.Domain.Courses;
using EduPlatform.UnitTests.Helpers;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace EduPlatform.UnitTests.Application.Courses;

/// <summary>UpdateCourseCommandHandler: ownership, optimistic concurrency and lesson sync (Ch.19 §19.3).</summary>
public class UpdateCourseCommandHandlerTests
{
    private readonly Guid _instructorId = Guid.NewGuid();
    private readonly IRepository<Course> _repo = Substitute.For<IRepository<Course>>();
    private readonly ICurrentUserService _user = Substitute.For<ICurrentUserService>();

    public UpdateCourseCommandHandlerTests()
    {
        _user.IsAuthenticated.Returns(true);
        _user.UserId.Returns(_instructorId);
    }

    private Course Arrange(byte[] rowVersion)
    {
        var course = TestCourseFactory.Create(instructorId: _instructorId, status: CourseStatus.Draft);
        typeof(EduPlatform.Domain.Common.BaseEntity)
            .GetField("<RowVersion>k__BackingField", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .SetValue(course, rowVersion);
        _repo.FirstOrDefaultAsync(Arg.Any<ISpecification<Course>>(), Arg.Any<CancellationToken>()).Returns(course);
        return course;
    }

    private static UpdateCourseCommand Command(Course c, byte[] rowVersion, IReadOnlyList<LessonInput>? lessons = null) =>
        new(c.Id, rowVersion, c.Slug.Value, "New title", "New description", 10m, "USD", c.CategoryId, lessons);

    [Fact]
    public async Task Returns_Conflict_When_RowVersion_Is_Stale()
    {
        var course = Arrange(new byte[] { 0, 0, 0, 2 });
        var sut = new UpdateCourseCommandHandler(_repo, _user);

        var result = await sut.Handle(Command(course, new byte[] { 0, 0, 0, 1 }), default);

        result.Status.Should().Be(ResultStatus.Conflict);
        course.Title.Should().NotBe("New title");
        await _repo.DidNotReceive().UpdateAsync(Arg.Any<Course>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Returns_Forbidden_When_User_Does_Not_Own_Course()
    {
        var rv = new byte[] { 1 };
        var course = Arrange(rv);
        _user.UserId.Returns(Guid.NewGuid());
        var sut = new UpdateCourseCommandHandler(_repo, _user);

        var result = await sut.Handle(Command(course, rv), default);

        result.Status.Should().Be(ResultStatus.Forbidden);
    }

    [Fact]
    public async Task Syncs_Lessons_Edit_Remove_And_Add()
    {
        var rv = new byte[] { 1 };
        var course = Arrange(rv);
        var keep = course.AddLesson("Keep me", 0, "a");
        course.AddLesson("Remove me", 1, "b");
        var sut = new UpdateCourseCommandHandler(_repo, _user);

        var result = await sut.Handle(Command(course, rv, new[]
        {
            new LessonInput(keep.Id, "Kept and renamed", "a2", true),
            new LessonInput(null, "Brand new", "c", false),
        }), default);

        result.IsSuccess.Should().BeTrue();
        course.Lessons.OrderBy(l => l.Order).Select(l => l.Title)
            .Should().Equal("Kept and renamed", "Brand new");
        keep.IsPreview.Should().BeTrue();
    }
}
