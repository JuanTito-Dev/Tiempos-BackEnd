# Historial de chat por transmisión

## Endpoint

```http
GET /api/Chat/history/stream/{broadcastId}?PageIndex=1&PageSize=10
```

`broadcastId` identifica el stream cuyo chat se quiere consultar. Se obtiene de `broadcastId` en los elementos de la lista paginada de streams. No se debe usar el `id` numérico de la entidad ni el `BroadCastIdYt` interno de un mensaje.

Los parámetros `PageIndex` y `PageSize` usan la paginación común de la API. `PageIndex` empieza en `1`; `PageSize` por defecto es `10` y el servidor limita el máximo a `50`.

## Ejemplo de llamada

```ts
type ChatMessage = {
  message: string;
  fecha: string;
  userName: string;
  avatarColor: string;
};

type PagedResult<T> = {
  items: T[];
  pageIndex: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
};

async function getChatHistory(
  broadcastId: string,
  pageIndex = 1,
  pageSize = 10
): Promise<PagedResult<ChatMessage>> {
  const query = new URLSearchParams({
    PageIndex: String(pageIndex),
    PageSize: String(pageSize),
  });

  const response = await fetch(
    `${API_URL}/api/Chat/history/stream/${encodeURIComponent(broadcastId)}?${query}`
  );

  if (!response.ok) {
    throw new Error(`No se pudo cargar el historial (${response.status})`);
  }

  return response.json();
}
```

## Respuesta

```json
{
  "items": [
    {
      "message": "¡Hola!",
      "fecha": "2026-09-27T15:30:00Z",
      "userName": "usuario",
      "avatarColor": "#3498db"
    }
  ],
  "pageIndex": 1,
  "pageSize": 10,
  "totalCount": 37,
  "totalPages": 4,
  "hasPreviousPage": false,
  "hasNextPage": true
}
```

Los mensajes de cada página vienen del más antiguo al más reciente. La primera página contiene los mensajes más recientes; para cargar mensajes anteriores, solicita la siguiente página y añádela al inicio de la lista. Si el broadcast no tiene mensajes, `items` estará vacío y `totalCount` será `0`.

## Acceso

El endpoint nuevo no requiere autenticación en el controlador actual. La lista paginada de streams está en `GET /api/Stream/all`; ese controlador está protegido para administradores, así que el frontend debe obtener el `broadcastId` desde una respuesta de streams a la que su usuario tenga acceso.
