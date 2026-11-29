using EduPlatform.Domain.Common;

namespace EduPlatform.Domain.Play.Events;

/// <summary>
/// Raised when a wagered answer is recorded. No subscriber yet; DH-3 (badges) and
/// DH-5 (calibration, Bug Author points) observe it.
/// </summary>
public record PuzzleAnsweredEvent(Guid PuzzleId, Guid StudentId, int Chips, bool IsCorrect, int Points) : DomainEvent;
