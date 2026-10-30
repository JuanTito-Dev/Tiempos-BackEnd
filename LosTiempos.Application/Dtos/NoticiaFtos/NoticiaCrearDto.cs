using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Application.Dtos.NoticiaFtos
{
    public class NoticiasCrearDto
    {
        [Required(ErrorMessage = "La URL es obligatoria.")]
        [RegularExpression(@"^https?://[^\s/$.?#].[^\s]*$", ErrorMessage = "Debe ser una URL web válida que comience con http o https.")]
        public required string Url {  get; set; } 
    }
}
