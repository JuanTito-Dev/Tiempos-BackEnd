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
    public class StreamConfig : IEntityTypeConfiguration<StreamYt>
    {
        public void Configure(EntityTypeBuilder<StreamYt> builder)
        {
            builder.HasKey(x => x.id);

            builder.HasIndex(x => x.broadcastId).IsUnique();

            builder.HasAlternateKey(x => x.broadcastId);
        }
    }
}
