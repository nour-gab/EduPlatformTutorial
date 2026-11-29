using Ardalis.Result;
using EduPlatform.Application.Common.Interfaces;
using EduPlatform.Application.Courses.Specifications;
using EduPlatform.Domain.Common;
using EduPlatform.Domain.Courses;
using MediatR;

namespace EduPlatform.Application.Admin.Commands;

/// <summary>Admin approves a course pending review → Published (Ch.20 §20.2). Audited.</summary>
public record ApproveCourseCommand(Guid CourseId) : IRequest<Result>, IAdminCommand
{
    public Guid? EntityId => CourseId;
}

public class ApproveCourseCommandHandler : IRequestHandler<ApproveCourseCommand, Result>
{
    private readonly IRepository<Course> _courses;
    public ApproveCourseCommandHandler(IRepository<Course> courses) => _courses = courses;

    public async Task<Result> Handle(ApproveCourseCommand req, CancellationToken ct)
    {
        // Lessons must be loaded: Approve() → Publish() checks "at least one lesson".
        var course = await _courses.FirstOrDefaultAsync(new CourseWithLessonsByIdSpec(req.CourseId), ct);
        if (course is null) return Result.NotFound("Course not found.");

        try { course.Approve(); }
        catch (DomainException ex) { return Result.Error(new ErrorList(new[] { ex.Message }, null)); }

        return Result.Success(); // TransactionBehavior saves
    }
}
