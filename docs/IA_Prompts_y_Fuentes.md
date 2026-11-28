# Informe de uso de IA, prompts y fuentes - AA01

**Actividad:** AA01 - Sistema distribuido de autenticación y seguridad  
**Fecha de elaboración:** 26 de noviembre de 2026  
**Herramienta de IA:** ChatGPT (modelo GPT-6)  
**Propósito:** apoyar el análisis de la consigna, el diseño técnico y la preparación inicial del código y documentación.

## 1. Material de referencia entregado

Se utilizó como fuente principal el PDF institucional de AA01 entregado en esta conversación (Instituto Superior Tecnológico Cordillera, 6 páginas). El alcance se extrajo de sus secciones 1 a 12: tres APIs independientes y bases separadas; seis procesos de negocio; funcionalidades mínimas; Google/OpenID Connect; roles; requisitos técnicos; 16 pruebas; entregables y documentación oficial.

No se reconstruyeron Catalogo.Api, Inventario.Api ni Pedidos.Api de AD01 porque la consigna especifica que esos microservicios anteriores se usan solo como contexto.

## 2. Solicitudes realizadas a la IA y finalidad

| Solicitud / prompt | Finalidad | Resultado utilizado |
|---|---|---|
| "Analiza bien lo que pide este documento y realiza al pie de la letra" | Interpretar el encargo y organizar la implementación | Desglose de alcance, restricciones, arquitectura y entregables |
| Análisis de las responsabilidades obligatorias de Auth.Api, Usuarios.Api y Notificaciones.Api | Evitar compartir DbContext o consultar tablas ajenas | Tres proyectos y tres bases independientes |
| Implementación del registro, login, JWT, roles y control de cuentas | Preparar el microservicio de identidad | ASP.NET Core Identity, hash seguro, bloqueo por intentos, JWT y administración |
| Implementación de Google/OpenID Connect y recuperación | Cubrir autenticación externa y recuperación segura | Flujo OIDC para navegador, JWT propio, token temporal y página de restablecimiento |
| Preparación de comunicaciones HTTP, pruebas y documentación | Evidenciar integración distribuida | Clientes tipados con IHttpClientFactory, clave interna, colección Postman, contratos y matriz |

## 3. Uso concreto de la IA

La IA apoyó la descomposición de requisitos, la propuesta de arquitectura, la generación inicial de código fuente C#, DTOs, controladores, configuración, documentación técnica, colección Postman y este informe. Se usó el documento del docente como autoridad de alcance y se consultó documentación oficial de Microsoft, Google y NuGet para los detalles técnicos.

## 4. Aportes y verificaciones que debe completar el estudiante

Esta sección no atribuye al estudiante acciones que aún no se han demostrado. Antes de entregar, completar con los aportes reales realizados personalmente:

- Ajustes realizados al código después de ejecutarlo en el equipo: ____________________________
- Configuración de las tres conexiones SQL Server y ejecución de scripts/migraciones: _____________________
- Proyecto OAuth, pantalla de consentimiento, URI autorizada y prueba Google real: _______________________
- Configuración SMTP y dirección real de prueba: ____________________________
- Ejecución de la colección Postman y casos aprobados/no aprobados: ____________________________
- Capturas o evidencias generadas: ____________________________

## 5. Errores, riesgos y decisiones documentadas

- La actividad exige que una caída de Usuarios.Api no active una identidad incompleta. La solución crea la cuenta como pendiente/deshabilitada y solo la activa después de crear el perfil.
- Una falla de Notificaciones.Api no debe exponer el token. La recuperación devuelve una respuesta genérica y AuthDB registra el intento con estado/código, sin guardar el token ni el enlace. NotificacionesDB y los logs tampoco almacenan el cuerpo ni el token.
- Para impedir que un JWT con roles antiguos conserve privilegios tras un cambio, Usuarios.Api consulta el estado y los roles actuales de Auth.Api mediante HTTP y falla de forma cerrada si Auth.Api no está disponible.
- El registro público y Google asignan Cliente. No se asocia automáticamente una identidad Google a una cuenta local existente solo por coincidencia de correo.
- El proyecto usa configuración por User Secrets; las credenciales reales no se escriben en appsettings ni se incluyen en el repositorio.
- La prueba de latencia tiene un retardo configurable exclusivo del entorno Development y debe volver a cero tras la prueba.

## 6. Verificaciones realizadas y pendientes

**Realizadas al preparar los archivos:** revisión de la estructura de proyectos, separación de DbContext y conexiones, presencia de los endpoints documentados, validación sintáctica de los archivos JSON de Postman/configuración y contraste de los requisitos con el PDF institucional.

**Pendientes de ejecución real:** no fue posible ejecutar `dotnet restore`, `dotnet build`, migraciones, integración SQL Server, las 16 pruebas Postman, el flujo OAuth de Google ni el envío SMTP real en el entorno que generó este paquete, porque allí no está instalado el SDK .NET y no se dispone de las credenciales/servidor del estudiante. Deben completarse en el equipo de desarrollo. No se presentan resultados de pruebas inventados.

## 7. Fuentes consultadas

1. Instituto Superior Tecnológico Cordillera. Documento institucional de la actividad AA01, páginas 1-6 (fuente principal entregada por el docente).
2. Google for Developers. [OpenID Connect](https://developers.google.com/identity/openid-connect/openid-connect).
3. Microsoft Learn. [Inicio de sesión externo con Google en ASP.NET Core 10](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/social/google-logins?view=aspnetcore-10.0).
4. Microsoft Learn. [Autenticación JWT Bearer en ASP.NET Core 10](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-10.0).
5. Microsoft Learn. [Solicitudes HTTP con IHttpClientFactory](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/http-requests?view=aspnetcore-10.0).
6. NuGet Gallery. [Microsoft.AspNetCore.Authentication.OpenIdConnect 10.0.15](https://www.nuget.org/packages/Microsoft.AspNetCore.Authentication.OpenIdConnect/10.0.15).
7. NuGet Gallery. [Microsoft.EntityFrameworkCore.SqlServer 10.0.15](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.SqlServer/10.0.15).

---

**Declaración:** se utilizó IA generativa como herramienta de apoyo. El estudiante debe revisar y comprender el código, completar la configuración, ejecutar las pruebas y consignar sus aportes reales antes de presentar el informe.
