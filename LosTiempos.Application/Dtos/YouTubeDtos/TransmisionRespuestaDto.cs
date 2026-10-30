using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Application.Dtos.YouTubeDtos
{
    public record TransmisionRespuestaDto
    {
        public string nombre { get; set; } = string.Empty;

        public string descripcion { get; set; } = string.Empty;

        public DateTime incio { get; set; } = DateTime.UtcNow;
        public string BroadcastId { get; set; } = String.Empty;

        public string WatchUrl { get; set; } = String.Empty;

        public string EmbeUrl { get; set; } = String.Empty;

        public string RtmpServerUrl { get; set; } = String.Empty;

        public string StreamingKey { get; set; } = String.Empty;

        public string Estado { get; set; } = string.Empty;
    }
}
