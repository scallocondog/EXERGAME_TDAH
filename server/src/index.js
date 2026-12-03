// RF-01, RF-04: arranque del servidor (HTTPS + Express + Socket.io + WebSocket de Unity)
import { createServer as createHttpServer } from 'node:http';
import { createServer as createHttpsServer } from 'node:https';
import { fileURLToPath } from 'node:url';
import express from 'express';
import QRCode from 'qrcode';
import { Server } from 'socket.io';
import { ensureCredentials } from './certificate.js';
import { findLanAddresses, findRoutedAddress, pickHostAddress } from './lan-address.js';
import { Relay } from './relay/relay.js';
import { attachSocketIo } from './relay/socketio-transport.js';
import { attachUnityWebSocket, UNITY_WS_PATH } from './relay/ws-transport.js';
import { RoomRegistry } from './rooms/room-registry.js';
import { createValidator, RateLimiter } from './validation/index.js';

const PORT = Number(process.env.PORT ?? 3443);
const UNITY_PORT = Number(process.env.UNITY_PORT ?? 3444);
const SWEEP_INTERVAL_MS = 250;
// El juego instalado no puede escribir en Archivos de programa: pasa una carpeta
// del usuario en CERT_DIR (docs/build-windows.md).
const CERT_DIR = process.env.CERT_DIR ?? fileURLToPath(new URL('../certs/', import.meta.url));
const CONTROLLER_DIR = fileURLToPath(new URL('../../controller/public/', import.meta.url));

watchParentProcess(Number(process.env.MOVIMENTE_PARENT_PID));

const lanAddresses = findLanAddresses();
const hostIp = process.env.HOST_IP || pickHostAddress(lanAddresses, await findRoutedAddress()) || '127.0.0.1';
const credentials = await loadCredentials();
const origin = `${credentials ? 'https' : 'http'}://${hostIp}:${PORT}`;
const joinUrl = (room) => `${origin}/?room=${room}`;

const registry = new RoomRegistry();
const rateLimiter = new RateLimiter();
const validate = createValidator({ rateLimiter });
const relay = new Relay({ registry, joinUrl, validate, onRoomCreated: printRoomQr });

const app = express();
app.use(express.static(CONTROLLER_DIR));

// Unity descarga aquí la imagen del QR para mostrarla en pantalla (RF-01).
app.get('/qr/:room', async (req, res) => {
  const room = registry.getRoom(req.params.room);
  if (!room) return res.sendStatus(404);
  const png = await QRCode.toBuffer(joinUrl(room.code), { width: 512, margin: 1 });
  res.type('png').send(png);
});

const server = credentials ? createHttpsServer(credentials, app) : createHttpServer(app);
// destroyUpgrade: false para que Socket.io no corte el upgrade de /unity.
attachSocketIo(new Server(server, { destroyUpgrade: false }), relay);
attachUnityWebSocket(server, relay);

// Unity corre en la misma PC que el servidor: por loopback no necesita
// certificado ni queda un puerto sin cifrar abierto a la red.
const unityServer = createHttpServer(app);
attachUnityWebSocket(unityServer, relay);
unityServer.listen(UNITY_PORT, '127.0.0.1');

setInterval(() => relay.sweep(), SWEEP_INTERVAL_MS);

server.listen(PORT, '0.0.0.0', () => {
  console.log(`MoviMente escuchando en ${origin}`);
  console.log(`Unity se conecta a ws://127.0.0.1:${UNITY_PORT}${UNITY_WS_PATH}`);
  if (!credentials) {
    console.warn(
      `AVISO: no se pudo leer ni crear el certificado en ${CERT_DIR}, se sirve por HTTP.\n` +
        '       El celular NO entregará los sensores sin HTTPS (ver server/certs/README.md).',
    );
  }
  if (lanAddresses.length > 1 && !process.env.HOST_IP) {
    const list = lanAddresses.map((a) => `${a.address} (${a.name})`).join(', ');
    console.log(`Varias IP detectadas: ${list}. Si el celular no conecta, fija HOST_IP.`);
  }
  console.log('Esperando que el juego cree una sala...');
});

// Los de mkcert del equipo se usan tal cual; si no hay, se genera uno (RNF-04).
// CERT_RENEW=1 además lo rehace cuando la IP cambia: lo pone el juego instalado.
async function loadCredentials() {
  try {
    const { key, cert, generated } = await ensureCredentials(CERT_DIR, {
      hostIp,
      ips: lanAddresses.map((a) => a.address),
      renew: process.env.CERT_RENEW === '1',
    });
    if (generated) console.log(`Certificado autofirmado nuevo en ${CERT_DIR} para ${hostIp}`);
    return { key, cert };
  } catch (error) {
    console.warn(`No se pudo preparar el certificado: ${error.message}`);
    return null;
  }
}

// El juego instalado lanza este servidor y pasa su PID: si el juego se cierra o
// se cae, el servidor se va con él y no deja los puertos ocupados.
function watchParentProcess(pid) {
  if (!Number.isInteger(pid) || pid <= 0) return;
  setInterval(() => {
    try {
      process.kill(pid, 0);
    } catch (error) {
      if (error.code === 'ESRCH') {
        console.log(`El juego (PID ${pid}) se cerró: se apaga el servidor.`);
        process.exit(0);
      }
    }
  }, 2000).unref();
}

async function printRoomQr(room, url) {
  const qr = await QRCode.toString(url, { type: 'terminal', small: true });
  console.log(`\nSala ${room} → ${url}\n${qr}`);
}
