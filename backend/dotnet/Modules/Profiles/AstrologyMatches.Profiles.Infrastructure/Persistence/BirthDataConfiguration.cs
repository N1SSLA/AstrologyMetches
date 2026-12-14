using AstrologyMatches.Profiles.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AstrologyMatches.Profiles.Infrastructure.Persistence;

public class BirthDataConfiguration : IEntityTypeConfiguration<BirthData>
{
    public void Configure(EntityTypeBuilder<BirthData> builder)
    {
        builder.ToTable("birth_data");

        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).ValueGeneratedNever();

        builder.Property(b => b.City).HasMaxLength(100).IsRequired();
        builder.Property(b => b.TimeZone).HasMaxLength(100).IsRequired();

        // Одна запись рождения на анкету. Таблицы одного модуля, поэтому FK можно
        builder.HasOne<Profile>()
            .WithOne(p => p.BirthData)
            .HasForeignKey<BirthData>(b => b.ProfileId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(b => b.ProfileId).IsUnique();
    }
}
