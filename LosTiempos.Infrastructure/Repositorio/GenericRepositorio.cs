using LosTiempos.Application.Dtos.UtilidadesDto;
using LosTiempos.Application.Exceptions.DbExceptions;
using LosTiempos.Application.IRepositorio;
using LosTiempos.Domain.Entidades.Bases;
using LosTiempos.Infrastructure.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Infrastructure.Repositorio
{
    public class GenericRepositorio<T>(AppDbContext _db) : IGenericRepositorio<T> where T : BaseEntidad
    {
        private readonly DbSet<T> _set = _db.Set<T>();


        public async Task<PagedResult<TDto>> ObtenerPaginado<TDto>(
        PaginacionParametros datos,
        Expression<Func<T, TDto>> seleccion,
        Expression<Func<T, bool>>? filtro = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orden = null)
        {
            IQueryable<T> query = _set;

            // 1. Aplicar filtro si existe
            if (filtro != null)
            {
                query = query.Where(filtro);
            }

            // 2. Obtener conteo total antes de paginar
            var totalCount = await query.CountAsync();

            if (totalCount == 0)
            {
                return new PagedResult<TDto>(new List<TDto>(), 0, datos.PageIndex, datos.PageSize);
            }

            // 3. Aplicar ordenamiento si existe
            if (orden != null)
            {
                query = orden(query);
            }

            // 4. Aplicar Skip, Take y la proyección Select hacia el DTO
            var items = await query
                .Skip((datos.PageIndex - 1) * datos.PageSize)
                .Take(datos.PageSize)
                .Select(seleccion)
                .ToListAsync();

            return new PagedResult<TDto>(items, totalCount, datos.PageIndex, datos.PageSize);
        }

        public async Task Crear(T entidad)
        {
            await _set.AddAsync(entidad);
        }

        public async Task Delete(int id)
        {
            var entidad = await FindEntidad(id);

            if (entidad == null) throw new EntidadNotFoundException($"{typeof(T).Name} Registro no encontrado");

            _set.Remove(entidad);
        }

        public async Task<T?> FindEntidad(int id)
        {
            var entidad = await _set.FindAsync(id);

            return entidad;
        }

        public async Task SaveAll(CancellationToken? cancelation = null)
        {
            await _db.SaveChangesAsync(cancelation ?? CancellationToken.None);
        }
    }
}
