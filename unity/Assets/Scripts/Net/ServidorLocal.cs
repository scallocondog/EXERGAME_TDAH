// RF-01: en el juego instalado, el servidor de salas viene al lado del .exe
// (servidor/, ver docs/build-windows.md) y lo arranca el juego: un doble clic y listo.
// En el editor no hace nada: el equipo levanta el servidor con npm run dev.
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace MoviMente.Net
{
    public static class ServidorLocal
    {
        // El mismo puerto de ServerConnection: si ya responde, hay un servidor levantado.
        private const int PuertoUnity = 3444;
        private const string ArchivoIp = "ip.txt";

        private static readonly object Cerrojo = new object();
        private static Process proceso;
        private static StreamWriter log;

        // Certificados, ip.txt y servidor.log: %LOCALAPPDATA%\MoviMente. Archivos de
        // programa es de solo lectura para el jugador.
        public static string CarpetaDatos =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MoviMente");

        // Lo antes posible, mientras se ve la pantalla de inicio de Unity: Node tarda
        // unos segundos en levantar, y ServerConnection reintenta hasta que responde.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void ArrancarEnElBuild()
        {
            if (Application.platform != RuntimePlatform.WindowsPlayer) return;
            try
            {
                Arrancar(Path.Combine(Path.GetDirectoryName(Application.dataPath), "servidor"));
            }
            catch (Exception e)
            {
                Debug.LogError($"[Servidor] no arrancó: {e}");
            }
        }

        private static void Arrancar(string carpeta)
        {
            string node = Path.Combine(carpeta, "node", "node.exe");
            string entrada = Path.Combine(carpeta, "server", "src", "index.js");
            if (!File.Exists(node) || !File.Exists(entrada))
            {
                Debug.Log($"[Servidor] no hay servidor en {carpeta}: se espera uno ya levantado");
                return;
            }
            if (PuertoResponde(PuertoUnity))
            {
                Debug.Log($"[Servidor] el puerto {PuertoUnity} ya responde: se usa ese servidor");
                return;
            }

            Directory.CreateDirectory(CarpetaDatos);
            // Solo el node.exe que viene con el juego, por ruta absoluta: nada del PATH.
            var info = new ProcessStartInfo(node, $"\"{entrada}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
                WorkingDirectory = Path.Combine(carpeta, "server"),
            };
            info.EnvironmentVariables["CERT_DIR"] = Path.Combine(CarpetaDatos, "certs");
            info.EnvironmentVariables["CERT_RENEW"] = "1";
            info.EnvironmentVariables["MOVIMENTE_PARENT_PID"] = Process.GetCurrentProcess().Id.ToString();
            string ip = IpFija(LeerSiExiste(Path.Combine(CarpetaDatos, ArchivoIp)));
            if (ip != null) info.EnvironmentVariables["HOST_IP"] = ip;

            log = new StreamWriter(Path.Combine(CarpetaDatos, "servidor.log"), false, new UTF8Encoding(false))
            {
                AutoFlush = true,
            };
            proceso = new Process { StartInfo = info, EnableRaisingEvents = true };
            // La salida se lee siempre: con el búfer lleno, Node se quedaría trabado.
            proceso.OutputDataReceived += (_, e) => Escribir(e.Data);
            proceso.ErrorDataReceived += (_, e) => Escribir(e.Data);
            proceso.Exited += (_, __) => Escribir("[el servidor terminó]");
            proceso.Start();
            proceso.BeginOutputReadLine();
            proceso.BeginErrorReadLine();
            Application.quitting += Detener;
            Debug.Log($"[Servidor] arrancado (PID {proceso.Id}){(ip != null ? $" con HOST_IP {ip}" : "")}");
        }

        // ip.txt fija la IP del QR cuando la PC tiene varias (por ejemplo, Wi-Fi y
        // punto de acceso). Vale la primera línea si es una IPv4; si no, null.
        public static string IpFija(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return null;
            string primera = texto.Split('\n')[0].Trim();
            return IPAddress.TryParse(primera, out IPAddress ip) && ip.AddressFamily == AddressFamily.InterNetwork
                ? ip.ToString()
                : null;
        }

        private static string LeerSiExiste(string ruta) => File.Exists(ruta) ? File.ReadAllText(ruta) : null;

        private static bool PuertoResponde(int puerto)
        {
            try
            {
                using (var cliente = new TcpClient())
                {
                    return cliente.ConnectAsync(IPAddress.Loopback, puerto).Wait(300) && cliente.Connected;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void Escribir(string linea)
        {
            if (linea == null) return;
            lock (Cerrojo) log?.WriteLine(linea);
        }

        private static void Detener()
        {
            try
            {
                if (proceso != null && !proceso.HasExited) proceso.Kill();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Servidor] no se pudo cerrar: {e.Message}");
            }
            lock (Cerrojo)
            {
                log?.Dispose();
                log = null;
            }
        }
    }
}
