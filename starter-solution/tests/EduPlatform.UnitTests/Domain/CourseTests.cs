using EduPlatform.Domain.Common;
using EduPlatform.Domain.Courses;
using EduPlatform.Domain.Courses.Events;
using FluentAssertions;
using Xunit;

namespace EduPlatform.UnitTests.Domain;

public class CourseTests
{
    [Fact]
    public void Publish_ShouldRejectCourseWithoutLessons()
    {
        var course = CreateCourse();

        var act = () => course.Publish();

        act.Should().Throw<DomainException>()
            .WithMessage("Cannot publish a course with zero lessons.");
    }

    [Fact]
    public void Publish_ShouldSetPublishedStatusAfterAddingLesson()
    {
        var course = CreateCourse();
        var lesson = course.AddLesson("Introduction", 0, "# Welcome");

        course.Publish();

        course.Status.Should().Be(CourseStatus.Published);
        course.Lessons.Should().ContainSingle().Which.Should().Be(lesson);
        course.DomainEvents.Should().ContainSingle(e => e is CoursePublishedEvent);
    }

    [Fact]
    public void AddLesson_ShouldRejectDuplicateOrder()
    {
        var course = CreateCourse();
        course.AddLesson("First", 0, "content");

        var act = () => course.AddLesson("Duplicate", 0, "content");

        act.Should().Throw<DomainException>()
            .WithMessage("Lesson at order 0 already exists.");
    }

    [Fact]
    public void Lessons_ShouldBeExposedAsReadOnlyCollection()
    {
        var course = CreateCourse();
        course.AddLesson("First", 0, "content");

        course.Lessons.Should().BeAssignableTo<IReadOnlyCollection<Lesson>>();
    }

    [Fact]
    public void AddLesson_ShouldRaiseLessonAddedEvent()
    {
        var course = CreateCourse();

        var lesson = course.AddLesson("Introduction", 0, "# Welcome");

        var domainEvent = course.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<LessonAddedEvent>().Subject;
        domainEvent.CourseId.Should().Be(course.Id);
        domainEvent.LessonId.Should().Be(lesson.Id);
    }

    [Fact]
    public void UpdateLesson_ShouldChangeTitleContentAndPreviewFlag()
    {
        var course = CreateCourse();
        var lesson = course.AddLesson("Draft title", 0, "old");

        course.UpdateLesson(lesson.Id, "Final title", "new content", isPreview: true);

        lesson.Title.Should().Be("Final title");
        lesson.ContentMarkdown.Should().Be("new content");
        lesson.IsPreview.Should().BeTrue();
    }

    [Fact]
    public void UpdateLesson_ShouldRejectUnknownLesson()
    {
        var course = CreateCourse();

        var act = () => course.UpdateLesson(Guid.NewGuid(), "Title", "content", false);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void ReviewFlow_SubmitThenApprove_Publishes()
    {
        var course = CreateCourse();
        course.AddLesson("Intro", 0, "x");

        course.SubmitForReview();
        course.Status.Should().Be(CourseStatus.PendingReview);

        course.Approve();
        course.Status.Should().Be(CourseStatus.Published);
        course.DomainEvents.Should().Contain(e => e is CoursePublishedEvent);
    }

    [Fact]
    public void Reject_ReturnsCourseToDraft()
    {
        var course = CreateCourse();
        course.AddLesson("Intro", 0, "x");
        course.SubmitForReview();

        course.Reject();

        course.Status.Should().Be(CourseStatus.Draft);
    }

    [Fact]
    public void SubmitForReview_RejectsCourseWithoutLessons()
    {
        var course = CreateCourse();

        var act = () => course.SubmitForReview();

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Approve_RequiresPendingReview()
    {
        var course = CreateCourse();
        course.AddLesson("Intro", 0, "x");

        var act = () => course.Approve();

        act.Should().Throw<DomainException>();
    }

    private static Course CreateCourse() => Course.Create(
        new CourseSlug("clean-architecture"),
        "Clean Architecture",
        "Learn architecture fundamentals.",
        new Money(25m, "USD"),
        Guid.NewGuid(),
        Guid.NewGuid());
}
