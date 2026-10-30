using LosTiempos.Application.Dtos.UtilidadesDto;
using LosTiempos.Application.Dtos.YouTubeDtos;
using LosTiempos.Domain.Entidades;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Application.IRepositorio
{
    public interface IStreamYtRepositorio : IGenericRepositorio<StreamYt>
    {
        Task<bool> ExisteRegistro();

        Task<StreamYt> BuscarStreamActivo();

        Task<StreamYt?> ObtenerStreamActivoSiExiste();

        Task<string> ObtenerLink();

        Task<StreamYt?> ObtenerUltimo();

        
    }
}
