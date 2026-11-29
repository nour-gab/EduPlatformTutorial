using EduPlatform.Domain.Common;
using EduPlatform.Domain.Enrollment;
using FluentAssertions;
using Xunit;

namespace EduPlatform.UnitTests.Domain;

public class EnrollmentTests
{
    [Fact]
    public void Enroll_ShouldStartInEnrolledState()
    {
        var enrollment = CreateEnrollment();

        enrollment.Status.Should().Be(EnrollmentStatus.Enrolled);
        enrollment.EnrolledAtUtc.Should().NotBeNull();
    }

    [Fact]
    public void Enrollment_ShouldMoveForwardThroughCompletion()
    {
        var enrollment = CreateEnrollment();

        enrollment.MarkInProgress();
        enrollment.MarkCompleted();

        enrollment.Status.Should().Be(EnrollmentStatus.Completed);
        enrollment.CompletedAtUtc.Should().NotBeNull();
    }

    [Fact]
    public void MarkCompleted_ShouldRejectEnrolledState()
    {
        var enrollment = CreateEnrollment();

        var act = () => enrollment.MarkCompleted();

        act.Should().Throw<DomainException>()
            .WithMessage("Only an in-progress enrollment can complete.");
    }

    [Fact]
    public void Cancel_ShouldRejectCompletedEnrollment()
    {
        var enrollment = CreateEnrollment();
        enrollment.MarkInProgress();
        enrollment.MarkCompleted();

        var act = () => enrollment.Cancel();

        act.Should().Throw<DomainException>()
            .WithMessage("Cannot cancel a completed enrollment.");
    }

    [Fact]
    public void RecordLessonProgress_ShouldAccumulateMinutes()
    {
        var enrollment = CreateEnrollment();
        var lessonId = Guid.NewGuid();

        enrollment.RecordLessonProgress(lessonId, 10);
        enrollment.RecordLessonProgress(lessonId, 15);

        enrollment.Progress.Should().ContainSingle()
            .Which.MinutesWatched.Should().Be(25);
    }

    [Fact]
    public void CompleteLesson_CreditsOnce_AndCompletesEnrollmentWhenAllLessonsDone()
    {
        var enrollment = CreateEnrollment();
        var l1 = Guid.NewGuid();
        var l2 = Guid.NewGuid();
        var lessons = new[] { l1, l2 };

        enrollment.CompleteLesson(l1, lessons, 10).Should().BeTrue();
        enrollment.Status.Should().Be(EnrollmentStatus.InProgress);
        enrollment.CompleteLesson(l1, lessons, 10).Should().BeFalse(); // already completed

        enrollment.CompleteLesson(l2, lessons, 5).Should().BeTrue();
        enrollment.Status.Should().Be(EnrollmentStatus.Completed);
        enrollment.Progress.Sum(p => p.MinutesWatched).Should().Be(15);
    }

    [Fact]
    public void CompleteLesson_RejectsLessonFromAnotherCourse()
    {
        var enrollment = CreateEnrollment();

        var act = () => enrollment.CompleteLesson(Guid.NewGuid(), new[] { Guid.NewGuid() }, 10);

        act.Should().Throw<DomainException>();
    }

    private static Enrollment CreateEnrollment() => Enrollment.Enroll(
        Guid.NewGuid(),
        Guid.NewGuid());
}
