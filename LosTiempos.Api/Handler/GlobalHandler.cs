using LosTiempos.Application.Exceptions;
using LosTiempos.Application.Exceptions.DbExceptions;
using LosTiempos.Application.Exceptions.NoticiaExceptions;
using LosTiempos.Application.Exceptions.ReelExceptions;
using LosTiempos.Application.Exceptions.StreamYtEceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System;
using System.Net;

namespace LosTiempos.Api.Handler
{
    public class GlobalHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalHandler> _logger;

        public GlobalHandler(ILogger<GlobalHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            if(exception is DbUpdateException dbex)
            {
                var p = FindPostgresException(dbex);

                if (p is not null)
                {
                    exception = p.SqlState switch
                    {
                        "23505" => new UniqueConstraintException(ResolverUnico(p.ConstraintName)),
                        "23503" => new ForeignKeyException(ResolverFK(p.ConstraintName, p.MessageText)),
                        _ => exception
                    };
                }
            }

            var (statuscode, message) = GetExceptionsDetails(exception);

            _logger.LogError(exception, exception.Message);

            httpContext.Response.StatusCode = (int)statuscode;

            await httpContext.Response.WriteAsJsonAsync(new { message = message }, cancellationToken);

            return true;
        }

        private (HttpStatusCode, string message) GetExceptionsDetails(Exception es)
        {
            return es switch
            {
                //Identity exceptions
                InvalidOperationException inv => (HttpStatusCode.BadRequest, inv.Message),
                EntidadNotFoundException => (HttpStatusCode.NotFound, es.Message),
                DominioNoticiaNoValidoException => (HttpStatusCode.BadRequest, es.Message),
                DbUpdateException dbUpdate => (HttpStatusCode.InternalServerError, ResolverDbUpdate(dbUpdate)),
                UniqueConstraintException => (HttpStatusCode.Conflict, es.Message),

                //reel exceptions
                InvalidTiktokUrlException => (HttpStatusCode.BadRequest, es.Message),
                TiktokOEmbedException => (HttpStatusCode.BadGateway, es.Message),
                ReelNotFoundException => (HttpStatusCode.NotFound, es.Message),

                ///Stream
                StreamActivoNoExits => (HttpStatusCode.NotFound, es.Message),
                StreamNotFound => (HttpStatusCode.NotFound, es.Message),

                //noticias
                // === Excepciones de Scraping / HttpClient ===
                HttpRequestException httpEx => (
                    httpEx.StatusCode.HasValue ? httpEx.StatusCode.Value : HttpStatusCode.BadGateway,
                    httpEx.StatusCode switch
                    {
                        HttpStatusCode.NotFound => "El enlace o noticia proporcionada no existe o no fue encontrada.",
                        HttpStatusCode.Forbidden => "El sitio web bloqueó la solicitud de extracción.",
                        HttpStatusCode.Unauthorized => "El sitio web requiere autenticación para ver el contenido.",
                        _ => $"Error al intentar obtener la página web: {httpEx.Message}"
                    }
                ),
                TaskCanceledException or TimeoutException => (
                    HttpStatusCode.RequestTimeout,
                    "El sitio web tardó demasiado en responder. Intente de nuevo."
                ),
                UriFormatException => (
                    HttpStatusCode.BadRequest,
                    "El formato de la URL proporcionada no es válido."
                ),

                _ => (HttpStatusCode.InternalServerError, $"Ocurrio un error. {es.Message}")
            };
        }

        private static PostgresException? FindPostgresException(Exception ex)
        {
            var current = ex as Exception;

            while (current != null)
            {
                if (current is PostgresException pg)
                {
                    return pg;
                }

                current = current.InnerException;
            }

            return null;
        }
        
        private string ResolverDbUpdate(DbUpdateException ex)
        {
            var pd = FindPostgresException(ex);

            if (pd is not null)
            {
                return pd.SqlState switch
                {
                    "23502" => "Faltan datos obligatorios para guardar el registro.",
                    "22001" => "Uno de los campos supera la longitud máxima permitida.",
                    "42703" => "La base de datos no está actualizada. Ejecute las migraciones pendientes.",
                    _ => $"Error al guardar en base de datos: {pd.MessageText}"
                };
            }

            if (ex.InnerException is not null)
                return $"Error al guardar: {ex.InnerException.Message}";

            return $"Ocurrio un error inesperado. {ex.Message}";
        }

        private string ResolverFK(string? message, string? messageText)
        {
            bool EsInsercion = (messageText?.Contains("insert or update") ?? false)
                            || (messageText?.Contains("insertar o actualizar") ?? false)
                            || (messageText?.Contains("inserción") ?? false);

            return EsInsercion ? ResolverFK_Insercion(message)
                                : ResolverFK_Eliminacion(message);
        }

        private string ResolverUnico(string? message)
        {
            return message switch
            {
                "uniqueEmailUser" => "Email ya esta en uso ",
                "IX_Streams_broadcastId" or "AK_Streams_broadcastId" => "El identificador de transmisi�n ya est� registrado.",
                _ => "Ya existe un registro con esos datos."
            };
        }

        private string ResolverFK_Eliminacion(string? message)
        {
            return message switch
            {
                _ => "El registro pertenece a otro y no puede eliminarse."
            };
        }

        private string ResolverFK_Insercion(string? message)
        {
            return message switch
            {
                "fx_user_chats" => "Chat de usuario no se pudo conectar",
                "fx_stream_chats" => "Chat de stream no se pudo conectar",
                _ => "El registro relacionado no existe."
            };
        }

        
    }
}
