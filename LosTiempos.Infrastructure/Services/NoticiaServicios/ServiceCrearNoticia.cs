using HtmlAgilityPack;
using LosTiempos.Application.IRepositorio;
using LosTiempos.Application.IServices.INoticiaServicios;
using LosTiempos.Application.Exceptions.NoticiaExceptions;
using LosTiempos.Domain.Entidades;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace LosTiempos.Infrastructure.Services.ModelsServices
{
    public class ServiceCrearNoticia : IServiceCrearNoticia
    {
        private const string DominioPermitido = "lostiempos.com";
        private readonly IHttpClientFactory httpClient;
        private readonly INoticiaRepositorio _db;

        public ServiceCrearNoticia(IHttpClientFactory http, INoticiaRepositorio _db )
        {
           httpClient = http;
            this._db = _db;
                
        }

        public async Task CrearModelo(string Url)
        {
            if (!Uri.TryCreate(Url, UriKind.Absolute, out var uriNoticia) || !EsDominioPermitido(uriNoticia))
            {
                throw new DominioNoticiaNoValidoException();
            }

            var client = httpClient.CreateClient();

            client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");

            // 1. Petición HTTP directa
            // Si el DNS falla, la URL no existe o no hay red, HttpClient lanzará HttpRequestException
            // Tu Handler global lo atrapará automáticamente.
            var response = await client.GetAsync(Url);

            // 2. Si la web responde 404, 500, 403, etc., EnsureSuccessStatusCode lanza HttpRequestException
            response.EnsureSuccessStatusCode();

            var html = await response.Content.ReadAsStringAsync();
            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            // 3. Extracción de metadata
            var titulo = ObtenerContenidoMeta(doc, "og:title")
                        ?? ObtenerContenidoMeta(doc, "twitter:title", "name")
                        ?? doc.DocumentNode.SelectSingleNode("//title")?.InnerText?.Trim();

            var imagen = ObtenerContenidoMeta(doc, "og:image")
                        ?? ObtenerContenidoMeta(doc, "twitter:image", "name");

            var descripcion = ObtenerContenidoMeta(doc, "og:description")
                             ?? ObtenerContenidoMeta(doc, "description", "name")
                             ?? doc.DocumentNode.SelectSingleNode("//p")?.InnerText?.Trim();

            // 2. Limpiar entitites HTML y recortar a 350 caracteres máximo
            var descripcionLimpia = HtmlEntity.DeEntitize(descripcion ?? string.Empty);
            var descripcionRecortada = LimitarTexto(descripcionLimpia, 350);

            // 1. Extraer Categoría
            var categoriaMeta = ObtenerContenidoMeta(doc, "article:section")
                                ?? ObtenerContenidoMeta(doc, "category", "name");

            var categoriaHtml = ObtenerTextoPorClase(doc, "subsection");

            var categoriaLimpia = HtmlEntity.DeEntitize(categoriaMeta ?? categoriaHtml ?? "General");


            // 2. Extraer Fecha de Publicación
            var fecha = ExtraerFechaPublicacion(doc);

            var noticia = new Noticia(
                Titulo: HtmlEntity.DeEntitize(titulo ?? "Sin título"),
                UrlImagen: NormalizarUrlImagen(Url, imagen) ?? string.Empty,
                Descripcion: HtmlEntity.DeEntitize(descripcionRecortada ?? string.Empty),
                Fecha: fecha,
                Url: Url,
                Categoria: categoriaLimpia
                );

            await _db.Crear(noticia);

            await _db.SaveAll();
        }

        private static bool EsDominioPermitido(Uri uri)
        {
            if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            {
                return false;
            }

            var host = uri.IdnHost.TrimEnd('.');
            return host.Equals(DominioPermitido, StringComparison.OrdinalIgnoreCase)
                || host.EndsWith($".{DominioPermitido}", StringComparison.OrdinalIgnoreCase);
        }

        private static string? ObtenerContenidoMeta(HtmlDocument doc, string valorBusqueda, string atributo = "property")
        {
            var node = doc.DocumentNode.SelectSingleNode($"//meta[@{atributo}='{valorBusqueda}']");
            return node?.GetAttributeValue("content", null)?.Trim();
        }

        private static string? ObtenerTextoPorClase(HtmlDocument doc, string nombreClase)
        {
            // XPath para encontrar el primer nodo cuyo atributo class contenga 'subsection'
            var node = doc.DocumentNode.SelectSingleNode($"//*[contains(concat(' ', normalize-space(@class), ' '), ' {nombreClase} ')]");
            return node?.InnerText?.Trim();
        }

        private static string? NormalizarUrlImagen(string pageUrl, string? imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl)) return null;

            if (Uri.TryCreate(new Uri(pageUrl), imageUrl, out var absoluteUri))
            {
                return absoluteUri.ToString();
            }

            return imageUrl;
        }

        private static string LimitarTexto(string texto, int maxCaracteres)
        {
            if (string.IsNullOrWhiteSpace(texto)) return string.Empty;

            texto = texto.Trim();

            if (texto.Length <= maxCaracteres) return texto;

            // Recorta a maxCaracteres - 3 para dejar espacio a los puntos suspensivos "..."
            var recortado = texto.Substring(0, maxCaracteres - 3);

            // Evita cortar una palabra por la mitad buscando el último espacio
            var ultimoEspacio = recortado.LastIndexOf(' ');
            if (ultimoEspacio > 0)
            {
                recortado = recortado.Substring(0, ultimoEspacio);
            }

            return $"{recortado}...";
        }

        private static DateTime ExtraerFechaPublicacion(HtmlDocument doc)
        {
            // Búsqueda en etiquetas estándar de portales de noticias
            var fechaStr = ObtenerContenidoMeta(doc, "article:published_time")
                        ?? ObtenerContenidoMeta(doc, "og:updated_time")
                        ?? ObtenerContenidoMeta(doc, "publication_date", "name")
                        ?? ObtenerContenidoMeta(doc, "date", "name")
                        ?? ObtenerContenidoMeta(doc, "DC.date.issued", "name")
                        // En caso de que usen la etiqueta <time datetime="..."> de HTML5
                        ?? doc.DocumentNode.SelectSingleNode("//time")?.GetAttributeValue("datetime", null);

            if (!string.IsNullOrWhiteSpace(fechaStr))
            {
                // Intentar parsear el formato estándar ISO 8601 que usan las webs (ej: 2026-09-22T10:00:00Z)
                if (DateTime.TryParse(fechaStr, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var fechaParseada))
                {
                    return fechaParseada;
                }
            }

            // Fallback: Si no tiene metadata de fecha, asignar la fecha/hora actual en UTC
            return DateTime.UtcNow;
        }
    }
}
