using EduPlatform.Application.Common.Interfaces;
using EduPlatform.Application.Enrollment.Specifications;
using EduPlatform.Domain.Play;
using EnrollmentAggregate = EduPlatform.Domain.Enrollment.Enrollment;

namespace EduPlatform.Application.Play;

/// <summary>Who may answer a puzzle: published, and either global or in a course the student is enrolled in.</summary>
public static class PlayAccess
{
    public static async Task<bool> CanPlayAsync(
        Puzzle puzzle, Guid studentId, IReadRepository<EnrollmentAggregate> enrollments, CancellationToken ct)
    {
        if (puzzle.Status != PuzzleStatus.Published) return false;
        if (puzzle.CourseId is not { } courseId) return true; // global practice pool
        return await enrollments.FirstOrDefaultAsync(new ActiveEnrollmentSpec(courseId, studentId), ct) is not null;
    }
}
