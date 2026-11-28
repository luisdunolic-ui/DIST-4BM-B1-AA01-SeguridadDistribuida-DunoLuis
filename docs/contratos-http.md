# Contratos de comunicación HTTP/JSON

Los errores de dependencias se controlan sin publicar secretos ni datos internos. Los DTO de este documento representan el contrato de aplicación; algunos DTO tienen validaciones adicionales declaradas en los proyectos.

## Flujo 1: registro y creación de perfil

| Elemento | Valor |
|---|---|
| API iniciadora | Auth.Api |
| API receptora | Usuarios.Api |
| Endpoint | `POST /api/perfiles/internal` |
| Método | HTTP POST |
| Protección | `X-Internal-Api-Key` |
| DTO | `CreateProfileRequest` |

```json
{
  "userId": "7dfac182-47a6-4b50-97f6-4a5fca0a62d1",
  "fullName": "Cliente de prueba"
}
```

Respuesta esperada: HTTP 201 al crear o HTTP 200 cuando el perfil ya existía (idempotencia), con el perfil. Auth.Api habilita la identidad solo tras obtener respuesta exitosa. En fallo/Timeout, conserva la cuenta como pendiente y deshabilitada; no responde como registro exitoso.

## Flujo 2: recuperación y envío de correo

| Elemento | Valor |
|---|---|
| API iniciadora | Auth.Api |
| API receptora | Notificaciones.Api |
| Endpoint | `POST /api/notificaciones/email` |
| Método | HTTP POST |
| Protección | `X-Internal-Api-Key` |
| DTO | `SendEmailRequest` |

```json
{
  "to": "destinatario@dominio-prueba.com",
  "subject": "Restablecimiento de contraseña",
  "htmlBody": "<p>Mensaje y enlace temporal.</p>",
  "textBody": "Mensaje y enlace temporal."
}
```

Respuesta esperada: HTTP 200 `{ "enviado": true, "id": 14, "estado": "Enviado" }`. Si SMTP falla, HTTP 503 `{ "enviado": false, "mensaje": "No fue posible enviar el correo. El intento quedó registrado.", "codigo": "SMTP_SEND_FAILED" }`. Auth.Api nunca incluye el token en logs ni en la respuesta del endpoint de recuperación y devuelve siempre el mensaje genérico al solicitante.

## Flujo 3: validación de estado y roles del JWT

| Elemento | Valor |
|---|---|
| API iniciadora | Usuarios.Api |
| API receptora | Auth.Api |
| Endpoint | `POST /api/auth/internal/validate-access` |
| Método | HTTP POST |
| Protección | `X-Internal-Api-Key` |
| DTO | `ValidateAccessRequest` |

```json
{
  "userId": "7dfac182-47a6-4b50-97f6-4a5fca0a62d1",
  "roles": ["Cliente"]
}
```

Respuesta: HTTP 200 `{ "isValid": true }` solo si la identidad existe, está activa, completó el perfil y los roles del JWT coinciden con los vigentes. Si no coincide, `{ "isValid": false }`; Usuarios.Api rechaza el JWT. Si Auth.Api se cae o supera el Timeout, la operación protegida falla de forma cerrada.

## Flujos locales

| Proceso | Iniciadora | Receptora | Método y endpoint |
|---|---|---|---|
| Login local | Cliente | Auth.Api | POST `/api/auth/login` |
| Perfil propio | Cliente con JWT | Usuarios.Api | GET `/api/perfiles/me` |
| Editar perfil propio | Cliente con JWT | Usuarios.Api | PUT `/api/perfiles/me` |
| Login externo | Navegador | Google y Auth.Api | GET `/api/auth/google`; callback OIDC `/signin-google`; retorno app `/api/auth/google/callback` |
| Gestión de roles/cuentas | Administrador | Auth.Api | GET/PUT `/api/auth/admin/users...` |

## Errores de transporte

- Un `TaskCanceledException` causada por superar `HttpClient.Timeout`, cuando el token de cancelación de la petición original no fue cancelado, se clasifica como `client-timeout`.
- Una `HttpRequestException` por conexión fallida se clasifica como `service-unavailable`.
- Un HTTP 504 se identifica como `gateway-timeout` únicamente si una respuesta HTTP real de la dependencia tiene ese estado. No se inventa un 502/504 ante una excepción local.
- Notificaciones.Api devuelve 401 si no hay clave interna válida; no se acepta el envío libre desde un navegador/cliente público.
