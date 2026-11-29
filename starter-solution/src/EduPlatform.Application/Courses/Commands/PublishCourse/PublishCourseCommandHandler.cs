using Ardalis.Result;
using EduPlatform.Application.Common.Interfaces;
using EduPlatform.Application.Courses.Specifications;
using EduPlatform.Domain.Common;
using EduPlatform.Domain.Courses;
using MediatR;

namespace EduPlatform.Application.Courses.Commands.PublishCourse;

/// <summary>
/// Publishes a draft course directly, skipping review. Since Ch.20 only Admins may do this;
/// instructors use SubmitCourseForReviewCommand and an admin approves.
/// </summary>
public class PublishCourseCommandHandler : IRequestHandler<PublishCourseCommand, Result>
{
    private readonly IRepository<Course> _courseRepo;
    private readonly ICurrentUserService _currentUser;

    public PublishCourseCommandHandler(IRepository<Course> courseRepo, ICurrentUserService currentUser)
    {
        _courseRepo  = courseRepo;
        _currentUser = currentUser;
    }

    public async Task<Result> Handle(PublishCourseCommand request, CancellationToken ct)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
            return Result.Unauthorized();

        // Lessons must be loaded: Publish() enforces "at least one lesson".
        var course = await _courseRepo.FirstOrDefaultAsync(new CourseWithLessonsByIdSpec(request.CourseId), ct);
        if (course is null) return Result.NotFound("Course not found.");

        if (!_currentUser.IsInRole("Admin"))
            return Result.Forbidden();

        try
        {
            course.Publish();
        }
        catch (DomainException ex)
        {
            return Result.Error(new ErrorList(new[] { ex.Message }, null));
        }

        // TransactionBehavior saves and commits.
        return Result.Success();
    }
}
