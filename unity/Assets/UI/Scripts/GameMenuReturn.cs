// RF-09, RF-16, RF-19: "Salir" y "Elegir otro juego" vuelven al menú de juegos
using MoviMente.Games;
using UnityEngine;

namespace MoviMente.UI
{
    // Va junto a SessionScreensView en el prefab CoreSystems, que sobrevive al cambio
    // de escena: la escena del minijuego se cierra y su vista termina la partida.
    [RequireComponent(typeof(SessionScreensView))]
    public sealed class GameMenuReturn : MonoBehaviour
    {
        private SessionScreensView screens;

        private void OnEnable()
        {
            screens = GetComponent<SessionScreensView>();
            screens.GameMenuRequested += OnGameMenuRequested;
        }

        private void OnDisable() => screens.GameMenuRequested -= OnGameMenuRequested;

        private static void OnGameMenuRequested()
        {
            if (CoreSystems.Instance != null) CoreSystems.Instance.ShowMenu();
        }
    }
}
