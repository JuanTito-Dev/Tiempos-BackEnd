using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Application.Dtos.YouTubeDtos
{
    public class CrearTrasmicionDto
    {
        public string Titulo { get; set; } = String.Empty;

        public string Descripcion { get; set; } = String.Empty;

        public DateTime Inicio = DateTime.UtcNow;
    }
}
