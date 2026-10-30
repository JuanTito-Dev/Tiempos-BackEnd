using LosTiempos.Application.Exceptions.ReelExceptions;
using LosTiempos.Application.IRepositorio;
using LosTiempos.Application.IServices.IReelServicios;
using LosTiempos.Domain.Entidades;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace LosTiempos.Infrastructure.Services.ReelServicios
{
    public class ServiceCrearReel(IReelRepositorio _db, HttpClient _httpClient) : IServiceCrearReel
    {
        public async Task CrearReel(string link)
        {
            if (string.IsNullOrWhiteSpace(link))
                throw new InvalidTiktokUrlException("La URL del video es obligatoria.");

            // 1. Extraer ID numérico
            var videoId = ExtraerTiktokVideoId(link);
            if (string.IsNullOrEmpty(videoId))
                throw new InvalidTiktokUrlException("Solo se permiten enlaces de videos de la cuenta @lostiemposbol en TikTok.");

            // 2. Consultar oEmbed de TikTok
            var oembedEndpoint = $"https://www.tiktok.com/oembed?url={Uri.EscapeDataString(link)}";
            var response = await _httpClient.GetAsync(oembedEndpoint);

            if (!response.IsSuccessStatusCode)
                throw new TiktokOEmbedException();

            var tiktokData = await response.Content.ReadFromJsonAsync<TikTokOEmbedResponse>();
            if (tiktokData == null || string.IsNullOrEmpty(tiktokData.ThumbnailUrl))
                throw new TiktokOEmbedException("La respuesta de TikTok no contiene una portada válida.");

            // 3. Crear entidad y persistir en BD
            var reel = new Reel(
                link: link,
                Titulo: tiktokData.Title,
                PortadaUrl: tiktokData.ThumbnailUrl,
                TiktokVideoId: videoId
            );

            await _db.Crear(reel);
            await _db.SaveAll();
        }

        // DTO interno para mapear la respuesta json de TikTok
        internal class TikTokOEmbedResponse
        {
            [JsonPropertyName("title")]
            public string Title { get; set; } = string.Empty;

            [JsonPropertyName("thumbnail_url")]
            public string ThumbnailUrl { get; set; } = string.Empty;
        }

        #region Helpers
        private static string ExtraerTiktokVideoId(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var videoUri)
                || (videoUri.Scheme != Uri.UriSchemeHttps && videoUri.Scheme != Uri.UriSchemeHttp)
                || !(videoUri.IdnHost.Equals("www.tiktok.com", StringComparison.OrdinalIgnoreCase)
                    || videoUri.IdnHost.Equals("tiktok.com", StringComparison.OrdinalIgnoreCase)))
            {
                return string.Empty;
            }

            var pathSegments = videoUri.AbsolutePath
                .Split('/', StringSplitOptions.RemoveEmptyEntries);

            if (pathSegments.Length != 3
                || !pathSegments[0].Equals("@lostiemposbol", StringComparison.OrdinalIgnoreCase)
                || !pathSegments[1].Equals("video", StringComparison.OrdinalIgnoreCase)
                || !Regex.IsMatch(pathSegments[2], @"^\d+$"))
            {
                return string.Empty;
            }

            return pathSegments[2];
        }
        #endregion
    }
}
