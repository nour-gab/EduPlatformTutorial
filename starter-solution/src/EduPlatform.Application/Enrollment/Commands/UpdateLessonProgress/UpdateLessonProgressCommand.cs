using Ardalis.Result;
using EduPlatform.Application.Common.Caching;
using MediatR;

namespace EduPlatform.Application.Enrollment.Commands.UpdateLessonProgress;

/// <summary>
/// Heartbeat from the lesson player: the student spent <paramref name="Minutes"/> on a lesson (Ch.18 §18.6).
/// </summary>
[InvalidatesCache("WeeklyActivity:{UserId}")]
public record UpdateLessonProgressCommand(
    string CourseSlug,
    Guid   LessonId,
    int    Minutes) : IRequest<Result>;
