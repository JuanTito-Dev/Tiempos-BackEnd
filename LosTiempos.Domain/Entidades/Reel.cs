using LosTiempos.Domain.Entidades.Bases;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Domain.Entidades
{
    public class Reel : BaseEntidad
    {
        public string Link { get; private set; } = string.Empty;

        public string Titulo { get; private set; } = string.Empty;

        public string PortadaUrl { get; private set; } = string.Empty;

        public string TiktokVideoId { get; private set; } = string.Empty;

        public Reel(string link, string Titulo, string PortadaUrl, string TiktokVideoId)
        {
            Link = link;
            this.Titulo = Titulo;
            this.PortadaUrl = PortadaUrl;
            this.TiktokVideoId = TiktokVideoId;
        }

        public Reel()
        {
            
        }
    }
}
