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
    internal class NoticiaConfig : IEntityTypeConfiguration<Noticia>
    {
        public void Configure(EntityTypeBuilder<Noticia> builder)
        {
            builder.Property(x => x.Titulo).IsRequired();

            builder.Property(x => x.UrlImagen).IsRequired();

            builder.Property(x => x.Fecha).IsRequired();

            builder.Property(x => x.Descripcion).IsRequired().HasMaxLength(350);

            builder.Property(x => x.Url).IsRequired();
        }
    }
}
