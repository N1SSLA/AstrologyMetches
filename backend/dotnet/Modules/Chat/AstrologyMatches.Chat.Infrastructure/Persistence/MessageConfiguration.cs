using AstrologyMatches.Chat.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AstrologyMatches.Chat.Infrastructure.Persistence;

public class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.ToTable("messages");

        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();

        builder.Property(m => m.Body).HasMaxLength(Message.MaxBodyLength).IsRequired();

        // chats и messages в одной схеме, поэтому FK здесь можно
        builder.HasOne<ChatRoom>()
            .WithMany()
            .HasForeignKey(m => m.ChatId)
            .OnDelete(DeleteBehavior.Cascade);

        // История чата постранично по времени
        builder.HasIndex(m => new { m.ChatId, m.SentAt });
    }
}
