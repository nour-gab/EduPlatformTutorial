using Ardalis.Specification;
using EduPlatform.Domain.Courses;

namespace EduPlatform.Application.Courses.Specifications;

/// <summary>
/// Checks whether a course with the given slug already exists (any status).
/// Used in CreateCourseCommandHandler for application-level slug uniqueness validation
/// (defense-in-depth: DB unique index is the second layer).
/// </summary>
public sealed class CourseBySlugSpec : Specification<Course>
{
    public CourseBySlugSpec(string slug)
    {
        // Compare the value object itself: EF translates it through the Slug value converter.
        // (c.Slug.Value would not translate to SQL.) Malformed slugs match nothing.
        if (!CourseSlug.TryCreate(slug, out var target))
        {
            Query.Where(c => false);
            return;
        }
        Query.Where(c => c.Slug == target);
    }
}
