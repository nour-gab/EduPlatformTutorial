using Ardalis.Result;
using EduPlatform.Application.Common.Caching;
using MediatR;

namespace EduPlatform.Application.Enrollment.Commands.EnrollCourse;

// Ch.21: the sidebar "My courses" card is cached per user — refresh it.
[InvalidatesCache("MyCoursesSummary:{UserId}")]
public record EnrollCourseCommand(string CourseSlug) : IRequest<Result<Guid>>;
