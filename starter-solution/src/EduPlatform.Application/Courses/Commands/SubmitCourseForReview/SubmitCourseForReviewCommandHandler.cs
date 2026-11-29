using Ardalis.Result;
using EduPlatform.Application.Common.Interfaces;
using EduPlatform.Application.Courses.Specifications;
using EduPlatform.Domain.Common;
using EduPlatform.Domain.Courses;
using MediatR;

namespace EduPlatform.Application.Courses.Commands.SubmitCourseForReview;

/// <summary>
/// Submits a draft course for admin review (Draft → PendingReview). Only the owner (or an Admin) may submit.
/// Domain rule violations (e.g. zero lessons) come back as errors for TempData (Ch.19 §19.2).
/// </summary>
public class SubmitCourseForReviewCommandHandler : IRequestHandler<SubmitCourseForReviewCommand, Result>
{
    private readonly IRepository<Course> _courseRepo;
    private readonly ICurrentUserService _currentUser;

    public SubmitCourseForReviewCommandHandler(IRepository<Course> courseRepo, ICurrentUserService currentUser)
    {
        _courseRepo  = courseRepo;
        _currentUser = currentUser;
    }

    public async Task<Result> Handle(SubmitCourseForReviewCommand request, CancellationToken ct)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
            return Result.Unauthorized();

        // Lessons must be loaded: SubmitForReview() enforces "at least one lesson".
        var course = await _courseRepo.FirstOrDefaultAsync(new CourseWithLessonsByIdSpec(request.CourseId), ct);
        if (course is null) return Result.NotFound("Course not found.");

        if (course.InstructorId != _currentUser.UserId.Value && !_currentUser.IsInRole("Admin"))
            return Result.Forbidden();

        try
        {
            course.SubmitForReview();
        }
        catch (DomainException ex)
        {
            return Result.Error(new ErrorList(new[] { ex.Message }, null));
        }

        // TransactionBehavior saves and commits.
        return Result.Success();
    }
}
