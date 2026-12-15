using AstrologyMatches.Matching.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AstrologyMatches.Matching.Infrastructure.Persistence;

public class MatchConfiguration : IEntityTypeConfiguration<Match>
{
    public void Configure(EntityTypeBuilder<Match> builder)
    {
        builder.ToTable("matches");

        builder.HasKey(match => match.Id);
        builder.Property(match => match.Id).ValueGeneratedNever();

        builder.HasIndex(match => new { match.UserAId, match.UserBId }).IsUnique();

        // Статус строкой ('Active' / 'Unmatched'), чтобы в БД было понятно без расшифровки чисел
        builder.Property(match => match.Status).HasConversion<string>().HasMaxLength(20);

        // IsActive вычисляется из Status, отдельной колонки для него нет
        builder.Ignore(match => match.IsActive);
    }
}
