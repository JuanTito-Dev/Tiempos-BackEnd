using LosTiempos.Domain.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Infrastructure.Data.ConfigDataBase
{
    public class MessageChatConfig : IEntityTypeConfiguration<MessageChat>
    {
        public void Configure(EntityTypeBuilder<MessageChat> builder)
        {
            builder.HasKey(x => x.id);

            builder.HasIndex(x => x.BroadCastIdYt);

            builder.HasIndex(x => x.Message);

            builder.Property(x => x.Message).IsRequired().HasMaxLength(10000);
            builder.Property(x => x.BroadCastIdYt).IsRequired();

            builder.HasOne(x => x.User)
                .WithMany(x => x.MessageChats)
                .HasForeignKey(x => x.UserId)
                .HasConstraintName("fx_user_chats")
                .OnDelete(DeleteBehavior.Cascade).IsRequired();

            builder.HasOne(x => x.StreamYt)
                .WithMany(x => x.Messages)
                .HasForeignKey(x => x.BroadCastIdYt)
                .HasPrincipalKey( x => x.broadcastId)
                .HasConstraintName("fx_stream_chats")
                .OnDelete(DeleteBehavior.Cascade).IsRequired();
        }
    }
}
