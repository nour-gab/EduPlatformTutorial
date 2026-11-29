namespace EduPlatform.Domain.Play;

/// <summary>Which mechanic a puzzle belongs to. DH-2 adds BugHunt, DH-3 adds Sequence.</summary>
public enum PuzzleKind
{
    GuessOutput = 0,
}

/// <summary>How the student's answer is checked.</summary>
public enum AnswerMode
{
    /// <summary>Type the exact output (normalized by <see cref="AnswerText"/>).</summary>
    ExactText = 0,
    /// <summary>Pick one of the authored choices.</summary>
    Choice = 1,
}

public enum PuzzleStatus
{
    Draft = 0,
    Published = 1,
    Archived = 2,
}
