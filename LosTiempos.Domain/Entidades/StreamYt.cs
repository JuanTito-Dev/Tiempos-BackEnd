using LosTiempos.Domain.Entidades.Bases;
using LosTiempos.Domain.TiposDatos;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading.Tasks.Dataflow;

namespace LosTiempos.Domain.Entidades
{
    public class StreamYt : BaseEntidad
    {
        public string nombre { get; private set; } = string.Empty;

        public string descripcion { get; private set; } = string.Empty;

        public DateTime incio { get; private set; } = DateTime.UtcNow;

        public DateTime fin {  get; set; }

        public int Espectadores {  get; private set; } = 0;

        public string broadcastId { get; private set; } = string.Empty;

        public string watchUrl { get; private set; } = string.Empty;

        public string embeUrl { get; private set; } = string.Empty;

        public string rtmpServerUrl { get; private set; } = string.Empty;

        public string streamingKey { get; private set; } = string.Empty;

        public string estado { get; private set; } = EstadosYtType.activo;

        public string ObtenerUrlEmbed()
        {
            return string.IsNullOrWhiteSpace(broadcastId)
                ? embeUrl
                : $"https://www.youtube.com/embed/{Uri.EscapeDataString(broadcastId)}";
        }

        public ICollection<MessageChat> Messages { get; set; }

        public StreamYt(string nombre, string Descripcion, string broactcast, string watchUrl, string embeUrl, string rtmServerUrl, string streamkey)
        {
            this.nombre = nombre;
            descripcion = Descripcion;
            this.broadcastId = broactcast;
            this.watchUrl = watchUrl;
            this.embeUrl = embeUrl;
            rtmpServerUrl = rtmServerUrl;
            streamingKey = streamkey;
            Messages = new List<MessageChat>();
        }

        public StreamYt()
        {
        }

        public void Finalizar(int espectadores)
        {
            if (estado == EstadosYtType.inactivo) return;

            estado = EstadosYtType.inactivo;
            fin = DateTime.UtcNow;
            Espectadores = espectadores;
        }
    }
}
