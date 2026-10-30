using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Domain.TiposDatos
{
    public class ColoresType
    {
        private static string[] Colores =
        [

            "#E53935",
            "#D81B60",
            "#8E24AA",
            "#5E35B1",
            "#3949AB",
            "#1E88E5",
            "#039BE5",
            "#00ACC1",
            "#00897B",
            "#43A047",
            "#7CB342",
            "#C0CA33",
            "#FDD835",
            "#FFB300",
            "#FB8C00",
            "#F4511E",
            "#6D4C41",
            "#757575",
            "#546E7A",

            "#C62828",
            "#AD1457",
            "#6A1B9A",
            "#4527A0",
            "#283593",
            "#1565C0",
            "#0277BD",
            "#00838F",
            "#00695C",
            "#2E7D32",
            "#558B2F",
            "#9E9D24",
            "#F9A825",
            "#FF8F00",
            "#EF6C00",
            "#D84315",
            "#4E342E",
            "#424242",
            "#37474F",

            "#EC407A",
            "#AB47BC",
            "#7E57C2",
            "#5C6BC0",
            "#42A5F5",
            "#29B6F6",
            "#26C6DA",
            "#26A69A",
            "#66BB6A",
            "#9CCC65",
            "#D4E157",
            "#FFCA28",
            "#FFA726",
            "#FF7043",
            "#8D6E63"
        ];

        public static string GenerateColor()
        {
            return Colores[Random.Shared.Next(Colores.Length)];
        }
    }
}
