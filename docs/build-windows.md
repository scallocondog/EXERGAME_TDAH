# Build de Windows e instalador

Cómo se arma `MoviMente-Setup-<versión>.exe` y cómo se juega con él. Es un solo
instalador: trae el juego, el servidor de salas y su propio Node.js. Quien lo
instala no necesita Node, Unity ni `npm`. Al abrir el juego, el servidor arranca
solo y **nada sale a internet**: el celular entra a la PC por la Wi-Fi local,
igual que en desarrollo ([arquitectura.md](arquitectura.md)).

---

## 1. Qué se entrega

| Pide el curso | Qué es en MoviMente |
| --- | --- |
| `.exe` | El instalador de Windows (este documento) |
| `.apk` | No hace falta: el mando es una página web que abre el navegador del celular al escanear el QR |
| Link de ejecución | No hay un link público. El link es el del QR (`https://<IP de la PC>:3443/?room=XXXX`) y solo funciona en la misma red |

El instalador va al Release de GitHub o a Drive, no al repo (`instalador/salida/`
está en `.gitignore`).

---

## 2. Cómo se arma

Requisitos en la PC que arma:

- Unity 6000.3.24f1 con el módulo de Windows (backend Mono, el que viene por defecto).
- Node.js 20 o más en el `PATH`, o la ruta a otro `node.exe` en `MOVIMENTE_NODE`.
  Ese `node.exe` es el que viaja en el instalador.
- `npm install` hecho en `server/`: se copia su `node_modules`.
- [Inno Setup 6](https://jrsoftware.org/isdl.php).

Con el editor de Unity **cerrado**:

```powershell
powershell -ExecutionPolicy Bypass -File instalador\construir.ps1
```

Con el editor abierto: menú **MoviMente → Construir para Windows**, y después:

```powershell
powershell -ExecutionPolicy Bypass -File instalador\construir.ps1 -SinUnity
```

El script hace tres cosas:

1. **Build de Unity** en `unity/Builds/Windows/`, con todas las escenas del build
   menos `Diagnostico`. Si Unity no está en `D:\Unity\Editors\<versión>`, se pasa
   la ruta con `-Unity` o con `MOVIMENTE_UNITY`.
2. **Copia el servidor** al lado del juego, en `servidor/`. Copia `server/src`
   sin los `*.test.js`, `node_modules`, el mando (`controller/public`) y `node.exe`.
   Nunca copia certificados ni `.env`, y el script se detiene si encuentra uno.
3. **Instalador** con Inno Setup: `instalador/salida/MoviMente-Setup-<versión>.exe`.
   La versión sale de *Player Settings → Version* (`bundleVersion`).

Hoy el instalador pesa unos 51 MB y el juego instalado ocupa unos 210 MB. La mitad
es `servidor/`: `node.exe` y las dependencias del servidor.

Cuidados al commitear después de un build:

- El build reescribe algunos assets de configuración, como `DefaultVolumeProfile`,
  `PC_RPAsset`, `UniversalRenderPipelineGlobalSettings` y `ProjectSettings.asset`.
  Esos cambios no se commitean.
- Si cambia la versión de Node, hay que reemplazar `instalador/licencias/Node.js.txt`
  por el `LICENSE` de esa versión. Hoy es la v24.13.1.

---

## 3. Cómo se instala y se juega

Para quien recibe el `.exe`:

1. **Instalar.** Windows avisa que el instalador no está firmado ("Windows protegió
   su PC"): **Más información → Ejecutar de todas formas**.
   - Pide permiso de administrador. Hace falta para abrir el puerto 3443 en el
     firewall: sin eso, el celular no llega a la PC.
2. **Abrir MoviMente.** La PC y el celular tienen que estar en la **misma red Wi-Fi**.
3. **Escanear el QR** con la cámara del celular.
4. **Aceptar el certificado** la primera vez. Es autofirmado y es lo que permite al
   navegador entregar los sensores (RNF-04):
   - **Android (Chrome):** *Configuración avanzada → Acceder a 192.168.x.x (no seguro)*.
   - **iPhone (Safari):** *Mostrar detalles → visitar este sitio web* y confirmar.
5. **Activar sensores** en el mando y jugar.

Desinstalar (desde *Configuración → Aplicaciones*) borra:

- el juego;
- la regla del firewall;
- el certificado y el log del servidor.

Los puntajes y el progreso se quedan en el registro de Windows
(`HKCU\Software\Kinesis\MoviMente`).

---

## 4. Cómo funciona por dentro

```mermaid
flowchart LR
  J[MoviMente.exe] -->|arranca y vigila| N[servidor/node/node.exe<br/>server/src/index.js]
  J -->|ws 127.0.0.1:3444| N
  C[Celular] -->|https :3443<br/>regla del firewall| N
```

- **Quién arranca el servidor:** `unity/Assets/Scripts/Net/ServidorLocal.cs`,
  al cargar el juego, mientras se ve la pantalla de inicio de Unity.
  - Solo en el juego compilado para Windows. En el editor no hace nada: ahí se usa
    `npm run dev`.
  - Si el puerto 3444 ya responde, usa ese servidor y no arranca otro. Así el
    `.exe` también funciona con el servidor de desarrollo levantado.
- **Quién lo cierra:** el juego, al salir. Si el juego se cae, el servidor lo nota
  en 2 s (`MOVIMENTE_PARENT_PID`) y se cierra solo: no queda un `node.exe` huérfano
  ocupando el puerto.
- **Puertos:**
  - 3443 es el mando y está abierto a la red.
  - 3444 es Unity y solo escucha en `127.0.0.1`.
- **Archivos de la PC** en `%LOCALAPPDATA%\MoviMente\`. *Archivos de programa* es
  de solo lectura para el jugador, así que todo lo que se escribe va ahí:

  | Archivo | Qué es |
  | --- | --- |
  | `certs\` | Certificado del servidor. Se genera solo la primera vez (`server/src/certificate.js`) |
  | `servidor.log` | Salida del servidor de la última partida, con la URL del QR |
  | `ip.txt` | Opcional: fija la IP del QR (ver abajo) |

- **Certificado:**
  - Cubre `localhost`, `127.0.0.1` y la IP de la PC en la red.
  - Dura un año.
  - Se regenera solo si cambia la IP o si le quedan menos de 7 días.
  - Cada vez que se regenera, el celular vuelve a pedir que se acepte.
- **Log del juego:** `%USERPROFILE%\AppData\LocalLow\Kinesis\MoviMente\Player.log`
  (líneas `[Servidor]` y `[Net]`).

---

## 5. Problemas comunes

| Síntoma | Causa probable | Qué hacer |
| --- | --- | --- |
| El celular no abre la página del QR | No están en la misma red, o la red aísla a los dispositivos entre sí (pasa en Wi-Fi de universidades) | Usar el **punto de acceso** de la laptop o del celular (abajo) |
| El QR muestra una IP que no es la de la Wi-Fi | La PC tiene varias redes (Ethernet, VPN, máquinas virtuales) | Fijar la IP con `ip.txt` (abajo) |
| Tampoco abre con el punto de acceso | Falta la regla del firewall: el juego se copió a mano en vez de instalarse | Reinstalar con el instalador |
| Los sensores no responden | No se aceptó el certificado, o en iPhone falta tocar "Activar sensores" | Repetir el paso 4 de la sección 3 |
| No aparece el código ni el QR de la sala | El servidor no arrancó | Leer `%LOCALAPPDATA%\MoviMente\servidor.log` |
| Los niveles aparecen bloqueados | El juego instalado guarda su propio progreso, aparte del editor | Es lo esperado: se desbloquean jugando |

**Fijar la IP del QR.** Ver la IP de la Wi-Fi con `ipconfig` y escribirla, sola en la
primera línea, en `%LOCALAPPDATA%\MoviMente\ip.txt`. Después, reiniciar el juego.
Para volver a la detección automática, borrar el archivo.

**Punto de acceso de Windows** (*Configuración → Red e Internet → Zona con
cobertura inalámbrica móvil*): el celular se conecta a la red de la laptop. La IP de
la laptop en esa red suele ser `192.168.137.1`: si el QR muestra otra, se fija esa
en `ip.txt`.

**Punto de acceso del celular:** la laptop se conecta a la red del celular y el QR
ya sale con la IP correcta.
