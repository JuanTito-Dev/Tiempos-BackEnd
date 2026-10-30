using LosTiempos.Domain.Entidades.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Infrastructure.Data.ConfigDataBase
{
    public class UsuarioConfig : IEntityTypeConfiguration<Usuario>
    {
        public void Configure(EntityTypeBuilder<Usuario> builder)
        {
            builder.ToTable("User");

            builder.HasKey(x => x.Id);

            builder.HasIndex(x => x.Email).IsUnique().HasDatabaseName("uniqueEmailUser");

            builder.Property(x => x.Nombre).IsRequired();

            builder.Property(x => x.Email);

            builder.Property(x => x.Auth)
                .IsRequired()
                .HasDefaultValue(false);

            builder.Property(x => x.AuthProvider)
                .HasMaxLength(32);

            builder.HasAlternateKey(u => u.UserName);

        }
    }
}
