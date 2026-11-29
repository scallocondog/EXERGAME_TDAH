// RF-12: la escena real de Sigue la secuencia corre una ronda sin servidor
using System;
using System.Collections;
using System.Linq;
using MoviMente.Gestures;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MoviMente.Games.SigueLaSecuencia.Tests
{
    public sealed class SecuenciaSceneTests
    {
        [UnityTest]
        public IEnumerator LaEscenaMuestraLaSecuencia_YRepetirlaSonAciertos()
        {
            yield return SceneManager.LoadSceneAsync("Game_SigueLaSecuencia");
            yield return null;

            GameSession session = CoreSystems.Instance.Runner.Session;
            Assert.That(session, Is.Not.Null);
            Assert.That(session.Definition.Id, Is.EqualTo(SigueLaSecuenciaGame.Id));
            foreach (string direction in new[] { "TiltLeft", "TiltRight", "TiltForward", "TiltBack" })
                Assert.That(GameObject.Find($"Panel {direction}"), Is.Not.Null, $"falta el panel {direction}");

            // Sin servidor no hay mando: se simula que llegó y que confirmó.
            int hits = 0;
            session.TrialReported += trial => hits += trial.Outcome == TrialOutcome.Hit ? 1 : 0;
            session.SetPadConnected(SigueLaSecuenciaRules.PlayerSlot, true);
            session.BeginCountdown();

            SecuenciaView view = UnityEngine.Object.FindFirstObjectByType<SecuenciaView>();
            yield return WaitUntil(() => view.Rules?.Phase == SequencePhase.Repeat, "termina de mostrar la secuencia", 20f);

            var sequence = view.Rules.Sequence.ToList();
            for (int i = 1; i <= sequence.Count; i++)
                Assert.That(GameObject.Find($"Paso {i}"), Is.Not.Null, $"falta el punto del paso {i}");

            foreach (GestureType step in sequence)
            {
                session.HandleGesture(new GestureEvent(SigueLaSecuenciaRules.PlayerSlot, step, 1f, 0));
                yield return null;
            }

            Assert.That(hits, Is.EqualTo(sequence.Count));
        }

        private static IEnumerator WaitUntil(Func<bool> condition, string what, float timeout)
        {
            for (float waited = 0f; waited < timeout; waited += Time.deltaTime)
            {
                if (condition()) yield break;
                yield return null;
            }
            Assert.Fail($"no pasó: {what}");
        }
    }
}
