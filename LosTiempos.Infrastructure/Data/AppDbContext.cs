using LosTiempos.Domain.Entidades;
using LosTiempos.Domain.Entidades.Identity;
using LosTiempos.Infrastructure.Data.ConfigDataBase;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Infrastructure.Data
{
    public class AppDbContext : IdentityDbContext<Usuario, IdentityRole<Guid>, Guid>
    {
        public AppDbContext(DbContextOptions<AppDbContext> _context) : base(_context)
        {

        }

        public DbSet<StreamYt> Streams { get; set; }

        public DbSet<MessageChat> MessageChats { get; set; }

        public DbSet<Noticia> Noticias { get; set; }

        public DbSet<Reel> Reels { get; set; }


        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.ApplyConfigurationsFromAssembly(typeof(UsuarioConfig).Assembly);
            builder.ApplyConfigurationsFromAssembly(typeof(StreamConfig).Assembly);
            builder.ApplyConfigurationsFromAssembly(typeof(MessageChatConfig).Assembly);
            builder.ApplyConfigurationsFromAssembly(typeof(NoticiaConfig).Assembly);
            builder.ApplyConfigurationsFromAssembly(typeof(ReelConfig).Assembly);
        }
    }
}
