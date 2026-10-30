using LosTiempos.Application.Dtos.NoticiaFtos;
using LosTiempos.Application.Dtos.UtilidadesDto;
using LosTiempos.Application.IRepositorio;
using LosTiempos.Domain.Entidades;
using LosTiempos.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Infrastructure.Repositorio
{
    public class NoticiaRepositorio : GenericRepositorio<Noticia>, INoticiaRepositorio
    {
        private readonly DbSet<Noticia> _noticias;
        
        public NoticiaRepositorio(AppDbContext _db) : base(_db)
        {
            _noticias = _db.Set<Noticia>();
        }

        
    }
}
