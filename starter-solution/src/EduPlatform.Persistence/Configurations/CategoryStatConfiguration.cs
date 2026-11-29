using EduPlatform.Persistence.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduPlatform.Persistence.Configurations;

public class CategoryStatConfiguration : IEntityTypeConfiguration<CategoryStat>
{
    public void Configure(EntityTypeBuilder<CategoryStat> b)
    {
        b.ToTable("CategoryStats");
        b.HasKey(s => s.CategoryId);
        b.Property(s => s.CategoryId).ValueGeneratedNever();
        b.Property(s => s.TotalRevenue).HasPrecision(18, 2);
        b.Property(s => s.AverageRating).HasPrecision(2, 1);
        b.Property(s => s.UpdatedAtUtc).HasDefaultValueSql("SYSUTCDATETIME()");
        b.HasOne(s => s.Category).WithOne().HasForeignKey<CategoryStat>(s => s.CategoryId)
            .OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(s => s.TotalRevenue).HasDatabaseName("IX_CategoryStats_TotalRevenue").IsDescending();
    }
}
