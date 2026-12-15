using AstrologyMatches.Matching.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AstrologyMatches.Matching.Infrastructure.Persistence;

public class SwipeConfiguration : IEntityTypeConfiguration<Swipe>
{
    public void Configure(EntityTypeBuilder<Swipe> builder)
    {
        builder.ToTable("swipes");

        builder.HasKey(swipe => swipe.Id);
        builder.Property(swipe => swipe.Id).ValueGeneratedNever();

        builder.Property(swipe => swipe.Decision)
            .HasConversion<string>()
            .HasMaxLength(10)
            .IsRequired();

        builder.HasIndex(swipe => new { swipe.FromUserId, swipe.ToUserId }).IsUnique();
        builder.HasIndex(swipe => new { swipe.ToUserId, swipe.FromUserId });
    }
}
