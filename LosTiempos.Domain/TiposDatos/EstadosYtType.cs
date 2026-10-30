using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Domain.TiposDatos
{
    public class EstadosYtType
    {
        public static string activo = "Activo";

        public static string inactivo = "Inactivo";
    }

    public static class PalabrasModeracionType
    {
        // Agrega aquí una palabra por entrada; la comparación ignora mayúsculas.
        public static IReadOnlySet<string> Locales { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Tito"
        };
    }
}
