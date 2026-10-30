using LosTiempos.Domain.TiposDatos;

namespace LosTiempos.Api.Middleware
{
    public class AccessTokenCookieMiddleware(RequestDelegate next)
    {
        public async Task InvokeAsync(HttpContext context)
        {
            if (!context.Request.Headers.ContainsKey("Authorization") &&
                context.Request.Cookies.TryGetValue(EnumCookies.accessToken , out var token) &&
                !string.IsNullOrEmpty(token))
            {
                context.Request.Headers.Authorization = $"Bearer {token}";
            }

            await next(context);
        }
    }
}
