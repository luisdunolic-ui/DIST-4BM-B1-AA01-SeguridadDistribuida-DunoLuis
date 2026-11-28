# Arquitectura del sistema distribuido AA01

```mermaid
flowchart LR
    C[Cliente / Navegador / Postman] -->|Registro, login, Google, administración| A[Auth.Api]
    C -->|JWT: perfil propio| U[Usuarios.Api]
    A -->|HTTP/JSON + IHttpClientFactory\nX-Internal-Api-Key| U
    A -->|HTTP/JSON + IHttpClientFactory\nX-Internal-Api-Key| N[Notificaciones.Api]
    U -->|Validación HTTP de estado y roles\nX-Internal-Api-Key| A
    A --- D1[(AuthDB\nIdentity + Roles + Cuentas + IntentosRecuperacion)]
    U --- D2[(UsuariosDB\nPerfiles)]
    N --- D3[(NotificacionesDB\nEnviosCorreo)]
    N -->|SMTP/TLS| M[Servidor de correo real]
    G[Google Identity / OIDC] -->|Authorization Code + ID token validado| A
```

## Límites de propiedad de datos

- Auth.Api es el único propietario de credenciales, hash de contraseña, roles, bloqueo, activación y vinculaciones de proveedores externos.
- Usuarios.Api es el único propietario de los datos de perfil. `UserId` identifica al mismo usuario lógico, pero no existe FK hacia AuthDB.
- Notificaciones.Api es el único propietario del historial de envíos. Almacena destinatario, asunto, resultado y metadatos; no almacena el contenido del mensaje ni enlaces/tokens de recuperación. Auth.Api conserva auditoría de intentos de recuperación (estado/código/fecha) sin persistir tokens.

Cada proyecto tiene su propio `DbContext`, cadena de conexión y migraciones. Las llamadas entre servicios son HTTP/JSON y nunca lecturas SQL cruzadas.

## Decisiones de seguridad

- JWT propio firmado HMAC-SHA256, emisor/audiencia explícitos, vigencia limitada a 15 minutos y validación de firma/expiración en APIs protegidas.
- Usuarios.Api consulta a Auth.Api el estado y la lista vigente de roles durante la validación del JWT. Si Auth.Api no está disponible, la validación falla de forma cerrada.
- Las llamadas internas se autentican con una clave de servicio enviada por cabecera y comparada en tiempo constante. No se expone Notificaciones.Api para envíos públicos.
- Registro público y Google asignan exclusivamente `Cliente`. La asignación de `Administrador` proviene solo del seeding controlado o de un Administrador autenticado.
- Se bloquean cambios que dejarían cero Administradores activos.
- PasswordHasher/Identity administra los hashes y los tokens de recuperación; no se crean primitivas criptográficas propias.
