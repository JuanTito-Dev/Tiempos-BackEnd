using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Domain.Configuration
{
    public class YouTubeSettings
    {
        public const string Secction = "YouTubeKeys";

        public string Id_Client { get; set; } = String.Empty;

        public string Secret_Client { get; set;} = String.Empty;

        public string RefreshToken { get; set; } = String.Empty;

        public string ApllicationName { get; set; } = String.Empty;
    }
}
