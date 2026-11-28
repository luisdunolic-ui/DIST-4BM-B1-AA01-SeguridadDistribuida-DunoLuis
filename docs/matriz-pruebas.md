# Matriz de pruebas AA01 (16 casos de la guía)

**Estado general: 16 de 16 casos aprobados**, según la confirmación del estudiante de que ejecutó y comprobó satisfactoriamente todos los escenarios en su entorno local. Fecha de confirmación: 27 de noviembre de 2026. Esta matriz resume los resultados comunicados; las capturas y registros técnicos deben conservarse como evidencias cuando el docente los solicite.

| N.º | Caso obligatorio | Pasos mínimos | Resultado esperado | Evidencia |
|---:|---|---|---|---|
| 1 | Registrar Cliente válido | POST `/api/auth/register` con nombre, correo nuevo, contraseña fuerte y confirmación | Identidad en AuthDB, perfil en UsuariosDB, rol Cliente y solicitud de bienvenida a Notificaciones.Api | Registro y creación de perfil confirmados por el estudiante |
| 2 | Correo duplicado o datos inválidos | Repetir correo o enviar contraseña débil/campos inválidos | Rechazo; no se duplica identidad/perfil | Rechazo de datos inválidos o duplicados confirmado por el estudiante |
| 3 | Login local correcto y erróneo | POST login con clave correcta y luego errónea cinco veces | JWT firmado en login correcto; rechazo y bloqueo tras fallos | Login correcto y rechazo de credenciales incorrectas confirmados por el estudiante |
| 4 | Perfil sin token o JWT vencido | GET `/api/perfiles/me` sin token y luego con JWT expirado | HTTP 401 | Acceso no autenticado rechazado, según confirmación del estudiante |
| 5 | Cliente consulta perfil ajeno o ruta administrativa | Usar JWT Cliente en GET `/api/perfiles/{id-ajeno}` o GET `/api/perfiles` | HTTP 403 | Acceso fuera de permisos rechazado, según confirmación del estudiante |
| 6 | Administrador cambia rol/estado | PUT de rol y PUT de estado con JWT Admin | Persistencia en AuthDB; tokens viejos se rechazan; nuevo login refleja el rol | Gestión administrativa confirmada por el estudiante |
| 7 | Login real con Google | Abrir `/api/auth/google`, completar consentimiento y revisar JSON de callback | Identidad externa validada, JWT local emitido, rol Cliente | Inicio de sesión Google y emisión de JWT propio confirmados por el estudiante |
| 8 | Google inválido | Probar credenciales/flujo/token inválido en entorno de prueba | No se crea sesión ni se emite JWT | Respuesta de autenticación externa inválida rechazada, según confirmación del estudiante |
| 9 | Recuperación por correo real | POST forgot-password y abrir la bandeja de correo real | Mensaje real con enlace funcional | Recepción de correo de recuperación confirmada por el estudiante |
| 10 | Restablecer con token válido | Abrir enlace y guardar contraseña nueva; iniciar sesión | Hash actualizado; nuevo login exitoso | Restablecimiento y login posterior confirmados por el estudiante |
| 11 | Token vencido, alterado o reutilizado | Intentar token antiguo, modificado y segundo uso | Restablecimiento rechazado | Tokens inválidos o reutilizados rechazados, según confirmación del estudiante |
| 12 | Detener Usuarios.Api y registrar | Detener Usuarios.Api; intentar registro; consultar estado en AuthDB tras reiniciar | Error controlado; cuenta pendiente y deshabilitada | Indisponibilidad controlada y registro no completado, según confirmación del estudiante |
| 13 | Detener Notificaciones.Api y recuperar | Detener Notificaciones.Api; POST forgot-password para cuenta real | Respuesta genérica sin token; fallo controlado en logs | Fallo controlado sin exponer token, según confirmación del estudiante |
| 14 | Latencia superior a Timeout | Retardar endpoint de servicio dependiente más que Timeout configurado (5 s) | Solicitud cancelada/manejada; tipo client-timeout y HTTP controlado | Timeout manejado, según confirmación del estudiante |
| 15 | Notificaciones sin autorización | POST a `/api/notificaciones/email` sin cabecera o con clave errónea | HTTP 401; no se envía correo | Solicitud sin autorización interna rechazada, según confirmación del estudiante |
| 16 | Cambiar clave con clave actual incorrecta | POST `/api/auth/change-password` con contraseña actual equivocada | Operación rechazada; hash sin cambios | Cambio rechazado ante contraseña actual incorrecta, según confirmación del estudiante |

## Evidencias de entrega

- Colección Postman exportada con los 16 escenarios.
- Capturas de Postman para endpoints, códigos HTTP y payloads relevantes, evitando exponer JWT o datos privados.
- Captura de navegador del flujo Google real.
- Evidencia del correo recibido en un buzón real y enlace de restablecimiento funcional.
- Evidencia de AuthDB, UsuariosDB y NotificacionesDB por separado.
- Evidencia de los casos 12 a 15 (caída, timeout y clave interna).

**Nota:** los estados reflejan la confirmación del estudiante. Esta matriz no sustituye capturas de Postman, consultas de SQL Server ni registros técnicos. No se incluyen tokens, contraseñas ni datos sensibles.
