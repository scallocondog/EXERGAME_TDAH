// RNF-04: certificado autofirmado para la página del mando
import assert from 'node:assert/strict';
import { X509Certificate } from 'node:crypto';
import { mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { createServer, request } from 'node:https';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { after, test } from 'node:test';
import { coversHost, ensureCredentials, readCredentials } from './certificate.js';

const dirs = [];
function tempDir() {
  const dir = mkdtempSync(join(tmpdir(), 'movimente-cert-'));
  dirs.push(dir);
  return dir;
}
after(() => dirs.forEach((dir) => rmSync(dir, { recursive: true, force: true })));

test('sin certificado genera uno con las IP de la PC y lo guarda', async () => {
  const dir = tempDir();
  const result = await ensureCredentials(dir, { hostIp: '192.168.1.10', ips: ['192.168.137.1'] });

  assert.equal(result.generated, true);
  assert.deepEqual(readCredentials(dir), { key: result.key, cert: result.cert });
  const cert = new X509Certificate(result.cert);
  assert.equal(cert.checkIP('192.168.1.10'), '192.168.1.10');
  assert.equal(cert.checkIP('192.168.137.1'), '192.168.137.1');
  assert.equal(cert.checkIP('127.0.0.1'), '127.0.0.1');
  assert.match(cert.keyUsage.join(','), /1\.3\.6\.1\.5\.5\.7\.3\.1/); // serverAuth, lo pide iOS
});

test('si ya hay uno, lo reusa aunque no nombre la IP (los de mkcert del equipo)', async () => {
  const dir = tempDir();
  const first = await ensureCredentials(dir, { hostIp: '192.168.1.10' });
  const second = await ensureCredentials(dir, { hostIp: '10.0.0.5' });
  assert.equal(second.generated, false);
  assert.equal(second.cert, first.cert);
});

test('con renew lo rehace si cambió la IP, y lo reusa si sigue igual', async () => {
  const dir = tempDir();
  const first = await ensureCredentials(dir, { hostIp: '192.168.1.10', renew: true });
  const same = await ensureCredentials(dir, { hostIp: '192.168.1.10', renew: true });
  assert.equal(same.generated, false);

  const moved = await ensureCredentials(dir, { hostIp: '10.0.0.5', renew: true });
  assert.equal(moved.generated, true);
  assert.notEqual(moved.cert, first.cert);
  assert.equal(readFileSync(join(dir, 'cert.pem'), 'utf8'), moved.cert);
});

test('con renew lo rehace cuando le falta menos de una semana', async () => {
  const dir = tempDir();
  const { cert } = await ensureCredentials(dir, { hostIp: '192.168.1.10' });
  const in360Days = Date.now() + 360 * 24 * 60 * 60 * 1000;
  assert.equal(coversHost(cert, '192.168.1.10'), true);
  assert.equal(coversHost(cert, '192.168.1.10', in360Days), false);
});

test('un archivo dañado no cuenta como certificado', () => {
  assert.equal(coversHost('no es un certificado', '127.0.0.1'), false);
});

test('el certificado sirve para una conexión HTTPS de verdad', async () => {
  const { key, cert } = await ensureCredentials(tempDir(), { hostIp: '127.0.0.1' });
  const server = createServer({ key, cert }, (req, res) => res.end('ok'));
  await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
  try {
    const body = await new Promise((resolve, reject) => {
      const req = request(
        { host: '127.0.0.1', port: server.address().port, path: '/', ca: cert },
        (res) => {
          let data = '';
          res.on('data', (chunk) => (data += chunk));
          res.on('end', () => resolve(data));
        },
      );
      req.on('error', reject);
      req.end();
    });
    // Con el propio certificado como CA, Node valida la cadena y que nombre 127.0.0.1.
    assert.equal(body, 'ok');
  } finally {
    server.close();
  }
});
