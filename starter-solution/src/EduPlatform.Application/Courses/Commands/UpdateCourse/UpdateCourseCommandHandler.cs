using Ardalis.Result;
using EduPlatform.Application.Common.Interfaces;
using EduPlatform.Application.Courses.Commands.CreateCourse;
using EduPlatform.Application.Courses.Specifications;
using EduPlatform.Domain.Common;
using EduPlatform.Domain.Courses;
using MediatR;

namespace EduPlatform.Application.Courses.Commands.UpdateCourse;

/// <summary>
/// Updates an existing course. Checks optimistic concurrency via RowVersion.
/// As described in Ch.19 §19.3.
/// </summary>
public class UpdateCourseCommandHandler : IRequestHandler<UpdateCourseCommand, Result>
{
    private readonly IRepository<Course> _courseRepo;
    private readonly ICurrentUserService _currentUser;

    public UpdateCourseCommandHandler(
        IRepository<Course>  courseRepo,
        ICurrentUserService  currentUser)
    {
        _courseRepo  = courseRepo;
        _currentUser = currentUser;
    }

    public async Task<Result> Handle(UpdateCourseCommand req, CancellationToken ct)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
            return Result.Unauthorized();

        var course = await _courseRepo.FirstOrDefaultAsync(new CourseWithLessonsByIdSpec(req.Id), ct);
        if (course is null) return Result.NotFound("Course not found.");

        // Resource-based authorization: only the course owner may update
        if (course.InstructorId != _currentUser.UserId.Value && !_currentUser.IsInRole("Admin"))
            return Result.Forbidden();

        // Optimistic concurrency check (row-version comparison done in Application)
        if (req.RowVersion is { Length: > 0 } && !req.RowVersion.SequenceEqual(course.RowVersion))
            return Result.Conflict();

        try
        {
            course.Update(req.Title, req.Description,
                          new CourseSlug(req.Slug),
                          new Money(req.PriceAmount, req.PriceCurrency),
                          req.CategoryId);
            if (req.Lessons is not null) SyncLessons(course, req.Lessons);
            await _courseRepo.UpdateAsync(course, ct);
        }
        catch (Exception ex) when (ex is DomainException or ArgumentException)
        {
            return Result.Invalid(new ValidationError(
                "course.update", ex.Message, "COURSE_UPDATE_INVALID", ValidationSeverity.Error));
        }

        return Result.Success();
    }

    /// <summary>
    /// Brings the aggregate's lessons in line with the wizard rows (Ch.19 §19.5):
    /// edit rows that still exist, remove rows that were deleted, append new rows.
    /// Existing lessons keep their relative order; new lessons go to the end.
    /// </summary>
    private static void SyncLessons(Course course, IReadOnlyList<LessonInput> inputs)
    {
        var existingIds = course.Lessons.Select(l => l.Id).ToHashSet();
        var keptIds = inputs.Where(i => i.Id is { } id && existingIds.Contains(id))
                            .Select(i => i.Id!.Value)
                            .ToHashSet();

        foreach (var removedId in existingIds.Where(id => !keptIds.Contains(id)).ToList())
            course.RemoveLesson(removedId);

        foreach (var input in inputs)
        {
            if (input.Id is { } id && keptIds.Contains(id))
            {
                course.UpdateLesson(id, input.Title, input.ContentMarkdown ?? string.Empty, input.IsPreview);
            }
            else
            {
                var lesson = course.AddLesson(input.Title, course.Lessons.Count, input.ContentMarkdown ?? string.Empty);
                if (input.IsPreview) lesson.MarkAsPreview();
            }
        }
    }
}
