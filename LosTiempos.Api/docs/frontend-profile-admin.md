# Endpoints de perfil y moderación para el frontend

Todas las rutas están bajo `/api/profile`. Requieren una sesión autenticada; las operaciones administrativas requieren además el rol `Admin`. Envía las cookies de sesión (`credentials: "include"`) o el access token según el flujo de autenticación configurado en el frontend.

## Consultar usuario por username — solo Admin

`GET /api/profile/users/{username}`

Ejemplo: `GET /api/profile/users/juanperez`

No lleva body. Devuelve `200 OK`:

```json
{
  "nombre": "Juan",
  "apellido": "Pérez",
  "correoElectronico": "juan@example.com",
  "username": "juanperez"
}
```

Respuestas de error: `401` sesión ausente o inválida; `403` el usuario no es administrador; `404` no existe ese username.

## Bloquear usuario del chat — solo Admin, requiere live activo

`POST /api/profile/chat/blocked-users`

Body:

```json
{ "username": "juanperez" }
```

Devuelve `200 OK` con mensaje y username. El servidor confirma que el usuario existe antes de bloquearlo. El username se compara sin distinguir mayúsculas.

Errores: `400` username ausente o inválido; `401` sin sesión; `403` no es administrador; `404` username inexistente; `409` no hay live activo o ya estaba bloqueado.

## Listar usuarios bloqueados — solo Admin

`GET /api/profile/chat/blocked-users`

No lleva body. Devuelve `200 OK`:

```json
{
  "blockedUsers": ["juanperez"],
  "count": 1
}
```

Si no hay live activo, la lista se devuelve vacía. Errores: `401` sin sesión; `403` no es administrador.

## Desbloquear usuario del chat — solo Admin, requiere live activo

`DELETE /api/profile/chat/blocked-users/{username}`

Ejemplo: `DELETE /api/profile/chat/blocked-users/juanperez`. Codifica el username para URL si contiene caracteres especiales. No lleva body.

Devuelve `200 OK` con mensaje y username. Errores: `401` sin sesión; `403` no es administrador; `404` el username no está bloqueado; `409` no hay live activo.

El bloqueo vive en memoria y solo durante el live actual. Se limpia al iniciar y al finalizar la transmisión. Si un usuario bloqueado intenta enviar un mensaje, el Hub lo rechaza y responde al evento SignalR `Message`.

## Cambiar contraseña del usuario autenticado

`POST /api/profile/change-password`

Body:

```json
{
  "currentPassword": "contraseña actual",
  "newPassword": "contraseña nueva"
}
```

Devuelve `200 OK` con un mensaje de confirmación. Errores: `400` si falta un campo, la contraseña actual es incorrecta o la nueva no cumple las reglas de Identity; `401` si la sesión no identifica a un usuario válido. Cuando Identity rechaza la operación, el cuerpo incluye `message` y un arreglo `errors` con los motivos.
