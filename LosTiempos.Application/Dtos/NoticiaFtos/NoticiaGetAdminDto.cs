using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Application.Dtos.NoticiaFtos
{
    public class NoticiaGetAdminDto
    {
        public int Id { get; set; } 
        public string Titulo { get; set; } = string.Empty;

        public string Categoria { get; set; } = string.Empty;

        public string UrlImagen { get; set; } = string.Empty;

        public string Descripcion { get; set; } = string.Empty;

        public DateTime Fecha { get; set; } = new();

        public string Url { get; set; } = string.Empty;
    }
}
