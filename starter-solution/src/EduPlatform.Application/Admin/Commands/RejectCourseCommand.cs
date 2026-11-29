using Ardalis.Result;
using EduPlatform.Application.Common.Interfaces;
using EduPlatform.Domain.Common;
using EduPlatform.Domain.Courses;
using MediatR;

namespace EduPlatform.Application.Admin.Commands;

/// <summary>Admin sends a submitted course back to Draft. Audited (reason is kept in the log's Details).</summary>
public record RejectCourseCommand(Guid CourseId, string? Reason) : IRequest<Result>, IAdminCommand
{
    public Guid? EntityId => CourseId;
}

public class RejectCourseCommandHandler : IRequestHandler<RejectCourseCommand, Result>
{
    private readonly IRepository<Course> _courses;
    public RejectCourseCommandHandler(IRepository<Course> courses) => _courses = courses;

    public async Task<Result> Handle(RejectCourseCommand req, CancellationToken ct)
    {
        var course = await _courses.GetByIdAsync(req.CourseId, ct);
        if (course is null) return Result.NotFound("Course not found.");

        try { course.Reject(); }
        catch (DomainException ex) { return Result.Error(new ErrorList(new[] { ex.Message }, null)); }

        return Result.Success();
    }
}
