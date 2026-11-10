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
        public string CodigoHtml { get; private set; } = string.Empty;

        public Reel(string CodigoHtml)
        {
            this.CodigoHtml = CodigoHtml;   
        }

        public Reel()
        {
            
        }
    }
}
