# certs — certificados HTTPS locales

**Nada de esta carpeta se commitea** salvo este README. Cada integrante tiene
los suyos en su máquina (RNF-04).

Si la carpeta está vacía, el servidor genera al arrancar un certificado
autofirmado para `localhost`, `127.0.0.1` y la IP de la LAN
(`server/src/certificate.js`). Lo guarda acá como `key.pem` y `cert.pem` y lo
reutiliza en los arranques siguientes. Si cambia la IP de la PC, se borran
los dos archivos y el servidor genera otros. El juego instalado los guarda en
`%LOCALAPPDATA%\MoviMente\certs` y los renueva solo
([docs/build-windows.md](../../docs/build-windows.md)).

Opción sin advertencia en el navegador de la PC, con `mkcert` (genera un certificado
que el sistema ya confía):

```bash
mkcert -install
mkcert -key-file key.pem -cert-file cert.pem 192.168.1.10 localhost
```

Reemplazar `192.168.1.10` por la IP de la PC en la red Wi-Fi donde se juega.

Con el certificado autofirmado el celular mostrará una advertencia la primera
vez; se acepta y queda. Es normal en red local y hay que mencionarlo en las
instrucciones de la demo.
