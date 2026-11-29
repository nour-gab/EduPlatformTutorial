using Ardalis.Result;
using EduPlatform.Application.Courses.Commands.CreateCourse;
using MediatR;

namespace EduPlatform.Application.Courses.Commands.UpdateCourse;

/// <summary>
/// Updates a course. <see cref="Lessons"/> null = leave lessons untouched;
/// otherwise the list is the desired final set (rows without an Id are new).
/// </summary>
public record UpdateCourseCommand(
    Guid   Id,
    byte[] RowVersion,
    string Slug,
    string Title,
    string Description,
    decimal PriceAmount,
    string PriceCurrency,
    Guid CategoryId,
    IReadOnlyList<LessonInput>? Lessons = null) : IRequest<Result>;
