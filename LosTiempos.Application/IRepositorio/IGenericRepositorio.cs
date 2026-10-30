using LosTiempos.Application.Dtos.UtilidadesDto;
using LosTiempos.Domain.Entidades.Bases;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Application.IRepositorio
{
    public interface IGenericRepositorio<T> where T : BaseEntidad
    {
        Task<PagedResult<TDto>> ObtenerPaginado<TDto>(
        PaginacionParametros datos,
        Expression<Func<T, TDto>> seleccion,
        Expression<Func<T, bool>>? filtro = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orden = null);
        Task Crear(T entidad);

        Task<T?> FindEntidad(int id);

        Task Delete(int id);

        Task SaveAll(CancellationToken? cancelation = null);
    }
}
