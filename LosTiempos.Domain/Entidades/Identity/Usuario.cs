using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Domain.Entidades.Identity
{
    public class Usuario : IdentityUser<Guid>
    {
        public required string Nombre { get; set; }

        public required string Apellido { get; set; }

        public required string AvatarColor { get; set; }

        public bool Auth { get; set; }

        public string? AuthProvider { get; set; }

        public ICollection<MessageChat> MessageChats { get; set; } = new List<MessageChat>();
    }
}
