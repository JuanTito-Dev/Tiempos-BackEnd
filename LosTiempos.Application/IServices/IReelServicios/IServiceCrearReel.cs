using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Application.IServices.IReelServicios
{
    public interface IServiceCrearReel
    {
        Task CrearReel(string embedCode);
    }
}
