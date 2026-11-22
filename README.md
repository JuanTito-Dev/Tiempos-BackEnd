# Los Tiempos — Backend API

API REST + tiempo real para la plataforma **Los Tiempos**: noticias, reels de TikTok, transmisiones en vivo de YouTube con chat moderado, y autenticación propia (OpenIddict) con inicio de sesión local, Google y Facebook.

> **Stack:** .NET 9 · ASP.NET Core · Entity Framework Core 9 · PostgreSQL (Supabase) · ASP.NET Identity · OpenIddict 7 · SignalR · Quartz.NET · YouTube Data API v3 · Scalar (OpenAPI) · Docker

---

## Tabla de contenidos

1. [Arquitectura](#1-arquitectura)
2. [Requisitos previos](#2-requisitos-previos)
3. [Configuración: qué claves necesitas](#3-configuración-qué-claves-necesitas)
4. [Cómo obtener cada clave](#4-cómo-obtener-cada-clave)
   - 4.1 [Base de datos PostgreSQL (Supabase o local)](#41-base-de-datos-postgresql)
   - 4.2 [Google Cloud: proyecto y pantalla de consentimiento](#42-google-cloud-proyecto-y-pantalla-de-consentimiento)
   - 4.3 [Login con Google](#43-login-con-google-authenticationgoogle)
   - 4.4 [YouTube Live: Client ID, Secret y Refresh Token](#44-youtube-live-youtubekeys)
   - 4.5 [Login con Facebook](#45-login-con-facebook-authenticationfacebook)
   - 4.6 [Frontend y CORS](#46-frontend-y-cors)
5. [Dónde guardar las claves](#5-dónde-guardar-las-claves)
   - 5.3 [Configuración del comportamiento (Identity, cookies, OpenIddict, seed, chat…)](#53-configuración-del-comportamiento)
6. [Base de datos: migraciones y `database update`](#6-base-de-datos-migraciones-y-database-update)
7. [Ejecutar en local (sin Docker)](#7-ejecutar-en-local-sin-docker)
8. [Ejecutar con Docker](#8-ejecutar-con-docker)
9. [Datos iniciales (seed)](#9-datos-iniciales-seed)
10. [Endpoints principales](#10-endpoints-principales)
11. [Solución de problemas](#11-solución-de-problemas)
12. [Seguridad](#12-seguridad)

---

## 1. Arquitectura

El proyecto sigue una arquitectura por capas (Clean Architecture):

```
Tiempos-BackEnd/
├── LosTiempos.Api.sln
├── LosTiempos.Api/              # Capa de presentación (proyecto de inicio)
│   ├── Controllers/             # Endpoints REST
│   ├── Hubs/                    # SignalR: ChatHub (/hubs/chat) y LiveHub (/hubs/live)
│   ├── Pages/Account/Login      # Página Razor de login (local, Google, Facebook)
│   ├── OpenIddict/Workers/      # Seed: cliente OAuth, roles y usuario admin
│   ├── Middleware/              # Lee el access token desde cookie
│   ├── Services/                # Estadísticas de conexiones en vivo
│   ├── docs/                    # Guías de integración para el frontend
│   ├── appsettings.json
│   └── Dockerfile
├── LosTiempos.Application/      # DTOs, interfaces de repositorios/servicios, excepciones
├── LosTiempos.Domain/           # Entidades (Usuario, Noticia, Reel, StreamYt, MessageChat), enums, settings
└── LosTiempos.Infrastructure/   # EF Core (AppDbContext, Migrations), repositorios, servicios (YouTube, TikTok, chat)
```

Dependencias: `Api → Infrastructure → Application → Domain`.

**Funcionalidades:**

| Módulo | Descripción |
|---|---|
| Autenticación | Servidor OAuth 2.0 / OpenID Connect con OpenIddict (Authorization Code + PKCE + Refresh Token). Login local, Google y Facebook. Tokens en cookies HttpOnly. |
| Noticias | CRUD de noticias con categorías. |
| Reels | Registro de videos de TikTok a partir de su URL (usa el oEmbed público de TikTok, **no necesita clave**). |
| Streaming | Crea, lista y finaliza transmisiones en vivo en el canal de YouTube mediante YouTube Data API v3. |
| Chat en vivo | SignalR con filtro de malas palabras, rate-limit, bloqueo de usuarios y persistencia en segundo plano. |
| Panel admin en vivo | Métricas de conexiones en tiempo real por SignalR (solo `Admin`). |
| Mantenimiento | Quartz.NET limpia tokens vencidos de OpenIddict todos los días a las 02:00 (hora Bolivia). |

---

## 2. Requisitos previos

| Herramienta | Versión | Para qué |
|---|---|---|
| [.NET SDK](https://dotnet.microsoft.com/download/dotnet/9.0) | 9.0 | Compilar, ejecutar y migrar |
| [dotnet-ef](https://learn.microsoft.com/ef/core/cli/dotnet) | 9.x | Aplicar migraciones |
| [Docker Desktop](https://www.docker.com/products/docker-desktop/) | Reciente | Ejecutar en contenedor (opcional) |
| PostgreSQL | 14+ | Base de datos (Supabase o local) |
| Cuenta de Google | — | Login con Google y YouTube Live |
| Cuenta de Meta for Developers | — | Login con Facebook |
| Un canal de YouTube con transmisiones en vivo habilitadas | — | Módulo de streaming |

Instalar la herramienta de EF Core:

```bash
dotnet tool install --global dotnet-ef --version 9.*
# si ya está instalada:
dotnet tool update --global dotnet-ef --version 9.*
```

---

## 3. Configuración: qué claves necesitas

Toda la configuración se lee de `LosTiempos.Api/appsettings.json` (o de user-secrets / variables de entorno, ver [sección 5](#5-dónde-guardar-las-claves)). El archivo acepta comentarios `//` y **cada opción está explicada dentro del propio archivo**.

Esta sección muestra las **claves y credenciales** que debes conseguir. Las opciones de comportamiento (reglas de contraseña, cookies, duración de tokens, chat, etc.) se explican en la [sección 5.3](#53-configuración-del-comportamiento).

Claves con valores de ejemplo:

```json
{
  "ConnectionStrings": {
    "DataBaseConnection": "Host=TU_HOST;Port=5432;Database=postgres;Username=TU_USUARIO;Password=TU_PASSWORD;SSL Mode=Require;Trust Server Certificate=true"
  },
  "Cors": {
    "Origin": [
      "http://localhost:8081",
      "https://tu-frontend.vercel.app"
    ]
  },
  "YouTubeKeys": {
    "Id_Client": "XXXXXXXX.apps.googleusercontent.com",
    "Secret_Client": "GOCSPX-XXXXXXXX",
    "RefreshToken": "1//XXXXXXXX",
    "ApllicationName": "Live-Streaming-Tiempos"
  },
  "OpenIddict": {
    "Clients": [
      {
        "ClientId": "react-client",
        "DisplayName": "React SPA - Los Tiempos",
        "RedirectUris": [ "https://tu-frontend.vercel.app/auth/callback" ],
        "PostLogoutRedirectUris": [ "https://tu-frontend.vercel.app/" ],
        "Scopes": [ "email", "profile", "users:read", "users:write" ]
      }
    ]
  },
  "Seed": {
    "Admin": {
      "Enabled": true,
      "Nombre": "Admin",
      "Apellido": "Tiempos",
      "NombreUsuario": "admin",
      "Email": "admin@tu-dominio.com",
      "Password": "UnaContraseñaSegura#2026"
    }
  },
  "Authentication": {
    "Google": {
      "ClientId": "XXXXXXXX.apps.googleusercontent.com",
      "ClientSecret": "GOCSPX-XXXXXXXX"
    },
    "Facebook": {
      "AppId": "000000000000000",
      "AppSecret": "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx"
    }
  },
  "AllowedHosts": "*"
}
```

| Clave | Obligatoria | Qué es | Cómo obtenerla |
|---|---|---|---|
| `ConnectionStrings:DataBaseConnection` | ✅ | Cadena de conexión a PostgreSQL | [4.1](#41-base-de-datos-postgresql) |
| `OpenIddict:Clients` | ✅ | Frontends autorizados a iniciar sesión y sus URLs de retorno | [4.6](#46-frontend-y-cors) |
| `Seed:Admin` | ✅ (la primera vez) | Credenciales del primer administrador | [5.3.4](#534-seed--datos-iniciales) |
| `Cors:Origin` | ✅ | Orígenes autorizados a llamar a la API con cookies | [4.6](#46-frontend-y-cors) |
| `Authentication:Google:ClientId` / `ClientSecret` | Para login con Google | Credenciales OAuth de Google | [4.3](#43-login-con-google-authenticationgoogle) |
| `Authentication:Facebook:AppId` / `AppSecret` | Para login con Facebook | Credenciales de la app de Meta | [4.5](#45-login-con-facebook-authenticationfacebook) |
| `YouTubeKeys:Id_Client` / `Secret_Client` | Para streaming | Credenciales OAuth de Google con acceso a YouTube | [4.4](#44-youtube-live-youtubekeys) |
| `YouTubeKeys:RefreshToken` | Para streaming | Token de larga duración del canal de YouTube | [4.4](#44-youtube-live-youtubekeys) |
| `YouTubeKeys:ApllicationName` | Para streaming | Nombre libre que se envía a la API de YouTube | Cualquier texto |

> ℹ️ La clave `YouTubeKeys:AccesToken` que puede aparecer en versiones antiguas del `appsettings.json` **no se usa**: el access token se genera automáticamente a partir del Refresh Token. Puedes eliminarla.

> ⚠️ Los nombres `Id_Client`, `Secret_Client` y `ApllicationName` se escriben **exactamente así** (con esa ortografía), porque así están definidos en `YouTubeSettings.cs`.

---

## 4. Cómo obtener cada clave

### 4.1 Base de datos PostgreSQL

#### Opción A — Supabase (la que usa el proyecto en producción)

1. Crea una cuenta en <https://supabase.com> y pulsa **New project**.
2. Elige nombre, región y **guarda la contraseña de la base de datos** (no se vuelve a mostrar; si la pierdes, se puede restablecer en *Project Settings → Database*).
3. Cuando el proyecto esté listo, pulsa el botón **Connect** (arriba en el panel del proyecto).
4. Elige **Session pooler** (recomendado: funciona con IPv4 y con las migraciones de EF Core). Verás algo como:

   ```
   postgresql://postgres.abcdefghijk:[YOUR-PASSWORD]@aws-0-us-east-1.pooler.supabase.com:5432/postgres
   ```

5. Conviértela al formato de Npgsql que usa la API:

   ```
   Host=aws-0-us-east-1.pooler.supabase.com;Port=5432;Database=postgres;Username=postgres.abcdefghijk;Password=TU_PASSWORD;SSL Mode=Require;Trust Server Certificate=true
   ```

   | Parte de la URL | Va en |
   |---|---|
   | `postgres.abcdefghijk` (antes de `:`) | `Username` |
   | `[YOUR-PASSWORD]` | `Password` |
   | `aws-0-...pooler.supabase.com` | `Host` |
   | `5432` | `Port` |
   | `/postgres` | `Database` |

> 💡 Evita el *Transaction pooler* (puerto `6543`) para las migraciones: no soporta bien las sentencias preparadas que usa EF Core.

#### Opción B — PostgreSQL local con Docker

```bash
docker run -d --name lostiempos-db \
  -e POSTGRES_PASSWORD=postgres \
  -e POSTGRES_DB=lostiempos \
  -p 5432:5432 \
  postgres:16
```

Cadena de conexión:

```
Host=localhost;Port=5432;Database=lostiempos;Username=postgres;Password=postgres
```

---

### 4.2 Google Cloud: proyecto y pantalla de consentimiento

Tanto el **login con Google** como **YouTube Live** usan Google Cloud. Puedes usar un mismo proyecto para ambos.

1. Entra a <https://console.cloud.google.com> y crea un proyecto (selector de proyectos → **New project**).
2. Ve a **APIs & Services → OAuth consent screen** (en la consola nueva aparece como **Google Auth Platform**).
3. Configura:
   - **App name**, correo de soporte y correo del desarrollador.
   - **Audience / User type:** `External`.
   - **Scopes (Data access):** agrega `.../auth/userinfo.email`, `.../auth/userinfo.profile`, `openid` y, si usarás streaming, `https://www.googleapis.com/auth/youtube`.
   - **Test users:** mientras la app esté en modo *Testing*, agrega aquí la cuenta de Google dueña del canal y las cuentas con las que probarás el login.
4. **Publica la app** (*Publishing status → Publish app / In production*) antes de generar el Refresh Token de YouTube. Ver advertencia en [4.4](#44-youtube-live-youtubekeys).

---

### 4.3 Login con Google (`Authentication:Google`)

1. En Google Cloud ve a **APIs & Services → Credentials → Create credentials → OAuth client ID**.
2. **Application type:** `Web application`. Nombre: p. ej. `LosTiempos Login`.
3. **Authorized redirect URIs** — agrega la URL de tu API seguida de `/signin-google`:

   ```
   https://localhost:7211/signin-google          # desarrollo local (perfil https)
   https://TU-API-EN-PRODUCCION/signin-google     # producción
   ```

   > La ruta `/signin-google` está fijada en `Program.cs` (`CallbackPath`). Debe coincidir **exactamente** (protocolo, dominio, puerto y ruta).

4. Pulsa **Create**. Copia:
   - **Client ID** → `Authentication:Google:ClientId`
   - **Client secret** → `Authentication:Google:ClientSecret`

---

### 4.4 YouTube Live (`YouTubeKeys`)

La API crea transmisiones en **un canal de YouTube fijo** (el del cliente). Para eso necesita un **Refresh Token** de la cuenta dueña del canal.

#### Paso 1 — Habilitar la API y el canal

1. En Google Cloud: **APIs & Services → Library → YouTube Data API v3 → Enable**.
2. Con la cuenta dueña del canal, entra a <https://studio.youtube.com> → **Crear → Transmitir en vivo**. La primera vez YouTube pide verificar el canal (teléfono) y **puede tardar hasta 24 horas** en habilitar las transmisiones. Sin esto, la API responde `liveStreamingNotEnabled`.

#### Paso 2 — Crear el OAuth Client para YouTube

1. **APIs & Services → Credentials → Create credentials → OAuth client ID → Web application**. Nombre: p. ej. `LosTiempos YouTube`.
2. En **Authorized redirect URIs** agrega:

   ```
   https://developers.google.com/oauthplayground
   ```

3. Crea y copia:
   - **Client ID** → `YouTubeKeys:Id_Client`
   - **Client secret** → `YouTubeKeys:Secret_Client`

> Puedes reutilizar el mismo cliente del login con Google; basta con añadir también esta redirect URI. Tenerlos separados es más ordenado.

#### Paso 3 — Generar el Refresh Token con OAuth Playground

1. Abre <https://developers.google.com/oauthplayground>.
2. Haz clic en el **engranaje ⚙️** (arriba a la derecha):
   - Marca **Use your own OAuth credentials**.
   - Pega tu **OAuth Client ID** y **OAuth Client secret** del paso 2.
   - Deja *Access type* en `Offline`.
3. En el panel izquierdo, en el cuadro **Input your own scopes**, escribe:

   ```
   https://www.googleapis.com/auth/youtube
   ```

   y pulsa **Authorize APIs**.
4. Inicia sesión con la **cuenta dueña del canal de YouTube** (si tiene varios canales / cuenta de marca, elige el canal correcto) y acepta los permisos. Si sale “Google no verificó esta app”, pulsa *Configuración avanzada → Ir a (nombre de la app)*.
5. En el **Step 2**, pulsa **Exchange authorization code for tokens**.
6. Copia el valor **Refresh token** (empieza con `1//`) → `YouTubeKeys:RefreshToken`.

> ⚠️ **Muy importante:** si la pantalla de consentimiento está en modo **Testing**, Google **invalida el Refresh Token a los 7 días** y el streaming dejará de funcionar con error `invalid_grant`. Publica la app (*In production*) **antes** de generar el token. Para uso con tu propio canal no hace falta pasar la verificación de Google.
>
> El token también se invalida si cambias la contraseña de la cuenta, revocas el acceso en <https://myaccount.google.com/permissions> o regeneras el Client Secret. En ese caso repite el paso 3.

---

### 4.5 Login con Facebook (`Authentication:Facebook`)

1. Entra a <https://developers.facebook.com> con tu cuenta de Facebook y regístrate como desarrollador si aún no lo eres.
2. **My Apps → Create App**.
   - Caso de uso: **Authenticate and request data from users with Facebook Login** (Autenticar y solicitar datos a usuarios con el inicio de sesión con Facebook).
   - Ponle nombre y correo de contacto.
3. En el panel de la app, ve a **Use cases → Facebook Login → Customize / Settings**:
   - En **Permissions** asegúrate de que `email` y `public_profile` estén agregados.
   - En **Valid OAuth Redirect URIs** agrega:

     ```
     https://TU-API-EN-PRODUCCION/signin-facebook
     ```

     > En modo desarrollo Facebook acepta automáticamente redirecciones a `localhost`, así que `https://localhost:7211/signin-facebook` funciona sin registrarla. Facebook **exige HTTPS** en producción.
4. Ve a **App settings → Basic** y copia:
   - **App ID** → `Authentication:Facebook:AppId`
   - **App Secret** (pulsa *Show*) → `Authentication:Facebook:AppSecret`
5. Mientras la app esté en modo **Development**, solo pueden iniciar sesión los usuarios con rol en la app (*App roles → Roles*). Para abrirlo al público:
   - Completa en *Basic* la **Privacy Policy URL**, **categoría** e **ícono**.
   - Cambia el interruptor **App Mode** a **Live**.

---

### 4.6 Frontend y CORS

- **`OpenIddict:Clients`**: lista de frontends que pueden iniciar sesión. Para cada uno indica:
  - `ClientId`: el `client_id` que envía el frontend (actualmente `react-client`).
  - `RedirectUris`: a dónde vuelve el usuario tras el login. El frontend usa `{URL-del-frontend}/auth/callback`.
  - `PostLogoutRedirectUris`: a dónde vuelve tras cerrar sesión.
  - Puedes poner varias URLs, por ejemplo la local y la de producción:

    ```jsonc
    "RedirectUris": [
      "http://localhost:8081/auth/callback",
      "https://tu-frontend.vercel.app/auth/callback"
    ]
    ```

  Los clientes se **crean o actualizan automáticamente en cada arranque**: basta con cambiar el JSON y reiniciar la API.
- **`Cors:Origin`**: lista de orígenes (frontend local y de producción) autorizados a llamar a la API con cookies. Sin `/` al final.

> ℹ️ La antigua clave `Frontend:BaseUrl` ya no se usa; fue reemplazada por `OpenIddict:Clients`.

---

## 5. Dónde guardar las claves

**No subas claves reales a Git.** Elige una de estas opciones (tienen prioridad sobre `appsettings.json`):

### Opción A — User Secrets (desarrollo local, recomendado)

El proyecto ya tiene un `UserSecretsId`. Desde la raíz del repositorio:

```bash
cd LosTiempos.Api

dotnet user-secrets set "ConnectionStrings:DataBaseConnection" "Host=...;Port=5432;Database=postgres;Username=...;Password=...;SSL Mode=Require;Trust Server Certificate=true"
dotnet user-secrets set "Seed:Admin:Email" "admin@tu-dominio.com"
dotnet user-secrets set "Seed:Admin:Password" "UnaContraseñaSegura#2026"
dotnet user-secrets set "Authentication:Google:ClientId" "XXXX.apps.googleusercontent.com"
dotnet user-secrets set "Authentication:Google:ClientSecret" "GOCSPX-XXXX"
dotnet user-secrets set "Authentication:Facebook:AppId" "000000000000000"
dotnet user-secrets set "Authentication:Facebook:AppSecret" "xxxxxxxx"
dotnet user-secrets set "YouTubeKeys:Id_Client" "XXXX.apps.googleusercontent.com"
dotnet user-secrets set "YouTubeKeys:Secret_Client" "GOCSPX-XXXX"
dotnet user-secrets set "YouTubeKeys:RefreshToken" "1//XXXX"
dotnet user-secrets set "YouTubeKeys:ApllicationName" "Live-Streaming-Tiempos"

dotnet user-secrets list   # para verificar
```

En Visual Studio también puedes hacer clic derecho en `LosTiempos.Api` → **Manage User Secrets** y pegar el JSON de la [sección 3](#3-configuración-qué-claves-necesitas).

> User Secrets solo se cargan en entorno `Development`. No funcionan dentro de Docker ni en producción.

### Opción B — Variables de entorno (Docker / producción)

ASP.NET Core traduce `:` por **doble guion bajo** `__`. Los arreglos usan índices (`__0`, `__1`…).

| Clave en JSON | Variable de entorno |
|---|---|
| `ConnectionStrings:DataBaseConnection` | `ConnectionStrings__DataBaseConnection` |
| `OpenIddict:Clients[0]:RedirectUris[0]` | `OpenIddict__Clients__0__RedirectUris__0` |
| `Seed:Admin:Email` | `Seed__Admin__Email` |
| `Seed:Admin:Password` | `Seed__Admin__Password` |
| `Identity:Password:RequiredLength` | `Identity__Password__RequiredLength` |
| `Cookies:AccessToken:HttpOnly` | `Cookies__AccessToken__HttpOnly` |
| `Cors:Origin[0]` | `Cors__Origin__0` |
| `Authentication:Google:ClientId` | `Authentication__Google__ClientId` |
| `Authentication:Google:ClientSecret` | `Authentication__Google__ClientSecret` |
| `Authentication:Facebook:AppId` | `Authentication__Facebook__AppId` |
| `Authentication:Facebook:AppSecret` | `Authentication__Facebook__AppSecret` |
| `YouTubeKeys:Id_Client` | `YouTubeKeys__Id_Client` |
| `YouTubeKeys:Secret_Client` | `YouTubeKeys__Secret_Client` |
| `YouTubeKeys:RefreshToken` | `YouTubeKeys__RefreshToken` |
| `YouTubeKeys:ApllicationName` | `YouTubeKeys__ApllicationName` |

Plantilla de archivo `.env` (créalo en la raíz del repo; ya está ignorado por `.dockerignore`, agrégalo también a `.gitignore`):

```dotenv
ASPNETCORE_ENVIRONMENT=Production
ConnectionStrings__DataBaseConnection=Host=...;Port=5432;Database=postgres;Username=...;Password=...;SSL Mode=Require;Trust Server Certificate=true
OpenIddict__Clients__0__ClientId=react-client
OpenIddict__Clients__0__RedirectUris__0=https://tu-frontend.vercel.app/auth/callback
OpenIddict__Clients__0__PostLogoutRedirectUris__0=https://tu-frontend.vercel.app/
Seed__Admin__Email=admin@tu-dominio.com
Seed__Admin__Password=UnaContraseñaSegura#2026
Cors__Origin__0=http://localhost:8081
Cors__Origin__1=https://tu-frontend.vercel.app
Authentication__Google__ClientId=XXXX.apps.googleusercontent.com
Authentication__Google__ClientSecret=GOCSPX-XXXX
Authentication__Facebook__AppId=000000000000000
Authentication__Facebook__AppSecret=xxxxxxxx
YouTubeKeys__Id_Client=XXXX.apps.googleusercontent.com
YouTubeKeys__Secret_Client=GOCSPX-XXXX
YouTubeKeys__RefreshToken=1//XXXX
YouTubeKeys__ApllicationName=Live-Streaming-Tiempos
```

---

### 5.3 Configuración del comportamiento

Además de las claves, `appsettings.json` controla cómo se comporta la API. **Todas estas opciones tienen un valor por defecto**: si borras una clave, se usa el valor de la columna "Defecto". Cada opción está comentada dentro del archivo.

#### 5.3.1 `Identity` — contraseñas, usuarios y bloqueo

```jsonc
"Identity": {
  "Password": {
    "RequiredLength": 5,
    "RequiredUniqueChars": 1,
    "RequireDigit": false,
    "RequireLowercase": false,
    "RequireUppercase": false,
    "RequireNonAlphanumeric": false
  },
  "User": {
    "RequireUniqueEmail": true,
    "AllowedUserNameCharacters": "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+"
  },
  "SignIn": { "RequireConfirmedEmail": false },
  "Lockout": { "Enabled": false, "MaxFailedAccessAttempts": 5, "DurationMinutes": 5 }
}
```

| Opción | Defecto | Qué hace |
|---|---|---|
| `Password:RequiredLength` | `5` | Cantidad mínima de caracteres de la contraseña. |
| `Password:RequiredUniqueChars` | `1` | Cantidad mínima de caracteres **distintos** (`"aaaaa"` tiene 1). |
| `Password:RequireDigit` | `false` | Exige al menos un número. |
| `Password:RequireLowercase` | `false` | Exige al menos una minúscula. |
| `Password:RequireUppercase` | `false` | Exige al menos una mayúscula. |
| `Password:RequireNonAlphanumeric` | `false` | Exige al menos un símbolo (`# @ ! $`…). |
| `User:RequireUniqueEmail` | `true` | No permite dos cuentas con el mismo correo. |
| `User:AllowedUserNameCharacters` | letras, números y `-._@+` | Caracteres permitidos en el nombre de usuario. `""` = cualquiera. |
| `SignIn:RequireConfirmedEmail` | `false` | Exige correo confirmado. **Déjalo en `false`**: aún no hay flujo de confirmación de correo. |
| `Lockout:Enabled` | `false` | Bloquea la cuenta temporalmente tras varios intentos fallidos de contraseña. |
| `Lockout:MaxFailedAccessAttempts` | `5` | Intentos fallidos permitidos antes del bloqueo. |
| `Lockout:DurationMinutes` | `5` | Minutos que dura el bloqueo. |

> **Recomendación para producción:** `RequiredLength` 8 o más y `RequireDigit`, `RequireLowercase`, `RequireUppercase` en `true`, con `Lockout:Enabled` en `true`.
>
> Las reglas nuevas se aplican al **registrar** usuarios o **cambiar** la contraseña. Las contraseñas existentes siguen funcionando.

#### 5.3.2 `Cookies` — cookies de autenticación

Hay cuatro cookies y cada una tiene las mismas opciones:

| Cookie | Para qué sirve |
|---|---|
| `AccessToken` | Guarda el access token que usa el frontend para llamar a la API. |
| `RefreshToken` | Guarda el refresh token para renovar la sesión (`/api/auth/refresh`). |
| `Login` | Sesión de la página de login de la API (`/Account/Login`). |
| `External` | Cookie temporal durante el login con Google o Facebook. |

| Opción | Defecto | Qué hace |
|---|---|---|
| `HttpOnly` | `true` | `true` = JavaScript **no** puede leer la cookie (protege contra XSS). `false` = el frontend puede leerla con `document.cookie`. |
| `Secure` | `true` | `true` = la cookie solo viaja por HTTPS. |
| `SameSite` | `None` (`Lax` en External) | `None` = se envía aunque el frontend esté en otro dominio (necesario si frontend y API están en dominios distintos). `Lax` / `Strict` = más restrictivo. |
| `Path` | `/` (`/api/auth` en RefreshToken) | Ruta de la API a la que se envía la cookie. |
| `Domain` | `""` | Dominio de la cookie. Vacío = el dominio de la API. Ej.: `.midominio.com` para compartirla entre subdominios. |
| `ExpirationDays` | `14` (solo `Login`) | Días que dura la sesión en la página de login. |

> ⚠️ Los navegadores **rechazan** una cookie con `SameSite: "None"` si `Secure` es `false`. Si desactivas `Secure` (por ejemplo, para pruebas por HTTP), cambia `SameSite` a `Lax`.
>
> La duración de las cookies `AccessToken` y `RefreshToken` se toma de `OpenIddict` (abajo), para que la cookie y el token venzan al mismo tiempo.

#### 5.3.3 `OpenIddict` — tokens y clientes

| Opción | Defecto | Qué hace |
|---|---|---|
| `AccessTokenLifetimeMinutes` | `60` | Duración del access token (y de su cookie). |
| `RefreshTokenLifetimeDays` | `14` | Duración del refresh token (y de su cookie). Pasado este tiempo sin usar la app, el usuario debe volver a iniciar sesión. |
| `AuthorizationCodeLifetimeMinutes` | `5` | Tiempo que tiene el frontend para canjear el código de login. |
| `RequireHttps` | `true` | `true` = el login solo acepta HTTPS (producción). `false` = también acepta HTTP; úsalo **solo en pruebas**, por ejemplo en un servidor sin dominio o detrás de un proxy que reenvía por HTTP. Si el login falla con `ID2083`, ponlo en `false`. |
| `Clients` | — | Frontends autorizados (ver [4.6](#46-frontend-y-cors)). Se crean o actualizan en cada arranque. |

Campos de cada cliente:

| Campo | Qué es |
|---|---|
| `ClientId` | Identificador que envía el frontend como `client_id`. |
| `DisplayName` | Nombre descriptivo. |
| `RedirectUris` | URLs a las que se permite volver tras el login. Deben coincidir **exactamente** con la que envía el frontend. |
| `PostLogoutRedirectUris` | URLs a las que se permite volver tras cerrar sesión. |
| `Scopes` | Permisos que puede pedir el cliente (`email`, `profile`, `users:read`, `users:write`). `openid` y `offline_access` siempre están disponibles. |

> Todos los clientes son **públicos** (sin secreto) y usan Authorization Code + PKCE, que es lo correcto para una SPA.

#### 5.3.4 `Seed` — datos iniciales

En **cada arranque** la API revisa y crea solo lo que falta:

1. Los clientes de `OpenIddict:Clients` (los crea o los actualiza).
2. Los roles `User` y `Admin`.
3. El **administrador inicial**, con los datos de `Seed:Admin`, **solo si todavía no existe ningún usuario con rol Admin**.

| Opción | Qué hace |
|---|---|
| `Enabled` | `false` = no crear el administrador inicial. |
| `Nombre`, `Apellido` | Datos personales del administrador. |
| `NombreUsuario` | Nombre de usuario (debe cumplir `Identity:User:AllowedUserNameCharacters`). |
| `Email` | Correo con el que iniciará sesión. Obligatorio. |
| `Password` | Contraseña. Obligatoria y debe cumplir las reglas de `Identity:Password`. |

Comportamiento:

- Si ya hay un administrador, **no se crea otro** ni se modifica el existente. Cambiar `Seed:Admin:Password` después **no cambia** la contraseña del admin ya creado; para eso usa `POST /api/profile/change-password`.
- Si el correo de `Seed:Admin:Email` ya pertenece a un usuario normal, se le asigna el rol `Admin`.
- Si falta `Email`, `NombreUsuario` o `Password`, o la contraseña no cumple las reglas, **no se crea el admin** y se muestra el motivo en el log de la API. La API sigue arrancando.

> 🔐 Pon credenciales reales en `Seed:Admin` mediante user-secrets o variables de entorno, no en el `appsettings.json` del repositorio.

#### 5.3.5 `Chat` — chat en vivo

| Opción | Defecto | Qué hace |
|---|---|---|
| `MinMillisecondsBetweenMessages` | `400` | Tiempo mínimo entre dos mensajes del mismo usuario (anti-spam). Si escribe más rápido recibe *"Estás enviando mensajes muy rápido"*. |
| `MaxMessageLength` | `1000` | Largo máximo de un mensaje. Los más largos se descartan. |
| `UseAutomaticProfanityDetector` | `true` | Usa el detector automático de malas palabras (varios idiomas). |
| `BlockedWords` | `[]` | Palabras extra prohibidas. No distingue mayúsculas/minúsculas. |

#### 5.3.6 `SignalR` — conexiones en tiempo real

| Opción | Defecto | Qué hace |
|---|---|---|
| `KeepAliveIntervalSeconds` | `15` | Cada cuánto el servidor envía un "ping" a los clientes. |
| `ClientTimeoutIntervalSeconds` | `30` | Si el cliente no responde en este tiempo, se considera desconectado. Debe ser al menos el doble de `KeepAliveIntervalSeconds`. |
| `HandshakeTimeoutSeconds` | `15` | Tiempo máximo para establecer la conexión. |
| `MaximumReceiveMessageSizeKb` | `32` | Tamaño máximo de un mensaje que envía el cliente. |
| `EnableDetailedErrors` | solo en Development | `true` envía al cliente el detalle de los errores. No lo actives en producción. |

#### 5.3.7 `Server` — límites del servidor

| Opción | Defecto | Qué hace |
|---|---|---|
| `MaxConcurrentConnections` | `10000` | Conexiones HTTP simultáneas máximas. |
| `MaxConcurrentUpgradedConnections` | `10000` | Conexiones WebSocket (SignalR) simultáneas máximas. |


#### 5.3.8 `Maintenance` — tareas programadas

| Opción | Defecto | Qué hace |
|---|---|---|
| `TokenCleanupCron` | `0 0 2 * * ?` | Cuándo se borran los tokens vencidos de OpenIddict. Formato cron de Quartz: `segundo minuto hora díaMes mes díaSemana`. Por defecto, todos los días a las 02:00. |
| `TimeZone` | `America/La_Paz` | Zona horaria del cron. Acepta formato IANA (`America/La_Paz`) o Windows (`SA Western Standard Time`). |

---

## 6. Base de datos: migraciones y `database update`

Las migraciones están en `LosTiempos.Infrastructure/Migrations` y el `AppDbContext` vive en ese mismo proyecto, pero la configuración (cadena de conexión) la lee el proyecto de inicio `LosTiempos.Api`. Por eso **siempre** se indican los dos proyectos.

> ⚠️ La API **no aplica migraciones automáticamente**. Al arrancar intenta crear roles, el usuario admin y el cliente OAuth, así que **si la base de datos no está actualizada, la API falla al iniciar**. Ejecuta `database update` antes del primer arranque y cada vez que se agreguen migraciones nuevas.

### Con la CLI (`dotnet ef`) — desde la raíz del repositorio

```bash
# Aplicar todas las migraciones pendientes a la base de datos configurada
dotnet ef database update \
  --project LosTiempos.Infrastructure \
  --startup-project LosTiempos.Api

# Crear una migración nueva después de cambiar entidades
dotnet ef migrations add NombreDeLaMigracion \
  --project LosTiempos.Infrastructure \
  --startup-project LosTiempos.Api

# Ver el listado de migraciones y cuáles están aplicadas
dotnet ef migrations list \
  --project LosTiempos.Infrastructure \
  --startup-project LosTiempos.Api

# Quitar la última migración (si todavía no se aplicó)
dotnet ef migrations remove \
  --project LosTiempos.Infrastructure \
  --startup-project LosTiempos.Api

# Volver la base de datos a una migración concreta
dotnet ef database update NombreDeLaMigracion \
  --project LosTiempos.Infrastructure \
  --startup-project LosTiempos.Api
```

En PowerShell (Windows) escribe todo en una sola línea o usa `` ` `` en lugar de `\` para cortar líneas.

### Con Visual Studio (Package Manager Console)

1. **Tools → NuGet Package Manager → Package Manager Console**.
2. **Default project:** `LosTiempos.Infrastructure`. Proyecto de inicio de la solución: `LosTiempos.Api`.
3. Ejecuta:

```powershell
Update-Database
Add-Migration NombreDeLaMigracion
Remove-Migration
```

### Migrar una base de datos que usará Docker o producción

`dotnet ef` usa la cadena de conexión que encuentre en `LosTiempos.Api` (user-secrets / `appsettings` / variables de entorno). Para apuntar a otra base sin tocar archivos:

```bash
dotnet ef database update \
  --project LosTiempos.Infrastructure \
  --startup-project LosTiempos.Api \
  --connection "Host=...;Port=5432;Database=...;Username=...;Password=...;SSL Mode=Require;Trust Server Certificate=true"
```

### Generar un script SQL (para aplicarlo a mano o en CI)

```bash
dotnet ef migrations script --idempotent \
  --project LosTiempos.Infrastructure \
  --startup-project LosTiempos.Api \
  --output migraciones.sql
```

El script puede ejecutarse en el **SQL Editor** de Supabase o con `psql`.

---

## 7. Ejecutar en local (sin Docker)

```bash
# 1. Clonar
git clone https://github.com/JuanTito-Dev/Tiempos-BackEnd.git
cd Tiempos-BackEnd

# 2. Restaurar paquetes
dotnet restore

# 3. Confiar en el certificado HTTPS de desarrollo (solo la primera vez)
dotnet dev-certs https --trust

# 4. Configurar las claves (sección 5, opción A)

# 5. Aplicar migraciones (sección 6)
dotnet ef database update --project LosTiempos.Infrastructure --startup-project LosTiempos.Api

# 6. Ejecutar con el perfil https
dotnet run --project LosTiempos.Api --launch-profile https
```

| URL | Descripción |
|---|---|
| `https://localhost:7211/scalar` | Documentación interactiva de la API (Scalar) |
| `https://localhost:7211/openapi/v1.json` | Especificación OpenAPI |
| `https://localhost:7211/health` | Health check (incluye conexión a la base de datos) |
| `https://localhost:7211/Account/Login` | Página de login |

> Usa el perfil **`https`**: las cookies de autenticación están configuradas como `Secure` y los proveedores externos (Google/Facebook) requieren HTTPS en la redirect URI.

En **Visual Studio**: abre `LosTiempos.Api.sln`, establece `LosTiempos.Api` como proyecto de inicio, selecciona el perfil `https` y pulsa **F5**.

---

## 8. Ejecutar con Docker

El `Dockerfile` está en `LosTiempos.Api/`, pero **el contexto de build debe ser la raíz del repositorio** (porque copia los cuatro proyectos de la solución). Dentro del contenedor la API escucha en el puerto **8080** (HTTP).

### 8.1 Construir la imagen

Desde la raíz del repositorio (donde está `LosTiempos.Api.sln`):

```bash
docker build -f LosTiempos.Api/Dockerfile -t lostiempos-api .
```

### 8.2 Ejecutar el contenedor

1. Crea el archivo `.env` con las claves ([sección 5, opción B](#opción-b--variables-de-entorno-docker--producción)).
2. Aplica las migraciones a esa base de datos ([sección 6](#6-base-de-datos-migraciones-y-database-update)). La imagen final solo contiene el runtime, por eso las migraciones se ejecutan desde tu máquina con `dotnet ef`.
3. Ejecuta:

```bash
docker run -d --name lostiempos-api \
  --env-file .env \
  -p 8080:8080 \
  lostiempos-api
```

4. Comprueba:

```bash
docker logs -f lostiempos-api
curl http://localhost:8080/health
```

Documentación: <http://localhost:8080/scalar>

> 💡 Si tu PostgreSQL corre **en tu propia máquina** (no en Supabase), dentro del contenedor `localhost` es el propio contenedor. Usa `Host=host.docker.internal` en la cadena de conexión.

### 8.3 Opción con Docker Compose (API + PostgreSQL local)

Si quieres levantar todo localmente, crea un `docker-compose.yml` en la raíz:

```yaml
services:
  db:
    image: postgres:16
    environment:
      POSTGRES_USER: postgres
      POSTGRES_PASSWORD: postgres
      POSTGRES_DB: lostiempos
    ports:
      - "5432:5432"
    volumes:
      - pgdata:/var/lib/postgresql/data
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U postgres"]
      interval: 5s
      retries: 10

  api:
    build:
      context: .
      dockerfile: LosTiempos.Api/Dockerfile
    env_file: .env
    environment:
      ConnectionStrings__DataBaseConnection: "Host=db;Port=5432;Database=lostiempos;Username=postgres;Password=postgres"
    ports:
      - "8080:8080"
    depends_on:
      db:
        condition: service_healthy

volumes:
  pgdata:
```

```bash
# 1. Levantar solo la base de datos
docker compose up -d db

# 2. Aplicar migraciones contra ella (desde tu máquina)
dotnet ef database update \
  --project LosTiempos.Infrastructure \
  --startup-project LosTiempos.Api \
  --connection "Host=localhost;Port=5432;Database=lostiempos;Username=postgres;Password=postgres"

# 3. Levantar la API
docker compose up -d --build api

# Ver logs / detener
docker compose logs -f api
docker compose down          # agrega -v para borrar también los datos
```

### 8.4 Notas para producción con Docker

- Coloca la API detrás de un proxy o servicio con **HTTPS** (Nginx, Caddy, Azure App Service, Render, Railway, etc.). Las cookies `Secure` y los logins de Google/Facebook necesitan HTTPS.
- Registra la URL pública final en Google (`/signin-google`) y Facebook (`/signin-facebook`).
- En producción deja `OpenIddict:RequireHttps` en `true`. Si el login falla con `ID2083` detrás de un proxy, ver [5.3.3](#533-openiddict--tokens-y-clientes).

---

## 9. Datos iniciales (seed)

En cada arranque, `OpenIddictSedingWorker` crea lo que falta. Todo se configura en `appsettings.json` (detalle en [5.3.4](#534-seed--datos-iniciales)):

| Elemento | De dónde sale |
|---|---|
| Clientes OAuth (ej. `react-client`) | `OpenIddict:Clients`. Se crean o **actualizan** en cada arranque. |
| Roles | `User` y `Admin` (fijos). |
| Administrador inicial | `Seed:Admin`. Solo se crea si no existe ningún administrador. |

> 🔐 Usa una contraseña segura en `Seed:Admin:Password` y cámbiala tras el primer inicio de sesión (`POST /api/profile/change-password`).

---

## 10. Endpoints principales

La referencia completa y para probar está en **`/scalar`**. Resumen:

| Método | Ruta | Acceso | Descripción |
|---|---|---|---|
| GET/POST | `/connect/authorize` | Público | Inicio del flujo OAuth (redirige a `/Account/Login`) |
| POST | `/connect/token` | Público | Emisión de tokens (manejado por OpenIddict) |
| POST | `/api/auth/exchange` | Público | Intercambia `code` + `code_verifier` por tokens y los guarda en cookies |
| POST | `/api/auth/refresh` | Cookie | Renueva el access token |
| POST | `/api/auth/logout` | Cookie | Revoca y borra cookies |
| GET | `/api/profile` | Autenticado | Perfil del usuario actual |
| POST | `/api/profile/change-password` | Autenticado | Cambiar contraseña |
| GET | `/api/profile/users/{username}` | Admin | Consultar usuario |
| GET/POST/DELETE | `/api/profile/chat/blocked-users` | Admin | Bloqueo de usuarios en el chat |
| GET | `/api/noticia` | Público | Listado paginado de noticias |
| GET | `/api/noticia/All` | Admin | Listado administrativo |
| POST / DELETE | `/api/noticia`, `/api/noticia/{id}` | Admin | Crear / eliminar noticia |
| GET | `/api/reel` | Público | Listado de reels |
| GET | `/api/reel/All` | Admin | Listado administrativo |
| POST / DELETE | `/api/reel`, `/api/reel/{id}` | POST abierto* / DELETE Admin | Crear / eliminar reel |
| GET | `/api/stream` | Público | Transmisión actual |
| GET | `/stream`, `/api/stream/all` | Admin | Estado / historial de transmisiones |
| POST / DELETE | `/api/stream` | Admin | Crear / finalizar transmisión en YouTube |
| GET | `/api/chat/history` | Público | Historial del chat |
| GET | `/api/chat/history/stream/{broadcastId}` | Admin | Historial por transmisión |
| WS | `/hubs/chat` | Público (enviar requiere login) | Chat en vivo (SignalR) |
| WS | `/hubs/live` | Admin | Métricas de conexiones en vivo |
| GET | `/health` | Público | Health check |

\* `POST /api/reel` tiene el `[Authorize]` comentado en el código; actívalo antes de producción.

Guías para el frontend en [`LosTiempos.Api/docs`](LosTiempos.Api/docs): chat e historial, SignalR, panel en vivo y perfil/moderación.

---

## 11. Solución de problemas

| Síntoma | Causa probable | Solución |
|---|---|---|
| Log: `No hay clientes configurados en OpenIddict:Clients` | Falta la sección | Agrega al menos un cliente en `OpenIddict:Clients` |
| OpenIddict: `The specified 'redirect_uri' is not valid for this client application` | La URL de retorno del frontend no está en `RedirectUris` | Agrégala en `OpenIddict:Clients` y reinicia la API |
| Log: `No se pudo crear el administrador inicial` | `Seed:Admin` incompleto o la contraseña no cumple `Identity:Password` | Corrige los datos y reinicia la API |
| OpenIddict: `This server only accepts HTTPS requests` (`ID2083`) | La API está detrás de un proxy HTTPS pero recibe HTTP | Pon `OpenIddict:RequireHttps` en `false` (solo pruebas) ([5.3.3](#533-openiddict--tokens-y-clientes)) |
| Las cookies no se guardan en el navegador | `SameSite: "None"` con `Secure: false`, o la API se usa por HTTP | Usa HTTPS, o cambia `SameSite` a `Lax` para pruebas locales |
| `Tu cuenta está bloqueada temporalmente…` | `Identity:Lockout:Enabled` activo y demasiados intentos fallidos | Espera `DurationMinutes` minutos |
| `relation "AspNetRoles" does not exist` / `OpenIddictApplications` al arrancar | No se aplicaron migraciones | `dotnet ef database update ...` |
| `No project was found` / `Unable to create a DbContext` con `dotnet ef` | Faltan `--project` / `--startup-project` | Usa los comandos de la [sección 6](#6-base-de-datos-migraciones-y-database-update) desde la raíz |
| Google: `Error 400: redirect_uri_mismatch` | La URI registrada no coincide | Registra exactamente `https://<host>:<puerto>/signin-google` |
| Facebook: “URL bloqueada” | Redirect URI no registrada o sin HTTPS | Agrega `https://<host>/signin-facebook` en *Valid OAuth Redirect URIs* |
| YouTube: `invalid_grant` | Refresh Token vencido (app en *Testing*) o revocado | Publica la app y genera un nuevo token ([4.4](#44-youtube-live-youtubekeys)) |
| YouTube: `liveStreamingNotEnabled` | El canal no tiene habilitado el directo | Actívalo en YouTube Studio y espera hasta 24 h |
| YouTube: `quotaExceeded` | Cuota diaria de la API agotada | Espera al reinicio diario o pide más cuota en Google Cloud |
| Error CORS en el navegador | El origen del frontend no está en `Cors:Origin` | Agrégalo (sin `/` final) |
| La sesión se pierde al reiniciar la API | Las llaves de firma de OpenIddict son efímeras | Esperado en la configuración actual; para producción usa certificados persistentes (`AddSigningCertificate` / `AddEncryptionCertificate`) |
| `docker build` falla en `COPY LosTiempos.Domain/...` | Contexto de build incorrecto | Ejecuta desde la raíz: `docker build -f LosTiempos.Api/Dockerfile .` |
| El contenedor no conecta a Postgres local | `localhost` apunta al contenedor | Usa `host.docker.internal` o el servicio `db` de Compose |

---

## 12. Seguridad

- **Nunca subas claves reales** al repositorio. Usa User Secrets en desarrollo y variables de entorno o un gestor de secretos (Azure Key Vault, GitHub Secrets, etc.) en producción. Deja en `appsettings.json` solo valores vacíos o de ejemplo.
- Si alguna clave llegó a subirse a Git, **considérala comprometida y regénérala**:
  - Supabase: *Project Settings → Database → Reset database password*.
  - Google: *Credentials → (cliente) → Reset secret* y genera un nuevo Refresh Token.
  - Facebook: *App settings → Basic → App Secret → Reset*.
- Usa credenciales seguras en `Seed:Admin` (por user-secrets o variables de entorno) y cambia la contraseña del administrador tras el primer inicio de sesión.
- En producción, endurece `Identity:Password` y activa `Identity:Lockout:Enabled`.
- Activa `[Authorize(Roles = "Admin")]` en `POST /api/reel` antes de producción.
