# AA01 — Sistema distribuido de autenticación y seguridad

Proyecto académico del Instituto Superior Tecnológico Cordillera para la actividad AA01. La solución implementa tres APIs ASP.NET Core independientes, cada una con su propia persistencia SQL Server.

## Arquitectura

| Servicio | Responsabilidad | Base de datos | URL local HTTPS |
|---|---|---|---|
| Auth.Api | Registro, login local, Google/OpenID Connect, JWT, roles, cuentas y recuperación de contraseña | AuthDB | https://localhost:7101 |
| Usuarios.Api | Creación, consulta y actualización de perfiles | UsuariosDB | https://localhost:7201 |
| Notificaciones.Api | Envío de correos SMTP y registro de resultados | NotificacionesDB | https://localhost:7301 |

La comunicación entre servicios utiliza HTTP/JSON e `IHttpClientFactory`. Cada servicio mantiene su propio `DbContext` y conexión. No se comparten contextos ni se consultan directamente tablas pertenecientes a otra API.

## Requisitos

- .NET SDK 10.
- SQL Server (la configuración local usada durante el desarrollo fue `localhost\SQLEXPRESS`).
- SQL Server Management Studio o una herramienta equivalente.
- Visual Studio 2022 con la carga de trabajo ASP.NET y desarrollo web.
- Postman para ejecutar la colección incluida.

## Crear las bases de datos

Ejecutar los scripts de la carpeta `sql` en el siguiente orden:

1. `00_CrearBases.sql`
2. `01_AuthDB_Identity.sql`
3. `02_UsuariosDB.sql`
4. `03_NotificacionesDB.sql`

Se crean las bases AuthDB, UsuariosDB y NotificacionesDB. Ejecutar los scripts una sola vez sobre una instalación nueva; no volver a ejecutarlos sobre bases que ya contengan datos sin revisar previamente su contenido.

## Configuración segura

Los valores sensibles deben configurarse con .NET User Secrets o variables de entorno. No guardar contraseñas, tokens ni claves reales en `appsettings.json` ni subirlos a GitHub.

Desde la carpeta raíz de la solución, configurar para cada proyecto:

### Auth.Api

- `ConnectionStrings:AuthDB`
- `Jwt:Key` (secreto aleatorio de al menos 32 bytes)
- `Jwt:Issuer` y `Jwt:Audience` (los valores predeterminados están en appsettings)
- `Internal:ApiKey` (clave compartida para llamadas internas)
- `BootstrapAdmin:Email` y `BootstrapAdmin:Password`
- `Google:ClientId` y `Google:ClientSecret` para activar Google/OpenID Connect
- `Services:Usuarios:BaseUrl` y `Services:Notificaciones:BaseUrl`

Ejemplo de comando (reemplazar el valor de ejemplo por la cadena de conexión local, sin publicarla):

```powershell
dotnet user-secrets set "ConnectionStrings:AuthDB" "Server=localhost\SQLEXPRESS;Database=AuthDB;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True;" --project .\Auth.Api\Auth.Api.csproj
```

### Usuarios.Api

Configurar `ConnectionStrings:UsuariosDB`, `Jwt:Key` (la misma clave que Auth.Api), `Internal:ApiKey` (la misma clave interna) y `Services:Auth:BaseUrl`.

### Notificaciones.Api

Configurar `ConnectionStrings:NotificacionesDB`, `Internal:ApiKey` y las propiedades SMTP: `Smtp:Host`, `Smtp:Port`, `Smtp:User`, `Smtp:Password`, `Smtp:FromEmail`, `Smtp:FromName`, `Smtp:EnableSsl` y `Smtp:TimeoutMilliseconds`.

Cada proyecto incluye su propio `UserSecretsId`. Las credenciales de Google y SMTP son propias del entorno donde se ejecuta la solución y no forman parte del repositorio.

## Restaurar y compilar

Desde la carpeta donde se encuentra `AA01-SeguridadDistribuida.sln`:

```powershell
dotnet restore .\AA01-SeguridadDistribuida.sln
dotnet build .\AA01-SeguridadDistribuida.sln
```

## Ejecutar los servicios

Abrir tres terminales PowerShell en la carpeta raíz y ejecutar cada servicio en una terminal independiente. Iniciar primero las APIs dependientes y al final Auth.Api:

**Terminal 1 — Usuarios.Api**

```powershell
dotnet run --project .\Usuarios.Api\Usuarios.Api.csproj
```

**Terminal 2 — Notificaciones.Api**

```powershell
dotnet run --project .\Notificaciones.Api\Notificaciones.Api.csproj
```

**Terminal 3 — Auth.Api**

```powershell
dotnet run --project .\Auth.Api\Auth.Api.csproj
```

Comprobación de disponibilidad:

- Auth.Api: https://localhost:7101/health
- Usuarios.Api: https://localhost:7201/health
- Notificaciones.Api: https://localhost:7301/health

Para desarrollo local, confiar el certificado HTTPS de ASP.NET Core si el sistema lo solicita:

```powershell
dotnet dev-certs https --trust
```

## Google/OpenID Connect

En Google Cloud se debe registrar un cliente OAuth de tipo aplicación web. La URI de redirección local configurada por la aplicación es:

```text
https://localhost:7101/signin-google
```

Guardar el Client ID y Client Secret únicamente en User Secrets. Para las pruebas, agregar las cuentas permitidas en la audiencia de prueba de Google. El login externo genera un JWT propio de la aplicación; el ID token de Google no sustituye al JWT interno.

## Postman

Importar en Postman:

- Colección: `postman/AA01-SeguridadDistribuida.postman_collection.json`
- Entorno: `postman/AA01-Local.postman_environment.json`

Seleccionar el entorno `AA01 - Local (sin secretos)` y completar localmente las variables necesarias para las pruebas. No exportar el entorno con contraseñas, JWT o tokens de recuperación.

La carpeta `docs` contiene el diagrama de arquitectura, los contratos HTTP y la matriz de pruebas. El registro PDF de uso de IA se entrega por separado, de acuerdo con las indicaciones de entrega.

## Seguridad y publicación

- No subir User Secrets, claves JWT, claves internas, Client Secret de Google, contraseñas SMTP ni tokens activos.
- No incluir carpetas `bin`, `obj` o `.vs`.
- No guardar datos personales reales en scripts o evidencias.
- Cambiar las credenciales de desarrollo al configurar otro entorno.

## Tecnologías

ASP.NET Core Web API (.NET 10), SQL Server, Entity Framework Core, ASP.NET Core Identity, JWT Bearer, Google OpenID Connect, `IHttpClientFactory` y SMTP.
