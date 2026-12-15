using AstrologyMatches.Chat.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AstrologyMatches.Chat.Infrastructure.Persistence;

public class ChatRoomConfiguration : IEntityTypeConfiguration<ChatRoom>
{
    public void Configure(EntityTypeBuilder<ChatRoom> builder)
    {
        builder.ToTable("chats");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        // Один чат на мэтч. Индекс же защищает от двух чатов, если оба участника напишут первыми одновременно
        builder.HasIndex(c => c.MatchId).IsUnique();
    }
}
