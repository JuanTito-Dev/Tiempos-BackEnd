# Panel de conexiones en vivo (solo administradores)

El Hub de métricas para el panel administrativo está en `/hubs/live`. Requiere una sesión autenticada con el rol `Admin`; el servidor rechazará la conexión de usuarios sin ese rol. Mantén la sesión/cookie que usa el resto de la aplicación.

## Conectar y recibir métricas

```ts
import { HubConnectionBuilder } from "@microsoft/signalr";

type LiveConnectionSample = {
  timestampUtc: string;
  connectedCount: number;
};

type LiveStatistics = {
  connectedCount: number;
  peakConnectedCount: number;
  history: LiveConnectionSample[];
};

const metricsConnection = new HubConnectionBuilder()
  .withUrl(`${API_URL}/hubs/live`, { withCredentials: true })
  .withAutomaticReconnect()
  .build();

metricsConnection.on("LiveStats", (stats: LiveStatistics) => {
  setConnectedCount(stats.connectedCount);
  setPeakConnectedCount(stats.peakConnectedCount);
  setHistory(stats.history);
});

await metricsConnection.start();
```

El servidor emite `LiveStats` al conectar el administrador, cuando una conexión entra o sale del Hub normal `/hubs/chat`, al iniciar o terminar un live y una vez por minuto. Cada emisión contiene el estado completo para reemplazar los valores del panel, incluido el historial acumulado.

`connectedCount` cuenta conexiones activas al Hub normal del live `/hubs/chat` (por ejemplo, dos pestañas abiertas cuentan como dos conexiones), solo mientras haya un live activo. La conexión administrativa a `/hubs/live` no se cuenta. `peakConnectedCount` es el mayor número concurrente de conexiones a `/hubs/chat` durante el live actual. `history` agrega una muestra por minuto con hora UTC y cantidad de conexiones al Hub normal en ese momento. Cuando no hay live, el servidor envía `connectedCount: 0`, `peakConnectedCount: 0` e `history: []`; al crear otro live, los datos comienzan de nuevo.

El pico y el historial se guardan en memoria del proceso y se reinician cuando la API se reinicia. El Hub `/hubs/live` es solo el canal administrativo para recibir métricas; los clientes del live siguen conectándose a `/hubs/chat` como antes.
