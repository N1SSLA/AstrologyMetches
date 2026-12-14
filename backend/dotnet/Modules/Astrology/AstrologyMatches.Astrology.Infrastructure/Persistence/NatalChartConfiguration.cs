using AstrologyMatches.Astrology.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AstrologyMatches.Astrology.Infrastructure.Persistence;

public class NatalChartConfiguration : IEntityTypeConfiguration<NatalChart>
{
    public void Configure(EntityTypeBuilder<NatalChart> builder)
    {
        builder.ToTable("natal_charts");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.City).HasMaxLength(100).IsRequired();

        // У одного аккаунта одна натальная карта. FK на users.users не делаем: между модулями храним только Id
        builder.HasIndex(c => c.UserId).IsUnique();

        // Таблицы одного модуля, поэтому FK можно
        builder.HasMany(c => c.Positions)
            .WithOne()
            .HasForeignKey(p => p.NatalChartId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
