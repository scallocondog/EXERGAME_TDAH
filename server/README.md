# server — Node.js + Socket.io

Dueños: **Piero Mejía** (`rooms/`, `relay/`) y **Misael Marrón** (`validation/`,
`certs/`).
Requisitos: RF-01, RF-04, RF-07, RF-20; RNF-01, RNF-03, RNF-04, RNF-07.

Empareja el mando con el juego y retransmite los datos de movimiento. Sirve
también la página del mando por HTTPS.

## Estructura prevista

```
server/
├── src/
│   ├── index.js          arranque: HTTPS + Express + Socket.io, imprime URL y QR
│   ├── certificate.js    certificado autofirmado si no hay uno (RNF-04)
│   ├── rooms/            códigos de sala, emparejamiento, slots 1 y 2 (RF-01, RF-20)
│   ├── relay/            retransmisión mando ↔ Unity, canales Socket.io y /unity, desconexión (RF-04, RF-07)
│   └── validation/       rangos, frecuencia, mensajes malformados
└── certs/                certificados locales (NO se commitean)
```

## Cómo levantarlo

```bash
cd server
npm install
npm run dev      # reinicia solo al guardar
npm test         # pruebas de salas, relay y Socket.io
```

Variables opcionales:

| Variable | Por defecto | Para qué |
| --- | --- | --- |
| `PORT` | `3443` | Puerto HTTPS del servidor (mando y red local) |
| `UNITY_PORT` | `3444` | Puerto local de Unity: solo `127.0.0.1`, sin certificado |
| `HOST_IP` | primera IP privada detectada | IP que va en la URL del QR; fijarla si la PC tiene varias (VPN, VirtualBox) |
| `CERT_DIR` | `server/certs/` | Carpeta del certificado |
| `CERT_RENEW` | — | Con `1`, rehace el certificado si no cubre `HOST_IP` o le quedan menos de 7 días |
| `MOVIMENTE_PARENT_PID` | — | PID del juego: si ese proceso termina, el servidor se cierra solo |

Las tres últimas las pone el juego instalado al arrancar su servidor
([docs/build-windows.md](../docs/build-windows.md)); en desarrollo no hacen falta.

Sin `certs/key.pem` y `certs/cert.pem`, genera un certificado autofirmado y lo
guarda ahí. Solo si no puede leerlo ni crearlo arranca por HTTP y avisa: sirve
para probar con Unity en la misma PC, pero el celular no entregará los sensores.

Cada vez que el juego crea una sala, la terminal imprime la URL y el QR. Unity
puede descargar el QR como imagen en `GET /qr/<código>` (404 si la sala no existe).

## Transporte

Dos canales con el mismo JSON de [protocolo-ws.md](../docs/protocolo-ws.md) y
el mismo relay:

- **Mando:** Socket.io en `PORT` (HTTPS), un solo evento: `message`
  (`socket.send(obj)`).
- **Unity:** WebSocket puro en `ws://127.0.0.1:3444/unity` (un JSON por frame de
  texto). Unity corre en la misma PC que el servidor, así que va por loopback:
  no necesita confiar en ningún certificado y el puerto no queda abierto a la
  red. Si Unity se atrasa, los `motion` viejos se descartan en vez de acumularse.
  `/unity` también existe en `PORT` para quien necesite conectarse desde otra
  máquina (por `wss://`, confiando en el certificado de mkcert).

El rol de cada conexión lo decide su primer mensaje: `create_room` → juego,
`join` → mando.

## Reglas

- El servidor **no interpreta gestos** ni guarda estado de juego: valida,
  empareja y retransmite.
- Todo mensaje inválido se descarta y se registra; **nunca llega a Unity**.
- Throttling a 80 Hz por mando.
- Un mando sin mensajes por 2 s se considera desconectado (RF-07).
- Sin base de datos, sin login, sin datos personales (RNF-04).

## HTTPS local

Los navegadores solo entregan los sensores por HTTPS. Cada integrante tiene su
certificado en `certs/`: el que genera el servidor o uno de mkcert (ver
[certs/README.md](certs/README.md)). No se commitean. El celular mostrará una advertencia la primera vez: es esperable en
red local.

Contrato de mensajes: [../docs/protocolo-ws.md](../docs/protocolo-ws.md)
