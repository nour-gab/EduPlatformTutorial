using System.Text.Json;
using EduPlatform.Domain.Courses;
using EduPlatform.Domain.Play;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduPlatform.Persistence.Configurations;

/// <summary>DecodeHall DH-1: Guess-the-Output puzzles.</summary>
public class PuzzleConfiguration : IEntityTypeConfiguration<Puzzle>
{
    public void Configure(EntityTypeBuilder<Puzzle> b)
    {
        b.ToTable("Puzzles");
        b.HasKey(p => p.Id);

        b.Property(p => p.Title).HasMaxLength(Puzzle.TitleMax).IsRequired();
        b.Property(p => p.Prompt).HasMaxLength(Puzzle.PromptMax).IsRequired();
        b.Property(p => p.Code).HasMaxLength(Puzzle.CodeMax).IsRequired();
        b.Property(p => p.Language).HasMaxLength(Puzzle.LanguageMax).IsRequired();
        b.Property(p => p.Topic).HasMaxLength(Puzzle.TopicMax).IsRequired();
        b.Property(p => p.ExpectedAnswer).HasMaxLength(Puzzle.AnswerMax).IsRequired();
        b.Property(p => p.Explanation).HasMaxLength(Puzzle.ExplanationMax);
        b.Property(p => p.Kind).HasConversion<int>();
        b.Property(p => p.AnswerMode).HasConversion<int>();
        b.Property(p => p.Status).HasConversion<int>();
        b.Property(p => p.RowVersion).IsRowVersion();

        // Choices: List<string> in a private field, stored as a JSON array (outputs can be multi-line).
        b.Ignore(p => p.Choices);
        b.Property<List<string>>("_choices")
            .HasColumnName("Choices")
            .HasConversion(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>(),
                new ValueComparer<List<string>>(
                    (a, c) => a!.SequenceEqual(c!),
                    v => v.Aggregate(0, (h, x) => HashCode.Combine(h, x.GetHashCode())),
                    v => v.ToList()))
            .HasMaxLength(4000)
            .IsRequired();

        b.HasQueryFilter(p => !p.IsDeleted);

        // Course-owned puzzles; NULL = global practice pool. Restrict: puzzles carry scored history.
        b.HasOne<Course>().WithMany().HasForeignKey(p => p.CourseId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(p => new { p.Status, p.CourseId }).HasDatabaseName("IX_Puzzles_Status_CourseId");
        b.HasIndex(p => p.AuthorId).HasDatabaseName("IX_Puzzles_AuthorId");
    }
}

public class PuzzleAttemptConfiguration : IEntityTypeConfiguration<PuzzleAttempt>
{
    public void Configure(EntityTypeBuilder<PuzzleAttempt> b)
    {
        b.ToTable("PuzzleAttempts");
        b.HasKey(a => a.Id);

        b.Property(a => a.Wager)
            .HasConversion(w => w.Chips, v => new Wager(v))
            .HasColumnName("Chips")
            .IsRequired();
        b.Property(a => a.Answer).HasMaxLength(Puzzle.AnswerMax).IsRequired();
        b.Property(a => a.RowVersion).IsRowVersion();

        b.HasOne<Puzzle>().WithMany().HasForeignKey(a => a.PuzzleId).OnDelete(DeleteBehavior.Restrict);

        // One solo attempt per student per puzzle. The handler checks first; this index is the
        // safety net for two tabs submitting at the same moment.
        b.HasIndex(a => new { a.StudentId, a.PuzzleId })
            .IsUnique()
            .HasDatabaseName("UQ_PuzzleAttempts_Student_Puzzle");
    }
}
