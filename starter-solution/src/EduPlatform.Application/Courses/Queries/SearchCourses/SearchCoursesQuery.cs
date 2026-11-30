using Ardalis.Result;
using Ardalis.Specification;
using EduPlatform.Application.Common.Interfaces;
using EduPlatform.Application.Courses.Queries.GetPopularCourses;
using EduPlatform.Domain.Courses;
using MediatR;

namespace EduPlatform.Application.Courses.Queries.SearchCourses;

/// <summary>
/// UI-1: the top-bar search pill. Published courses whose title or description contains the text
/// (SQL LIKE, so it is case-insensitive with the default collation), most popular first.
/// </summary>
public record SearchCoursesQuery(string Text, string? CategorySlug = null) : IRequest<Result<IReadOnlyList<CourseCardDto>>>
{
    public const int MaxLength = 100;
    public const int MaxResults = 24;
}

public class SearchCoursesQueryHandler : IRequestHandler<SearchCoursesQuery, Result<IReadOnlyList<CourseCardDto>>>
{
    private readonly IReadRepository<Course> _courses;

    public SearchCoursesQueryHandler(IReadRepository<Course> courses) => _courses = courses;

    public async Task<Result<IReadOnlyList<CourseCardDto>>> Handle(SearchCoursesQuery request, CancellationToken ct)
    {
        var text = (request.Text ?? string.Empty).Trim();
        if (text.Length == 0) return Result.Success<IReadOnlyList<CourseCardDto>>(Array.Empty<CourseCardDto>());
        if (text.Length > SearchCoursesQuery.MaxLength) text = text[..SearchCoursesQuery.MaxLength];

        var results = await _courses.ListAsync(new SearchCourseCardsSpec(text, request.CategorySlug), ct);
        return Result.Success<IReadOnlyList<CourseCardDto>>(results);
    }
}

public sealed class SearchCourseCardsSpec : Specification<Course, CourseCardDto>
{
    public SearchCourseCardsSpec(string text, string? categorySlug)
    {
        Query.Where(c => c.Status == CourseStatus.Published
                      && (c.Title.Contains(text) || c.Description.Contains(text)));
        if (!string.IsNullOrWhiteSpace(categorySlug))
            Query.Where(c => c.Category.Slug == categorySlug);
        Query.OrderByDescending(c => c.EnrollmentCount);
        Query.Take(SearchCoursesQuery.MaxResults);
        Query.Select(c => new CourseCardDto(
            c.Id, c.Slug.Value, c.Title, c.AverageRating.Value, c.EnrollmentCount,
            c.Category.ColorHex, c.Price.Amount, c.Price.Currency, c.Category.Name));
        Query.AsNoTracking();
    }
}
