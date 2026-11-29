using EduPlatform.Application.Courses.Queries.GetCourseForEdit;
using EduPlatform.Domain.Courses;
using Microsoft.AspNetCore.Authorization;

namespace EduPlatform.Application.Authorization;

/// <summary>
/// Succeeds when the current user owns the course resource (InstructorId == userId)
/// or when the user is in the Admin role (Ch.10, used by Ch.19 §19.2).
/// The resource may be the <see cref="Course"/> aggregate or the
/// <see cref="CourseForEditDto"/> the instructor wizard loads.
/// </summary>
public class CourseOwnerAuthorizationHandler : AuthorizationHandler<CourseOwnerRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        CourseOwnerRequirement requirement)
    {
        Guid? instructorId = context.Resource switch
        {
            Course course         => course.InstructorId,
            CourseForEditDto dto  => dto.InstructorId,
            _                     => null,
        };
        if (instructorId is null) return Task.CompletedTask;

        if (context.User.IsInRole("Admin"))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        var userId = context.User.FindFirst("sub")?.Value;
        if (Guid.TryParse(userId, out var id) && id == instructorId)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
