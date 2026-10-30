using LosTiempos.Application.Dtos.ReelDtos;
using LosTiempos.Application.Dtos.UtilidadesDto;
using LosTiempos.Application.IRepositorio;
using LosTiempos.Domain.Entidades;
using LosTiempos.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Infrastructure.Repositorio
{
    public class ReelRepositorio : GenericRepositorio<Reel>, IReelRepositorio
    {
        private readonly DbSet<Reel> _reels;
        public ReelRepositorio(AppDbContext _db) : base(_db)
        {
            _reels = _db.Set<Reel>();
        }

        

    }
}
