# Consulte https://aka.ms/customizecontainer para aprender a personalizar su contenedor de depuración y cómo Visual Studio usa este Dockerfile para compilar sus imágenes para una depuración más rápida.

# Esta fase se usa cuando se ejecuta desde VS en modo rápido (valor predeterminado para la configuración de depuración)
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

# Necesario detrás de nginx: respeta X-Forwarded-Proto/Host para que Request.Scheme sea https
# (sin esto, el login falla: /api/auth/exchange llama a http://.../connect/token y nginx responde 301)
ENV ASPNETCORE_FORWARDEDHEADERS_ENABLED=true


# Esta fase se usa para compilar el proyecto de servicio
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["LosTiempos.Api/LosTiempos.Api.csproj", "LosTiempos.Api/"]
COPY ["LosTiempos.Domain/LosTiempos.Domain.csproj", "LosTiempos.Domain/"]
COPY ["LosTiempos.Infrastructure/LosTiempos.Infrastructure.csproj", "LosTiempos.Infrastructure/"]
COPY ["LosTiempos.Application/LosTiempos.Application.csproj", "LosTiempos.Application/"]
RUN dotnet restore "./LosTiempos.Api/LosTiempos.Api.csproj"
COPY . .
WORKDIR "/src/LosTiempos.Api"
RUN dotnet build "./LosTiempos.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

# Esta fase se usa para publicar el proyecto de servicio que se copiará en la fase final.
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./LosTiempos.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# Esta fase se usa en producción o cuando se ejecuta desde VS en modo normal (valor predeterminado cuando no se usa la configuración de depuración)
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "LosTiempos.Api.dll"]