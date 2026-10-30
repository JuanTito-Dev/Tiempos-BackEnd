using LosTiempos.Application.Dtos.UtilidadesDto;
using LosTiempos.Application.Dtos.YouTubeDtos;
using LosTiempos.Application.Exceptions.StreamYtEceptions;
using LosTiempos.Application.IRepositorio;
using LosTiempos.Domain.Entidades;
using LosTiempos.Domain.TiposDatos;
using LosTiempos.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Infrastructure.Repositorio
{
    public class SreamYtRepositorio : GenericRepositorio<StreamYt>, IStreamYtRepositorio
    {
        private readonly AppDbContext _db;
        private readonly DbSet<StreamYt> _set;
        public SreamYtRepositorio(AppDbContext _db) : base(_db)
        {
            this._db = _db;
            _set = _db.Set<StreamYt>();
        }

        public async Task<bool> ExisteRegistro()
        {
            return await _set.AnyAsync(x => x.estado == EstadosYtType.activo);
        }

        public async Task<StreamYt> BuscarStreamActivo()
        {
            if (!await ExisteRegistro()) throw new StreamActivoNoExits();

            var stream = await _set.FirstOrDefaultAsync(x => x.estado == EstadosYtType.activo);

            if(stream == null) throw new StreamNotFound();

            return stream;
        }

        public Task<StreamYt?> ObtenerStreamActivoSiExiste()
        {
            return _set.FirstOrDefaultAsync(x => x.estado == EstadosYtType.activo);
        }

        public async Task<string> ObtenerLink()
        {
            var stream = await ObtenerStreamActivoSiExiste() ?? await ObtenerUltimo();
            return stream?.ObtenerUrlEmbed() ?? string.Empty;
        }

        public Task<StreamYt?> ObtenerUltimo()
        {
            return _set.OrderByDescending(x => x.id).FirstOrDefaultAsync();
        }


    }
}
