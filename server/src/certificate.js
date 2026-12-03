// RNF-04: el mando necesita HTTPS para que el navegador entregue los sensores.
// Para una IP de red local no hay certificado de confianza posible: si falta, el
// servidor genera uno autofirmado con las IP de la PC (el celular lo acepta una
// vez). Con renew, también lo rehace si la IP actual no está en él o si está por
// vencer: lo usa el instalador, donde la PC cambia de red (Wi-Fi, punto de acceso).
import { X509Certificate } from 'node:crypto';
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import selfsigned from 'selfsigned';

const DAY_MS = 24 * 60 * 60 * 1000;
// iOS no acepta certificados de servidor de más de 825 días; uno al año sobra.
const VALID_DAYS = 365;
const RENEW_BEFORE_MS = 7 * DAY_MS;

export function readCredentials(dir) {
  const keyPath = join(dir, 'key.pem');
  const certPath = join(dir, 'cert.pem');
  if (!existsSync(keyPath) || !existsSync(certPath)) return null;
  return { key: readFileSync(keyPath, 'utf8'), cert: readFileSync(certPath, 'utf8') };
}

// true si el certificado sigue vigente una semana más y nombra esa IP.
export function coversHost(certPem, ip, now = Date.now()) {
  let cert;
  try {
    cert = new X509Certificate(certPem);
  } catch {
    return false;
  }
  if (Date.parse(cert.validTo) - now < RENEW_BEFORE_MS) return false;
  return cert.checkIP(ip) !== undefined;
}

// hostIp es la IP del QR; ips, todas las de la PC: así cambiar entre el Wi-Fi y el
// punto de acceso no obliga a rehacerlo.
// Devuelve { key, cert, generated }.
export async function ensureCredentials(dir, { hostIp, ips = [], renew = false, now = Date.now() }) {
  const existing = readCredentials(dir);
  if (existing && (!renew || coversHost(existing.cert, hostIp, now))) {
    return { ...existing, generated: false };
  }

  const addresses = [...new Set(['127.0.0.1', hostIp, ...ips].filter(Boolean))];
  const pems = await selfsigned.generate([{ name: 'commonName', value: 'MoviMente' }], {
    keySize: 2048,
    algorithm: 'sha256',
    notBeforeDate: new Date(now - 60 * 1000),
    notAfterDate: new Date(now + VALID_DAYS * DAY_MS),
    extensions: [
      { name: 'basicConstraints', cA: false },
      { name: 'keyUsage', digitalSignature: true, keyEncipherment: true, critical: true },
      { name: 'extKeyUsage', serverAuth: true },
      {
        name: 'subjectAltName',
        altNames: [{ type: 2, value: 'localhost' }, ...addresses.map((ip) => ({ type: 7, ip }))],
      },
    ],
  });

  mkdirSync(dir, { recursive: true });
  writeFileSync(join(dir, 'key.pem'), pems.private, { mode: 0o600 });
  writeFileSync(join(dir, 'cert.pem'), pems.cert);
  return { key: pems.private, cert: pems.cert, generated: true };
}
