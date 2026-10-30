using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Application.Exceptions.ReelExceptions
{
    public class InvalidTiktokUrlException(string message = "La URL ingresada no es un enlace válido de TikTok.") : Exception(message);
}
