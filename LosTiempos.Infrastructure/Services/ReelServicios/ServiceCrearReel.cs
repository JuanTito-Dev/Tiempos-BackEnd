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
    public class ServiceCrearReel(IReelRepositorio _db) : IServiceCrearReel
    {
        public async Task CrearReel(string embedCode)
        {
            if (string.IsNullOrWhiteSpace(embedCode))
                throw new InvalidTiktokUrlException("El código embebido es obligatorio.");

            if (!EsEmbedTiktokValido(embedCode))
                throw new InvalidTiktokUrlException(
                    "El código embebido no corresponde a un reproductor válido de TikTok.");

            var reel = new Reel(
                CodigoHtml: embedCode
            );

            await _db.Crear(reel);
            await _db.SaveAll();
        }

        private static bool EsEmbedTiktokValido(string embedCode)
        {
            var match = Regex.Match(
                embedCode,
                @"<iframe\b[^>]*\bsrc\s*=\s*[""']([^""']+)[""']",
                RegexOptions.IgnoreCase
            );

            if (!match.Success)
                return false;

            if (!Uri.TryCreate(match.Groups[1].Value, UriKind.Absolute, out var uri))
                return false;

            return uri.Scheme == Uri.UriSchemeHttps
                && uri.Host.Equals("www.tiktok.com", StringComparison.OrdinalIgnoreCase)
                && Regex.IsMatch(
                    uri.AbsolutePath,
                    @"^/player/v1/\d+$",
                    RegexOptions.IgnoreCase
                );
        }
    }
}
