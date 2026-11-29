namespace EduPlatform.Domain.Courses;

/// <summary>
/// Stored as int. New members must be APPENDED: existing rows and the filtered index
/// IX_Courses_Popular ([Status] = 1) depend on the numeric values.
/// </summary>
public enum CourseStatus
{
    Draft = 0,
    Published = 1,
    Archived = 2,
    PendingReview = 3, // Ch.20: instructor submitted, waiting for admin approval
}
