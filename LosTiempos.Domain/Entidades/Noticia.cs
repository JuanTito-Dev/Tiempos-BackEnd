using LosTiempos.Domain.Entidades.Bases;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Domain.Entidades
{
    public class Noticia : BaseEntidad
    {
        public string Titulo { get; private set; } = string.Empty;

        public string UrlImagen { get; private set; } = string.Empty;

        public string Descripcion { get; private set; } = string.Empty;

        public DateTime Fecha { get; private set; } = new();

        public string Url { get; private set; } = string.Empty;

        public string Categoria { get; private set; } = string.Empty;


        public Noticia(string Titulo, string UrlImagen, string Descripcion, DateTime Fecha, string Url, string Categoria)
        {
            this.Titulo = Titulo;
            this.UrlImagen = UrlImagen;
            this.Descripcion = Descripcion;
            this.Fecha = Fecha;
            this.Url = Url;
            this.Categoria = Categoria;
        }


    }
}
