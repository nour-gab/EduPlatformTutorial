using EduPlatform.Domain.Admin;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduPlatform.Persistence.Configurations;

public class AdminActionLogConfiguration : IEntityTypeConfiguration<AdminActionLog>
{
    public void Configure(EntityTypeBuilder<AdminActionLog> b)
    {
        b.ToTable("AdminActionLogs");
        b.HasKey(l => l.Id);
        b.Property(l => l.Action).HasMaxLength(100).IsRequired();
        b.Property(l => l.EntityType).HasMaxLength(100).IsRequired();
        b.Property(l => l.Details).IsRequired(); // nvarchar(max) JSON
        b.Property(l => l.RowVersion).IsRowVersion();
        b.HasIndex(l => l.OccurredAtUtc).HasDatabaseName("IX_AdminActionLogs_OccurredAtUtc").IsDescending();
        b.HasIndex(l => new { l.EntityType, l.EntityId }).HasDatabaseName("IX_AdminActionLogs_Entity");
    }
}
