using EduPlatform.Domain.Common;

namespace EduPlatform.Domain.Admin;

/// <summary>Audit trail row written for every admin command (Ch.20 §20.6).</summary>
public class AdminActionLog : BaseEntity
{
    public Guid AdminId { get; private set; }
    public string Action { get; private set; } = "";
    public string EntityType { get; private set; } = "";
    public Guid? EntityId { get; private set; }
    public string Details { get; private set; } = "";
    public DateTime OccurredAtUtc { get; private set; } = DateTime.UtcNow;

    private AdminActionLog() { }

    public AdminActionLog(Guid adminId, string action, string entityType, Guid? entityId, string details)
    {
        AdminId = adminId;
        Action = action;
        EntityType = entityType;
        EntityId = entityId;
        Details = details;
    }
}
