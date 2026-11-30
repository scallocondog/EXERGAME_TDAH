// RF-01, RF-07, RF-09: la conexión, la sala y la partida sobreviven a los cambios de escena
using System.Collections.Generic;
using MoviMente.Gestures;
using MoviMente.Net;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MoviMente.Games
{
    // Si cada escena trajera su propia conexión, al pasar del menú al minijuego
    // se cerraría la sala y los celulares tendrían que volver a escanear.
    [DefaultExecutionOrder(-1000)]
    public sealed class CoreSystems : MonoBehaviour
    {
        [SerializeField] private ServerConnection connection;
        [SerializeField] private PadInputHub input;
        [SerializeField] private RoomQrLoader qr;
        [SerializeField] private GameRunner runner;

        // RF-09: lo elegido en el menú tiene que llegar a la escena del minijuego, y
        // esto es lo único que sobrevive al cambio de escena.
        private readonly Dictionary<string, Difficulty> lastDifficulty = new Dictionary<string, Difficulty>();
        private Difficulty? requestedDifficulty;

        public static CoreSystems Instance { get; private set; }

        public ServerConnection Connection => connection;
        public PadInputHub PadInput => input;
        public RoomQrLoader Qr => qr;
        public GameRunner Runner => runner;

        public void Launch(GameLaunch launch)
        {
            lastDifficulty[launch.GameId] = launch.Difficulty;
            requestedDifficulty = launch.Difficulty;
            SceneManager.LoadScene(launch.SceneName);
        }

        // La escena del minijuego la toma al empezar. Abierta sola desde el editor,
        // nadie la pidió y se usa la de su Inspector.
        public Difficulty TakeRequestedDifficulty(Difficulty fallback)
        {
            Difficulty difficulty = requestedDifficulty ?? fallback;
            requestedDifficulty = null;
            return difficulty;
        }

        public Difficulty? LastDifficulty(string gameId) =>
            lastDifficulty.TryGetValue(gameId, out Difficulty difficulty) ? difficulty : (Difficulty?)null;

        // "Salir" y "Elegir otro juego" (RF-19, RF-16).
        public void ShowMenu() => SceneManager.LoadScene(MinigameRegistry.MenuSceneName);

        private void Awake()
        {
            // Cada escena trae una copia para poder abrirse sola en el editor;
            // si ya hay una viva, la copia se apaga antes de conectarse.
            if (Instance != null && Instance != this)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
