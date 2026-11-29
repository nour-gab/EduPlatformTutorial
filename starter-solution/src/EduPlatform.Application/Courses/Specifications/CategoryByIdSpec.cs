using Ardalis.Specification;
using EduPlatform.Domain.Courses;

namespace EduPlatform.Application.Courses.Specifications;

/// <summary>Loads a category by Id — used to validate the category chosen in the wizard (Ch.19 §19.6).</summary>
public sealed class CategoryByIdSpec : Specification<Category>
{
    public CategoryByIdSpec(Guid categoryId)
    {
        Query.Where(c => c.Id == categoryId).AsNoTracking();
    }
}
