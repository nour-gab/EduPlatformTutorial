using Ardalis.Result;
using EduPlatform.Application.Common.Caching;
using MediatR;

namespace EduPlatform.Application.Enrollment.Commands.CompleteLesson;

/// <summary>
/// "Mark complete" on the lesson player (Ch.18 §18.4, wired up in Ch.21).
/// Invalidates the sidebar's per-user caches so progress shows immediately.
/// </summary>
[InvalidatesCache("MyCoursesSummary:{UserId}")]
[InvalidatesCache("WeeklyActivity:{UserId}")]
public record CompleteLessonCommand(string CourseSlug, int LessonOrder) : IRequest<Result>;
