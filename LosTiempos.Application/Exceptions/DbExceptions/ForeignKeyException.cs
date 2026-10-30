using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Application.Exceptions.DbExceptions
{
    public class ForeignKeyException(string message) : Exception(message);
}
