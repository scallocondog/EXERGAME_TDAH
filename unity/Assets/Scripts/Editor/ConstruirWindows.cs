// Build de Windows para la entrega: el juego y, al lado, el servidor con su propio
// Node, listo para empaquetar con instalador/MoviMente.iss (docs/build-windows.md).
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MoviMente.EditorTools
{
    public static class ConstruirWindows
    {
        // Rutas relativas a la carpeta del proyecto de Unity (Builds/ está en .gitignore).
        public const string Carpeta = "Builds/Windows";
        private const string Exe = "MoviMente.exe";
        private const string Resultado = "Builds/ultimo-build.txt";

        // La escena de diagnóstico es para el equipo, no para la entrega.
        private static readonly string[] EscenasFuera = { "Assets/Scenes/Diagnostico.unity" };

        // Del servidor solo va lo que corre: nada de pruebas ni certificados de esta PC.
        private static readonly string[] CarpetasFuera = { "certs", "tests", ".bin" };

        [MenuItem("MoviMente/Construir para Windows")]
        public static void Construir()
        {
            string texto;
            bool ok = false;
            try
            {
                string[] escenas = EditorBuildSettings.scenes
                    .Where(s => s.enabled && !EscenasFuera.Contains(s.path))
                    .Select(s => s.path)
                    .ToArray();

                if (Directory.Exists(Carpeta)) Directory.Delete(Carpeta, true);
                BuildReport reporte = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = escenas,
                    locationPathName = Path.Combine(Carpeta, Exe),
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None,
                });

                if (reporte.summary.result == BuildResult.Succeeded)
                {
                    CopiarServidor(Path.Combine(Carpeta, "servidor"));
                    ok = true;
                    texto = $"ok {DateTime.Now:s} {reporte.summary.totalSize / (1024 * 1024)} MB " +
                            $"{reporte.summary.totalTime.TotalSeconds:0} s escenas={string.Join(",", escenas)}";
                }
                else
                {
                    texto = $"error {DateTime.Now:s} {reporte.summary.result} errores={reporte.summary.totalErrors}";
                }
            }
            catch (Exception e)
            {
                texto = $"error {DateTime.Now:s} {e}";
            }

            Directory.CreateDirectory(Path.GetDirectoryName(Resultado));
            File.WriteAllText(Resultado, texto);
            Debug.Log($"[Build] {texto}");
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        // servidor/
        // ├── node/node.exe       el Node de esta PC (o el de MOVIMENTE_NODE)
        // ├── server/             src sin pruebas, package.json y node_modules
        // └── controller/public/  la página del mando; server/src la busca en ../../controller/public
        private static void CopiarServidor(string destino)
        {
            string repo = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            string server = Path.Combine(repo, "server");

            CopiarCarpeta(Path.Combine(server, "src"), Path.Combine(destino, "server", "src"));
            CopiarCarpeta(Path.Combine(server, "node_modules"), Path.Combine(destino, "server", "node_modules"));
            File.Copy(Path.Combine(server, "package.json"), Path.Combine(destino, "server", "package.json"));
            CopiarCarpeta(Path.Combine(repo, "controller", "public"), Path.Combine(destino, "controller", "public"));

            string node = BuscarNode();
            Directory.CreateDirectory(Path.Combine(destino, "node"));
            File.Copy(node, Path.Combine(destino, "node", "node.exe"));
        }

        private static void CopiarCarpeta(string origen, string destino)
        {
            if (!Directory.Exists(origen)) throw new DirectoryNotFoundException(origen);
            Directory.CreateDirectory(destino);
            foreach (string archivo in Directory.GetFiles(origen))
            {
                string nombre = Path.GetFileName(archivo);
                if (nombre.EndsWith(".test.js", StringComparison.OrdinalIgnoreCase)) continue;
                if (nombre.EndsWith(".pem", StringComparison.OrdinalIgnoreCase)) continue;
                File.Copy(archivo, Path.Combine(destino, nombre));
            }
            foreach (string carpeta in Directory.GetDirectories(origen))
            {
                string nombre = Path.GetFileName(carpeta);
                if (CarpetasFuera.Contains(nombre)) continue;
                CopiarCarpeta(carpeta, Path.Combine(destino, nombre));
            }
        }

        // MOVIMENTE_NODE manda; si no, el node.exe que esté en el PATH.
        private static string BuscarNode()
        {
            string elegido = Environment.GetEnvironmentVariable("MOVIMENTE_NODE");
            if (!string.IsNullOrEmpty(elegido) && File.Exists(elegido)) return elegido;

            string path = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string carpeta in path.Split(Path.PathSeparator))
            {
                if (string.IsNullOrWhiteSpace(carpeta)) continue;
                string candidato = Path.Combine(carpeta.Trim('"'), "node.exe");
                if (File.Exists(candidato)) return candidato;
            }
            throw new FileNotFoundException("No se encontró node.exe: instala Node 20+ o fija MOVIMENTE_NODE.");
        }
    }
}
