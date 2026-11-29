using EduPlatform.Domain.Activity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduPlatform.Persistence.Configurations;

/// <summary>Rollup row per (student, week) — Ch.18 §18.5, mapped in Ch.21.</summary>
public class WeeklyActivityConfiguration : IEntityTypeConfiguration<WeeklyActivity>
{
    public void Configure(EntityTypeBuilder<WeeklyActivity> b)
    {
        b.ToTable("WeeklyActivity");
        b.HasKey(w => w.Id);
        b.Property(w => w.WeekStartUtc).HasColumnType("date");

        // int[7] stored as "mon,tue,…,sun". The comparer makes EF detect in-place element changes.
        b.Property(w => w.MinutesByDay)
            .HasConversion(
                v => string.Join(',', v),
                v => v.Split(',', StringSplitOptions.None).Select(int.Parse).ToArray(),
                new ValueComparer<int[]>(
                    (a, c) => a!.SequenceEqual(c!),
                    v => v.Aggregate(0, (h, x) => HashCode.Combine(h, x)),
                    v => v.ToArray()))
            .HasMaxLength(100)
            .IsRequired();

        b.Property(w => w.RowVersion).IsRowVersion();
        b.HasIndex(w => new { w.StudentId, w.WeekStartUtc })
            .IsUnique()
            .HasDatabaseName("UQ_WeeklyActivity_Student_Week");
    }
}
