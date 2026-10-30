using LosTiempos.Domain.Entidades.Bases;
using LosTiempos.Domain.Entidades.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Domain.Entidades
{
    public class MessageChat : BaseEntidad
    {
        public string Message { get; set; } = string.Empty;

        public DateTime Fecha { get; set; } = DateTime.UtcNow;

        public required Guid UserId { get; set; }

        public Usuario User { get; set; } = null!;

        public string BroadCastIdYt { get; set; } = string.Empty;

        public StreamYt StreamYt { get; set; } = null!;

    }
}
