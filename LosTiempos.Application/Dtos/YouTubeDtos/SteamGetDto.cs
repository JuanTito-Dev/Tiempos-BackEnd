using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Application.Dtos.YouTubeDtos
{
    public class SteamGetDto
    {
        public string broadcastId { get; set; } = string.Empty;

        public string nombre { get; set; } = string.Empty;

        public string descripcion { get; set; } = string.Empty;

        public string watchUrl {  get; set; } = string.Empty;

        public int Espectadores {  get; set; } = 0;

        public DateTime incio { get;  set; } 

        public DateTime fin { get; set; }

        public string estado { get; set; } = string.Empty;
    }
}
