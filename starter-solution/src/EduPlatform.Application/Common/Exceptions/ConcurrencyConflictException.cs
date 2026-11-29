namespace EduPlatform.Application.Common.Exceptions;

/// <summary>
/// Raised by Persistence when a save hits a stale RowVersion (EF Core's
/// DbUpdateConcurrencyException), so Application code never references EF Core.
/// TransactionBehavior turns it into <c>Result.Conflict()</c> (Ch.19 §19.3).
/// </summary>
public class ConcurrencyConflictException : Exception
{
    public ConcurrencyConflictException(string message, Exception inner) : base(message, inner) { }
}
