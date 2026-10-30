using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Application.Exceptions.ReelExceptions
{
    public class TiktokOEmbedException(string message = "No se pudo obtener la información del video de TikTok. Verifica que sea público.") : Exception(message); 
}
