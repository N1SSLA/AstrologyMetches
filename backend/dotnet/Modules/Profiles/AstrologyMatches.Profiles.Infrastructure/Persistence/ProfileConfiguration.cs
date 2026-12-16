using AstrologyMatches.Profiles.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AstrologyMatches.Profiles.Infrastructure.Persistence;

public class ProfileConfiguration : IEntityTypeConfiguration<Profile>
{
    public void Configure(EntityTypeBuilder<Profile> builder)
    {
        builder.ToTable("profiles");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.Name).HasMaxLength(100).IsRequired();
        builder.Property(p => p.Bio).HasMaxLength(500).IsRequired();
        builder.Property(p => p.Gender).HasMaxLength(30).IsRequired();
        builder.Property(p => p.Interests).HasMaxLength(300).IsRequired();
        builder.Property(p => p.LookingFor).HasMaxLength(100).IsRequired();
        builder.Property(p => p.ResidenceCity).HasMaxLength(100).IsRequired();

        // У одного аккаунта одна анкета. FK на users.users не делаем: между модулями храним только Id
        builder.HasIndex(p => p.UserId).IsUnique();
    }
}
