using Ardalis.Result;
using MediatR;

namespace EduPlatform.Application.Courses.Commands.CreateCourse;

public record CreateCourseCommand(
    string Slug,
    string Title,
    string Description,
    decimal PriceAmount,
    string PriceCurrency,
    Guid CategoryId,
    IReadOnlyList<LessonInput>? Lessons = null) : IRequest<Result<Guid>>;

/// <summary>
/// One lesson row from the wizard (Ch.19 §19.5). Order is the row position in the list.
/// <see cref="Id"/> is null for a lesson that does not exist yet.
/// </summary>
public record LessonInput(Guid? Id, string Title, string ContentMarkdown, bool IsPreview);
