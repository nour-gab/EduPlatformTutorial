using Ardalis.Result;
using EduPlatform.Application.Common.Interfaces;
using EduPlatform.Application.Courses.Specifications;
using EduPlatform.Application.Enrollment.Specifications;
using EduPlatform.Domain.Common;
using EduPlatform.Domain.Courses;
using MediatR;
using EnrollmentAggregate = EduPlatform.Domain.Enrollment.Enrollment;

namespace EduPlatform.Application.Enrollment.Commands.CompleteLesson;

public class CompleteLessonCommandHandler : IRequestHandler<CompleteLessonCommand, Result>
{
    /// <summary>Study time credited when a lesson has no EstimatedMinutes.</summary>
    private const int DefaultLessonMinutes = 10;

    private readonly IReadRepository<Course> _courses;
    private readonly IRepository<EnrollmentAggregate> _enrollments;
    private readonly ICurrentUserService _currentUser;
    private readonly IWeeklyActivityService _weeklyActivity;

    public CompleteLessonCommandHandler(
        IReadRepository<Course> courses,
        IRepository<EnrollmentAggregate> enrollments,
        ICurrentUserService currentUser,
        IWeeklyActivityService weeklyActivity)
    {
        _courses = courses;
        _enrollments = enrollments;
        _currentUser = currentUser;
        _weeklyActivity = weeklyActivity;
    }

    public async Task<Result> Handle(CompleteLessonCommand req, CancellationToken ct)
    {
        if (_currentUser.UserId is not { } studentId) return Result.Unauthorized();

        var course = await _courses.FirstOrDefaultAsync(new CourseWithDetailsSpec(req.CourseSlug), ct);
        if (course is null) return Result.NotFound("Course not found.");

        var lesson = course.Lessons.FirstOrDefault(l => l.Order == req.LessonOrder);
        if (lesson is null) return Result.NotFound("Lesson not found.");

        var enrollment = await _enrollments.FirstOrDefaultAsync(new ActiveEnrollmentSpec(course.Id, studentId), ct);
        if (enrollment is null) return Result.Forbidden();

        var minutes = lesson.EstimatedMinutes > 0 ? lesson.EstimatedMinutes : DefaultLessonMinutes;
        try
        {
            var credited = enrollment.CompleteLesson(lesson.Id, course.Lessons.Select(l => l.Id).ToList(), minutes);
            if (credited) await _weeklyActivity.AddMinutesAsync(studentId, minutes, ct);
        }
        catch (DomainException ex)
        {
            return Result.Error(new ErrorList(new[] { ex.Message }, null));
        }

        return Result.Success(); // TransactionBehavior saves
    }
}
