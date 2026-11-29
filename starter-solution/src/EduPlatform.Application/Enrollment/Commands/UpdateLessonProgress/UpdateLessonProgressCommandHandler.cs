using Ardalis.Result;
using EduPlatform.Application.Common.Interfaces;
using EduPlatform.Application.Courses.Specifications;
using EduPlatform.Application.Enrollment.Specifications;
using EduPlatform.Domain.Courses;
using MediatR;
using EnrollmentAggregate = EduPlatform.Domain.Enrollment.Enrollment;
using EduPlatform.Domain.Enrollment;

namespace EduPlatform.Application.Enrollment.Commands.UpdateLessonProgress;

/// <summary>
/// Records lesson watch-time for the authenticated student.
/// If enrollment is Enrolled (not started), transitions it to InProgress.
/// As described in Ch.18 §18.6.
/// </summary>
public class UpdateLessonProgressCommandHandler : IRequestHandler<UpdateLessonProgressCommand, Result>
{
    /// <summary>A single heartbeat can't credit more than this (guards against tampered requests).</summary>
    private const int MaxMinutesPerHeartbeat = 5;

    private readonly IReadRepository<Course>          _courses;
    private readonly IRepository<EnrollmentAggregate> _enrollWriteRepo;
    private readonly ICurrentUserService              _currentUser;
    private readonly IWeeklyActivityService           _weeklyActivity;

    public UpdateLessonProgressCommandHandler(
        IReadRepository<Course>          courses,
        IRepository<EnrollmentAggregate> enrollWriteRepo,
        ICurrentUserService              currentUser,
        IWeeklyActivityService           weeklyActivity)
    {
        _courses         = courses;
        _enrollWriteRepo = enrollWriteRepo;
        _currentUser     = currentUser;
        _weeklyActivity  = weeklyActivity;
    }

    public async Task<Result> Handle(UpdateLessonProgressCommand req, CancellationToken ct)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
            return Result.Unauthorized();

        var studentId = _currentUser.UserId.Value;
        var minutes   = Math.Clamp(req.Minutes, 0, MaxMinutesPerHeartbeat);

        var course = await _courses.FirstOrDefaultAsync(new CourseWithDetailsSpec(req.CourseSlug), ct);
        if (course is null || course.Lessons.All(l => l.Id != req.LessonId))
            return Result.NotFound("Lesson not found.");

        var enrollment = await _enrollWriteRepo.FirstOrDefaultAsync(
            new EnrollmentByStudentAndCourseSlugSpec(studentId, course.Id), ct);
        if (enrollment is null) return Result.NotFound("Not enrolled.");

        enrollment.RecordLessonProgress(req.LessonId, minutes);

        if (enrollment.Status == EnrollmentStatus.Enrolled)
            enrollment.MarkInProgress();

        await _enrollWriteRepo.UpdateAsync(enrollment, ct);

        // Update the rollup table (Infrastructure concern via service boundary)
        await _weeklyActivity.AddMinutesAsync(studentId, minutes, ct);

        return Result.Success();
    }
}
