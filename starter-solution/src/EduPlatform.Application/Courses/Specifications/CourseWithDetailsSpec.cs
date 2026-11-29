using Ardalis.Specification;
using EduPlatform.Domain.Courses;

namespace EduPlatform.Application.Courses.Specifications;

/// <summary>
/// Loads a published course by slug with its Lessons and Category eager-loaded.
/// Uses AsSplitQuery to avoid cartesian explosion with multiple collections.
/// Reviews are NOT included here — the handler fetches them via a separate RecentReviewsSpec.
/// </summary>
public sealed class CourseWithDetailsSpec : Specification<Course>
{
    public CourseWithDetailsSpec(string slug)
    {
        // Compare the value object itself: EF translates it through the Slug value converter.
        // (c.Slug.Value would not translate to SQL.) Malformed slugs match nothing.
        if (!CourseSlug.TryCreate(slug, out var target))
        {
            Query.Where(c => false);
            return;
        }
        Query.Where(c => c.Slug == target && c.Status == CourseStatus.Published);
        Query.Include(c => c.Lessons);
        Query.Include(c => c.Category);
        Query.AsSplitQuery();
        Query.AsNoTracking();
    }
}
