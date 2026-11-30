// RNF-02, P-16: fps de cada minijuego en difícil, con la partida corriendo
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MoviMente.Gestures;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MoviMente.Games.Tests
{
    // Mide en el editor, que es más lento que el build: si aquí pasa, el build también.
    // Cada juego en difícil (más objetos y movimiento), después de la cuenta regresiva.
    public sealed class RendimientoTests
    {
        private const float WarmupSeconds = 1f;
        private const float MeasureSeconds = 20f;
        // docs/plan-de-pruebas.md P-16: 2 minutos en la escena más pesada.
        private const float LongMeasureSeconds = 120f;
        private const float TargetFps = 60f;
        private const float MinimumFps = 30f;

        private static readonly (string Id, string Scene)[] Games =
        {
            ("atrapa-lo-correcto", "Game_AtrapaLoCorrecto"),
            ("sigue-la-secuencia", "Game_SigueLaSecuencia"),
            ("corta-sin-fallar", "Game_CortaSinFallar"),
            ("equilibrio", "Game_Equilibrio"),
        };

        private sealed class Measurement
        {
            public string Game;
            public int Frames;
            public float AverageFps;
            public float OnePercentLowFps;
            public float WorstFps;
            public float AverageCpuMs;

            public override string ToString() => string.Format(CultureInfo.InvariantCulture,
                "{0,-20} {1,6:0} fps prom. | 1 % más lento {2,5:0} fps | peor cuadro {3,5:0} fps | CPU del juego {4,5:0.00} ms | {5} cuadros",
                Game, AverageFps, OnePercentLowFps, WorstFps, AverageCpuMs, Frames);
        }

        [UnityTest]
        public IEnumerator CadaMinijuegoEnDificil_Promedia60fps_YSuUnoPorCientoMasLentoNoBajaDe30()
        {
            var results = new List<Measurement>();
            foreach ((string id, string scene) in Games)
            {
                Measurement result = null;
                yield return Measure(id, scene, MeasureSeconds, m => result = m);
                results.Add(result);
            }

            Debug.Log(Report("RNF-02, 20 s por juego en difícil", results));
            foreach (Measurement m in results)
            {
                Assert.That(m.AverageFps, Is.GreaterThanOrEqualTo(TargetFps), m.ToString());
                Assert.That(m.OnePercentLowFps, Is.GreaterThanOrEqualTo(MinimumFps), m.ToString());
            }
        }

        // P-16, solo cuando se pide: dos minutos en la escena más pesada, que en la
        // medición de 20 s resultó Sigue la secuencia (menos fps promedio y en el 1 %).
        // El "nunca por debajo de 30" no se exige aquí: el editor mete cuadros lentos que
        // no son del juego (se ven en el registro con el tiempo del juego al lado). Eso
        // se comprueba en el build con el Profiler y el celular.
        [UnityTest, Explicit("Tarda dos minutos; se corre a pedido para el informe de RNF-02")]
        public IEnumerator EscenaMasPesada_DosMinutos()
        {
            (string id, string scene) = Games.First(g => g.Id == "sigue-la-secuencia");
            Measurement result = null;
            yield return Measure(id, scene, LongMeasureSeconds, m => result = m);

            Debug.Log(Report("RNF-02, P-16: 2 minutos en difícil", new[] { result }));
            Assert.That(result.AverageFps, Is.GreaterThanOrEqualTo(TargetFps), result.ToString());
            Assert.That(result.OnePercentLowFps, Is.GreaterThanOrEqualTo(MinimumFps), result.ToString());
        }

        private static IEnumerator Measure(string id, string scene, float seconds, Action<Measurement> done)
        {
            if (CoreSystems.Instance == null)
            {
                yield return SceneManager.LoadSceneAsync(MinigameRegistry.MenuSceneName);
                yield return null;
            }
            CoreSystems.Instance.Launch(new GameLaunch(id, scene, Difficulty.Hard));
            for (int i = 0; i < 600 && (SceneManager.GetActiveScene().name != scene || CoreSystems.Instance.Runner.Session == null); i++)
                yield return null;

            GameSession session = CoreSystems.Instance.Runner.Session;
            Assert.That(session?.Definition.Id, Is.EqualTo(id), $"no cargó {scene}");
            Assert.That(session.Difficulty, Is.EqualTo(Difficulty.Hard));

            // Sin servidor no hay mando: se simula que llegó y que confirmó.
            session.SetPadConnected(1, true);
            session.BeginCountdown();
            while (session.State != GameState.Playing) yield return null;
            yield return new WaitForSecondsRealtime(WarmupSeconds);

            var frames = new List<float>();
            var cpu = new List<double>();
            var slow = new List<string>();
            using ProfilerRecorder playerLoop = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "PlayerLoop");
            float nextSwing = 0f;
            for (float elapsed = 0f; elapsed < seconds; elapsed += Time.unscaledDeltaTime)
            {
                yield return null;
                frames.Add(Time.unscaledDeltaTime);
                double cpuMs = playerLoop.Valid ? playerLoop.LastValue / 1e6 : 0;
                if (cpuMs > 0) cpu.Add(cpuMs);
                // Cuadros por debajo de 30 fps: cuándo y si el tiempo fue del juego o de afuera.
                if (Time.unscaledDeltaTime > 1f / MinimumFps)
                    slow.Add(string.Format(CultureInfo.InvariantCulture, "{0:0.0} s: {1:0} ms (juego {2:0.0} ms)",
                        elapsed, Time.unscaledDeltaTime * 1000f, cpuMs));
                // En Corta se corta seguido: los cortes son lo que más dibuja (mitades y jugo).
                if (id == "corta-sin-fallar" && elapsed >= nextSwing)
                {
                    session.HandleGesture(new GestureEvent(1, GestureType.Swing, 1f, 0));
                    nextSwing = elapsed + 0.4f;
                }
            }

            if (slow.Count > 0) Debug.Log($"RNF-02 {id}: cuadros lentos\n" + string.Join("\n", slow));
            frames.Sort();
            float p99 = frames[Mathf.Clamp(Mathf.CeilToInt(frames.Count * 0.99f) - 1, 0, frames.Count - 1)];
            done(new Measurement
            {
                Game = id,
                Frames = frames.Count,
                AverageFps = frames.Count / frames.Sum(),
                OnePercentLowFps = 1f / p99,
                WorstFps = 1f / frames[frames.Count - 1],
                AverageCpuMs = cpu.Count > 0 ? (float)cpu.Average() : float.NaN,
            });
        }

        private static string Report(string title, IEnumerable<Measurement> results) =>
            $"{title} — {SystemInfo.processorType} | {SystemInfo.graphicsDeviceName} | " +
            $"{Screen.width}×{Screen.height} | vSync {QualitySettings.vSyncCount}\n" +
            string.Join("\n", results.Select(r => r.ToString()));
    }
}
