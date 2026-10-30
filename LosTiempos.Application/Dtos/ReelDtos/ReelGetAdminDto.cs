using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Application.Dtos.ReelDtos
{
    public class ReelGetAdminDto
    {
        public int Id { get; set; }
        public string Link { get; set; } = string.Empty;

        public string Titulo { get; set; } = string.Empty;

        public string PortadaUrl { get; set; } = string.Empty;

        public string TiktokVideoId { get; set; } = string.Empty;
    }
}
