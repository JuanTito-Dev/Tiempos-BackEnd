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

            var videoId = ExtraerTiktokVideoId(link);

            if (string.IsNullOrEmpty(videoId))
                throw new InvalidTiktokUrlException(
                    "Solo se permiten enlaces de videos de la cuenta @lostiemposbol en TikTok.");

            var titulo = string.Empty;
            var portadaUrl = string.Empty;

            var oembedEndpoint =
                $"https://www.tiktok.com/oembed?url={Uri.EscapeDataString(link)}";

            var response = await _httpClient.GetAsync(oembedEndpoint);

            if (response.IsSuccessStatusCode)
            {
                var tiktokData =
                    await response.Content.ReadFromJsonAsync<TikTokOEmbedResponse>();

                if (tiktokData != null)
                {
                    titulo = tiktokData.Title ?? string.Empty;
                    portadaUrl = tiktokData.ThumbnailUrl ?? string.Empty;
                }
            }

            var reel = new Reel(
                link: link,
                Titulo: titulo,
                PortadaUrl: portadaUrl,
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
