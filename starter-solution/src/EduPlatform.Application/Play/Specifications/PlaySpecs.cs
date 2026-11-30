using Ardalis.Specification;
using EduPlatform.Domain.Courses;
using EduPlatform.Domain.Enrollment;
using EduPlatform.Domain.Play;
using EnrollmentAggregate = EduPlatform.Domain.Enrollment.Enrollment;

namespace EduPlatform.Application.Play.Specifications;

/// <summary>Published puzzles a student may play: the global pool plus the courses they're enrolled in.</summary>
public sealed class PlayablePuzzlesSpec : Specification<Puzzle>
{
    public PlayablePuzzlesSpec(IReadOnlyCollection<Guid> enrolledCourseIds)
    {
        Query.Where(p => p.Status == PuzzleStatus.Published
                      && (p.CourseId == null || enrolledCourseIds.Contains(p.CourseId.Value)))
             .OrderBy(p => p.Difficulty)
             .ThenBy(p => p.Title);
    }
}

public sealed class PuzzleByIdSpec : Specification<Puzzle>, ISingleResultSpecification<Puzzle>
{
    public PuzzleByIdSpec(Guid id) => Query.Where(p => p.Id == id);
}

/// <summary>Authoring list: an instructor's own puzzles, or every puzzle for an admin (authorId = null).</summary>
public sealed class PuzzlesByAuthorSpec : Specification<Puzzle>
{
    public PuzzlesByAuthorSpec(Guid? authorId)
    {
        if (authorId is { } id) Query.Where(p => p.AuthorId == id);
        Query.OrderByDescending(p => p.CreatedAt);
    }
}

public sealed class AttemptByStudentAndPuzzleSpec : Specification<PuzzleAttempt>, ISingleResultSpecification<PuzzleAttempt>
{
    public AttemptByStudentAndPuzzleSpec(Guid studentId, Guid puzzleId) =>
        Query.Where(a => a.StudentId == studentId && a.PuzzleId == puzzleId);
}

public sealed class AttemptsByStudentSpec : Specification<PuzzleAttempt>
{
    public AttemptsByStudentSpec(Guid studentId) => Query.Where(a => a.StudentId == studentId);
}

public sealed record AttemptScoreRow(int Points, bool IsCorrect, DateTime AnsweredAt);

/// <summary>Just what the top bar needs: points (total = SUM, roadmap §5), correctness, and the day for the streak.</summary>
public sealed class AttemptScoreRowsSpec : Specification<PuzzleAttempt, AttemptScoreRow>
{
    public AttemptScoreRowsSpec(Guid studentId)
    {
        Query.Where(a => a.StudentId == studentId);
        Query.Select(a => new AttemptScoreRow(a.Points, a.IsCorrect, a.AnsweredAt));
    }
}

public sealed record AttemptStat(Guid PuzzleId, bool IsCorrect);

public sealed class AttemptStatsForPuzzlesSpec : Specification<PuzzleAttempt, AttemptStat>
{
    public AttemptStatsForPuzzlesSpec(IReadOnlyCollection<Guid> puzzleIds)
    {
        Query.Where(a => puzzleIds.Contains(a.PuzzleId));
        Query.Select(a => new AttemptStat(a.PuzzleId, a.IsCorrect));
    }
}

/// <summary>Ids of the courses a student is actively enrolled in (not cancelled).</summary>
public sealed class ActiveCourseIdsForStudentSpec : Specification<EnrollmentAggregate, Guid>
{
    public ActiveCourseIdsForStudentSpec(Guid studentId)
    {
        Query.Where(e => e.StudentId == studentId && e.Status != EnrollmentStatus.Cancelled);
        Query.Select(e => e.CourseId);
    }
}

public sealed record CourseRef(Guid Id, string Title, string Slug, Guid InstructorId);

public sealed class CourseRefsSpec : Specification<Course, CourseRef>
{
    /// <param name="ids">Restrict to these ids; null = all courses.</param>
    /// <param name="instructorId">Restrict to one instructor's courses.</param>
    public CourseRefsSpec(IReadOnlyCollection<Guid>? ids = null, Guid? instructorId = null)
    {
        if (ids is not null) Query.Where(c => ids.Contains(c.Id));
        if (instructorId is { } iid) Query.Where(c => c.InstructorId == iid);
        Query.OrderBy(c => c.Title);
        Query.Select(c => new CourseRef(c.Id, c.Title, c.Slug.Value, c.InstructorId));
    }
}

public sealed class AttemptsForPuzzleSpec : Specification<PuzzleAttempt>
{
    public AttemptsForPuzzleSpec(Guid puzzleId) => Query.Where(a => a.PuzzleId == puzzleId);
}
