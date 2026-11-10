using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Application.Dtos.NoticiaFtos
{
    public class ReelCrearDto
    {
        [Required(ErrorMessage = "El embed es obligatorio.")]
        public required string Url {  get; set; } 
    }
}
