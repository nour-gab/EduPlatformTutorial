using Ardalis.Result;
using MediatR;

namespace EduPlatform.Application.Courses.Commands.SubmitCourseForReview;

/// <summary>Instructor asks an admin to publish a draft course (Ch.20 review step).</summary>
public record SubmitCourseForReviewCommand(Guid CourseId) : IRequest<Result>;
