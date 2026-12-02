// RF-08, RF-09, RF-19, CU-04, CU-05: el recorrido del menú con un mando simulado, sin servidor
using System;
using System.Collections;
using System.Linq;
using MoviMente.Net;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace MoviMente.Games.Tests
{
    public sealed class MenuFlowTests
    {
        private const string ActiveClass = "activa";
        private const string FocusClass = "foco";

        [UnityTest]
        public IEnumerator ConElMando_SeEligeJuegoYDificultad_YSeCargaEseJuegoConEsaDificultad()
        {
            yield return SceneManager.LoadSceneAsync(MinigameRegistry.MenuSceneName);
            yield return null;
            var mando = new MandoSimulado(CoreSystems.Instance);
            yield return mando.StopReconnecting();
            VisualElement menu = Root("Menu");
            Assert.That(Active(menu, "sala"), Is.True, "sin mando se ve la sala con el QR");

            mando.Connect();
            yield return WaitUntil(() => Active(menu, "juegos"), "con el mando se ve elegir juego");
            yield return mando.Calibrate();
            yield return mando.LearnDirection();
            yield return mando.MoveFocusToFirst(4);
            Assert.That(Focused(menu, "juego-atrapa-lo-correcto"), Is.True);

            for (int i = 0; i < 3; i++) yield return mando.MoveFocus(+1);
            Assert.That(Focused(menu, "juego-equilibrio"), Is.True, "inclinar mueve el foco de a una tarjeta");

            mando.Press(PadButton.Confirm);
            yield return WaitUntil(() => Active(menu, "dificultad"), "el botón entra a dificultad");
            Assert.That(menu.Q("dificultad").Q<Label>(className: "nombre-juego").text, Is.EqualTo("Equilibrio"));

            mando.Press(PadButton.Pause);
            yield return WaitUntil(() => Active(menu, "juegos"), "pausa vuelve a elegir juego");
            Assert.That(Focused(menu, "juego-equilibrio"), Is.True, "sin perder el juego que tenía foco");

            mando.Press(PadButton.Confirm);
            yield return WaitUntil(() => Active(menu, "dificultad"), "entra otra vez a dificultad");
            Difficulty chosen = FocusedLevel(menu);
            mando.Press(PadButton.Confirm);
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Game_Equilibrio"
                                         && CoreSystems.Instance.Runner.Session != null, "carga la escena del juego", 10f);

            GameSession session = CoreSystems.Instance.Runner.Session;
            Assert.That(session.Definition.Id, Is.EqualTo("equilibrio"));
            Assert.That(session.Difficulty, Is.EqualTo(chosen), "la dificultad elegida llega al juego");
        }

        [UnityTest]
        public IEnumerator SalirDesdeLaPausa_VuelveAlMenuDeJuegos()
        {
            yield return SceneManager.LoadSceneAsync("Game_SigueLaSecuencia");
            yield return null;
            var mando = new MandoSimulado(CoreSystems.Instance);
            yield return mando.StopReconnecting();
            mando.Connect();
            yield return null;

            GameSession session = CoreSystems.Instance.Runner.Session;
            Assert.That(session.Definition.Id, Is.EqualTo("sigue-la-secuencia"));
            mando.Press(PadButton.Confirm);
            yield return null;
            mando.Press(PadButton.Pause);
            VisualElement screens = Root("Pantallas de la partida");
            yield return WaitUntil(() => Active(screens, "pausa"), "el botón de pausa abre la pausa");

            yield return mando.Calibrate();
            yield return mando.LearnDirection();
            yield return mando.MoveFocusToFirst(3);
            yield return mando.MoveFocus(+1);
            yield return mando.MoveFocus(+1);
            Assert.That(screens.Q("pausa").Query(className: "halo").ToList()[2].ClassListContains(FocusClass), Is.True,
                "el foco quedó en Salir");

            mando.Press(PadButton.Confirm);
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == MinigameRegistry.MenuSceneName
                                         && CoreSystems.Instance.Runner.Session == null, "vuelve al menú", 10f);
            yield return WaitUntil(() => Active(Root("Menu"), "juegos"), "con el mando conectado, en elegir juego");
        }

        [UnityTest]
        public IEnumerator LaBarraSuperiorEnciendeCadaMandoAlConectarse_YMuestraLaMusicaSilenciada()
        {
            yield return SceneManager.LoadSceneAsync(MinigameRegistry.MenuSceneName);
            yield return null;
            var mando = new MandoSimulado(CoreSystems.Instance);
            yield return mando.StopReconnecting();
            VisualElement menu = Root("Menu");

            mando.Connect();
            yield return WaitUntil(() => menu.Q("mando-1").ClassListContains("conectado"), "se enciende el Mando 1");
            Assert.That(menu.Q("mando-2").ClassListContains("conectado"), Is.False, "el Mando 2 sigue tenue");
            mando.Connect(2);
            yield return WaitUntil(() => menu.Q("mando-2").ClassListContains("conectado"), "se enciende el Mando 2");

            var view = UnityEngine.Object.FindFirstObjectByType<MoviMente.UI.MenuScreensView>();
            bool muted = menu.Q("musica").ClassListContains("indicador-musica--muteada");
            view.ToggleMusic();
            Assert.That(menu.Q("musica").ClassListContains("indicador-musica--muteada"), Is.Not.EqualTo(muted));
            view.ToggleMusic();
            Assert.That(menu.Q("musica").ClassListContains("indicador-musica--muteada"), Is.EqualTo(muted));
        }

        private static VisualElement Root(string objectName)
        {
            UIDocument document = UnityEngine.Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None)
                .FirstOrDefault(d => d.gameObject.name == objectName);
            Assert.That(document, Is.Not.Null, $"no hay UIDocument en {objectName}");
            return document.rootVisualElement.Q("raiz");
        }

        private static bool Active(VisualElement root, string screen) => root.Q(screen).ClassListContains(ActiveClass);

        private static bool Focused(VisualElement root, string card) => root.Q(card).ClassListContains(FocusClass);

        private static Difficulty FocusedLevel(VisualElement root)
        {
            if (Focused(root, "nivel-facil")) return Difficulty.Easy;
            if (Focused(root, "nivel-medio")) return Difficulty.Medium;
            Assert.That(Focused(root, "nivel-dificil"), Is.True, "ninguna dificultad tiene foco");
            return Difficulty.Hard;
        }

        private static IEnumerator WaitUntil(Func<bool> condition, string what, float timeout = 3f)
        {
            for (float waited = 0f; waited < timeout; waited += Time.unscaledDeltaTime)
            {
                if (condition()) yield break;
                yield return null;
            }
            Assert.Fail($"no pasó: {what}");
        }
    }
}
