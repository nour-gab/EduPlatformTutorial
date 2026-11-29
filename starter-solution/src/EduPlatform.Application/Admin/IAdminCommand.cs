namespace EduPlatform.Application.Admin;

/// <summary>
/// Marker for admin commands. Every request implementing it is written to the
/// AdminActionLog by <see cref="Behaviors.AdminAuditBehavior{TRequest,TResponse}"/> (Ch.20 §20.6).
/// </summary>
public interface IAdminCommand
{
    Guid? EntityId { get; }
}
