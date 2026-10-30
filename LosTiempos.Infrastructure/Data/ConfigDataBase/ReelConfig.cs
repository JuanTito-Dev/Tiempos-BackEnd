using LosTiempos.Domain.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Infrastructure.Data.ConfigDataBase
{
    public class ReelConfig : IEntityTypeConfiguration<Reel>
    {
        public void Configure(EntityTypeBuilder<Reel> builder)
        {
            builder.Property(x => x.Link).IsRequired();

            builder.Property(X => X.Titulo).IsRequired();

            builder.Property(X => X.PortadaUrl).IsRequired();

            builder.Property(x => x.TiktokVideoId).IsRequired();
        }
    }
}





