// RF-14: la escena real de Equilibrio corre una partida sin servidor
using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MoviMente.Games.Equilibrio.Tests
{
    public sealed class EquilibrioSceneTests
    {
        [UnityTest]
        public IEnumerator LaEscenaDibujaLaBandada_YCadaAroSeCuentaAlLlegar()
        {
            yield return SceneManager.LoadSceneAsync("Game_Equilibrio");
            yield return null;

            GameSession session = CoreSystems.Instance.Runner.Session;
            Assert.That(session, Is.Not.Null);
            Assert.That(session.Definition.Id, Is.EqualTo(EquilibrioGame.Id));
            Assert.That(GameObject.Find("Guía"), Is.Not.Null);
            for (int i = 0; i < EquilibrioRules.BoidCount; i++)
                Assert.That(GameObject.Find($"Pez {i}"), Is.Not.Null, $"falta el pez {i}");

            // Sin servidor no hay mando: se simula que llegó y que confirmó.
            int trials = 0;
            session.TrialReported += _ => trials++;
            session.SetPadConnected(EquilibrioRules.PlayerSlot, true);
            session.BeginCountdown();

            yield return WaitUntil(() => GameObject.Find("Aro 0") != null, "aparece el primer aro", 10f);
            yield return WaitUntil(() => trials > 0, "el aro llega a la bandada y se cuenta", 15f);
            yield return new WaitForSeconds(0.5f);
            Assert.That(GameObject.Find("Aro 0"), Is.Null, "el aro contado se va de la escena");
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
