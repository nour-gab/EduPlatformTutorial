using Ardalis.Specification;
using EduPlatform.Domain.Courses;

namespace EduPlatform.Application.Courses.Specifications;

/// <summary>
/// Loads a course aggregate (tracked) together with its Lessons.
/// Commands that check lesson invariants (publish, lesson sync) need the collection loaded:
/// a bare GetByIdAsync would see zero lessons.
/// </summary>
public sealed class CourseWithLessonsByIdSpec : Specification<Course>
{
    public CourseWithLessonsByIdSpec(Guid courseId)
    {
        Query.Where(c => c.Id == courseId).Include(c => c.Lessons);
    }
}
