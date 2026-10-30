using LosTiempos.Domain.Entidades;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Application.IServices.INoticiaServicios
{
    public interface IServiceCrearNoticia 
    {
        Task CrearModelo(string Url);
    }
}
