# Conexión del frontend al Hub

El frontend debe seguir usando el Hub existente en `/hubs/chat`. No hace falta abrir otra conexión para el estado del live: el evento de estado llega por esa misma conexión y los eventos de chat existentes se mantienen.

## Conexión

Si la app autentica mediante la cookie de sesión, conserva las credenciales al abrir la conexión:

```ts
import { HubConnectionBuilder, LogLevel } from "@microsoft/signalr";

const connection = new HubConnectionBuilder()
  .withUrl(`${API_URL}/hubs/chat`, { withCredentials: true })
  .withAutomaticReconnect()
  .configureLogging(LogLevel.Information)
  .build();
```

Registra los listeners antes de llamar a `start()`:

```ts
connection.on("LiveInfo", (info: LiveInfo) => {
  setLiveInfo(info);
});

connection.on("RecibeMessage", (message: ChatMessage) => {
  addMessage(message);
});

connection.on("Message", (text: string) => {
  showChatNotice(text);
});

await connection.start();
```

## Estado del live

El servidor envía `LiveInfo` al conectar y vuelve a enviarlo a todos los clientes cuando el administrador crea o finaliza una transmisión. El payload solo contiene estos campos:

```ts
type LiveInfo = {
  urlVideo: string;
  isLive: boolean;
};
```

`urlVideo` es la URL embed de YouTube. Cuando no existe ningún live previo puede ser una cadena vacía. `isLive` indica si la transmisión está activa. Al terminarla, la URL queda como la última emitida y `isLive` cambia a `false`. `BroadCastIdYt` es interno del backend y no se envía al cliente.

## Chat existente

La conexión continúa usando `SendMessage` para enviar texto y `RecibeMessage` para recibir mensajes. El evento `Message` se conserva para avisos y validaciones del chat. No se requiere cambiar el flujo actual de mensajes para consumir `LiveInfo`.

Las llamadas HTTP del administrador para crear o finalizar un live siguen devolviendo errores mediante el handler global de la API. Los avisos propios del Hub se reciben en sus eventos SignalR, como `Message`.
