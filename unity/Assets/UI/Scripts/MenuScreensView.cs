// RF-01, RF-08, RF-09, RF-17, RF-20, RNF-06, CU-04, CU-05: menú de la TV con mira continua, sala, juego y dificultad
using System.Collections.Generic;
using MoviMente.Games;
using MoviMente.Gestures;
using MoviMente.Net;
using MoviMente.Storage;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace MoviMente.UI
{
    // Va en la escena MainMenu. Qué se puede elegir lo decide GameMenu (récords,
    // juegos que existen); aquí se mueve el foco, se dibuja y se carga el juego.
    [RequireComponent(typeof(UIDocument))]
    public sealed class MenuScreensView : MonoBehaviour
    {
        // Los menús los maneja el Mando 1 (docs/ux/sistema-visual.md §4).
        private const int MenuSlot = 1;
        private const string TapPattern = "tap";
        private const string ActiveClass = "activa";
        private const string FocusClass = "foco";
        private const string PendingClass = "pronto";
        private const string LockedClass = "bloqueada";
        private const string RecordClass = "con-record";
        private const string LightThemeClass = "tema-claro";
        private const string ConnectedClass = "conectado";
        private const string MutedClass = "indicador-musica--muteada";
        // Entrar a una pantalla: 220 ms, fundido y 24 px hacia arriba (docs/ux/sistema-visual.md §5).
        private const float EnterSeconds = 0.22f;
        private const float EnterRise = 24f;

        private enum MenuScreen { None, Room, Games, Difficulty }

        [Tooltip("Tema A, claro: para proyector en una sala muy iluminada. Sin marcar, B oscuro.")]
        [SerializeField] private bool lightTheme;
        [Tooltip("La música del menú. Vacío: se busca un AudioSource en este mismo objeto.")]
        [SerializeField] private AudioSource music;
        [Tooltip("Usar la mira continua del Mando 1 para elegir las tarjetas del menú.")]
        [SerializeField] private bool punteroActivo = true;
        [Tooltip("Sensibilidad de la mira a la inclinación del mando.")]
        [SerializeField] private float punteroSensibilidad = 1f;
        [Tooltip("Rapidez de seguimiento de la mira por segundo. Mayor valor: sigue más rápido.")]
        [SerializeField] private float punteroSuavizado = 12f;
        [Tooltip("Invertir el movimiento vertical de la mira; la Y de la pantalla crece hacia abajo.")]
        [SerializeField] private bool punteroInvertirY = false;

        // Se recuerda al volver al menú desde un juego. El mando todavía no tiene botón de
        // música (sería un cambio de protocolo): por ahora se silencia con la tecla M en la PC.
        private static bool musicMuted;

        // Sin recarga de dominio al entrar a Play, el static sobreviviría entre corridas.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetMusic() => musicMuted = false;

        private readonly ScoreStore scores = new ScoreStore(new PlayerPrefsScorePreferences());
        private readonly List<VisualElement> gameCards = new List<VisualElement>();
        private readonly List<VisualElement> levelCards = new List<VisualElement>();
        private readonly Pulse enter = new Pulse();

        private CoreSystems core;
        private VisualElement entering;
        private GameMenu menu;
        private VisualElement root;
        private VisualElement reticula;
        private Vector2 punteroPosicion;
        private VisualElement roomScreen;
        private VisualElement gamesScreen;
        private VisualElement difficultyScreen;
        private VisualElement pad1Pill;
        private VisualElement pad2Pill;
        private VisualElement musicIndicator;
        private RoomView room;
        private FocusList gameFocus;
        private FocusList levelFocus;
        private MenuEntry chosen;
        private string chosenClass;
        // Sin mando se ve la sala; con mando, la pantalla del menú en la que se quedó.
        private MenuScreen menuScreen = MenuScreen.Games;
        private MenuScreen shown = MenuScreen.None;
        private bool padWasConnected;

        private void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement.Q("raiz");
            reticula = new VisualElement { pickingMode = PickingMode.Ignore };
            reticula.AddToClassList("puntero");
            // USS no tiene box-shadow: un aro exterior tenue hace la sombra sin animación.
            var sombra = new VisualElement { pickingMode = PickingMode.Ignore };
            sombra.AddToClassList("puntero__sombra");
            reticula.Add(sombra);
            reticula.style.display = DisplayStyle.None;
            root.Add(reticula);
            punteroPosicion = new Vector2(0.5f, 0.5f);
            root.EnableInClassList(LightThemeClass, lightTheme);
            roomScreen = root.Q("sala");
            gamesScreen = root.Q("juegos");
            difficultyScreen = root.Q("dificultad");
            pad1Pill = root.Q("mando-1");
            pad2Pill = root.Q("mando-2");
            musicIndicator = root.Q("musica");
            room = new RoomView(roomScreen);
            if (music == null) music = GetComponent<AudioSource>();
            ApplyMusic();

            core = CoreSystems.Instance;
            if (core == null)
            {
                Debug.LogWarning("MenuScreensView necesita CoreSystems en la escena.", this);
                return;
            }
            menu = new GameMenu(MinigameRegistry.CreateCatalog(), MinigameRegistry.MenuOrder,
                scores.HighestUnlocked, core.LastDifficulty);
            FindCards();
            gameFocus = new FocusList(gameCards.Count);
            gameFocus.Reset(0);
            Paint(gameCards, gameFocus);

            core.PadInput.GestureDetected += OnGesture;
            core.PadInput.ButtonPressed += OnButton;
            room.Bind(core.Connection.Link, core.Qr);
        }

        private void OnDisable()
        {
            if (core != null)
            {
                core.PadInput.GestureDetected -= OnGesture;
                core.PadInput.ButtonPressed -= OnButton;
            }
            room?.Unbind();
            reticula?.RemoveFromHierarchy();
            reticula = null;
            core = null;
            shown = MenuScreen.None;
        }

        private void Update()
        {
            if (core == null) return;
            bool connected = core.Connection.Link.IsPadConnected(MenuSlot);
            // Si se salió de una partida en pausa, el mando sigue mostrando "Juego en
            // pausa" encima del botón: "playing" es el valor del protocolo que la quita.
            if (connected && !padWasConnected) core.Connection.SendState(MenuSlot, PadScreenState.Playing);
            padWasConnected = connected;
            // Barra superior: cada píldora se enciende con su mando conectado (RF-20).
            pad1Pill?.EnableInClassList(ConnectedClass, connected);
            pad2Pill?.EnableInClassList(ConnectedClass, core.Connection.Link.IsPadConnected(2));
            if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame) ToggleMusic();

            float now = Time.unscaledTime;
            Show(connected ? menuScreen : MenuScreen.Room, now);
            PaintEnter(now);

            if (!punteroActivo || !connected || !core.PadInput.IsCalibrated(MenuSlot))
            {
                reticula.style.display = DisplayStyle.None;
                return;
            }

            Vector2 objetivo = ScreenPointer.Target(core.PadInput.GetTilt(MenuSlot), punteroSensibilidad, punteroInvertirY);
            punteroPosicion = ScreenPointer.Smooth(punteroPosicion, objetivo, punteroSuavizado, Time.unscaledDeltaTime);
            Rect bounds = root.worldBound;
            var posicion = new Vector2(punteroPosicion.x * bounds.width, punteroPosicion.y * bounds.height);
            reticula.style.left = posicion.x - 32f;
            reticula.style.top = posicion.y - 32f;
            reticula.style.display = DisplayStyle.Flex;

            List<VisualElement> cards;
            FocusList focus;
            if (shown == MenuScreen.Games)
            {
                cards = gameCards;
                focus = gameFocus;
            }
            else if (shown == MenuScreen.Difficulty)
            {
                cards = levelCards;
                focus = levelFocus;
            }
            else return;

            Vector2 centro = bounds.position + posicion;
            for (int i = 0; i < focus.Count; i++)
            {
                if (!cards[i].worldBound.Contains(centro)) continue;
                if (i != focus.Index)
                {
                    focus.Reset(i);
                    Paint(cards, focus);
                    core.Connection.SendHaptic(MenuSlot, TapPattern);
                }
                break;
            }
        }

        // RNF-06: silenciar o volver a encender la música del menú; el indicador lo muestra.
        public void ToggleMusic()
        {
            musicMuted = !musicMuted;
            ApplyMusic();
        }

        private void ApplyMusic()
        {
            if (music != null) music.mute = musicMuted;
            musicIndicator?.EnableInClassList(MutedClass, musicMuted);
        }

        // Las tarjetas de juego que existen reciben foco, en el orden en que se ven.
        private void FindCards()
        {
            gameCards.Clear();
            foreach (MenuEntry entry in menu.Entries)
            {
                VisualElement card = gamesScreen.Q("juego-" + entry.Id);
                if (card == null) continue;
                card.EnableInClassList(PendingClass, !entry.Available);
                if (entry.Available) gameCards.Add(card);
            }
            levelCards.Clear();
            levelCards.Add(difficultyScreen.Q("nivel-facil"));
            levelCards.Add(difficultyScreen.Q("nivel-medio"));
            levelCards.Add(difficultyScreen.Q("nivel-dificil"));
        }

        private void Show(MenuScreen next, float now)
        {
            if (next == shown) return;
            shown = next;
            roomScreen.EnableInClassList(ActiveClass, next == MenuScreen.Room);
            gamesScreen.EnableInClassList(ActiveClass, next == MenuScreen.Games);
            difficultyScreen.EnableInClassList(ActiveClass, next == MenuScreen.Difficulty);

            // El único movimiento que no pidió el jugador: la pantalla nueva entra una vez y se queda quieta.
            if (entering != null) PaintEnterAt(1f);
            entering = next switch
            {
                MenuScreen.Room => roomScreen,
                MenuScreen.Games => gamesScreen,
                MenuScreen.Difficulty => difficultyScreen,
                _ => null,
            };
            if (entering == null) return;
            enter.Start(now, EnterSeconds);
            PaintEnterAt(0f);
        }

        private void PaintEnter(float now)
        {
            if (entering == null) return;
            float? t = enter.Progress(now);
            PaintEnterAt(t ?? 1f);
            if (!t.HasValue) entering = null;
        }

        private void PaintEnterAt(float t)
        {
            float eased = 1f - (1f - t) * (1f - t);
            entering.style.opacity = eased;
            entering.style.translate = new Translate(0f, EnterRise * (1f - eased));
        }

        private void OnGesture(GestureEvent gesture)
        {
            // Con la mira activa, el puntero manda; pero sin calibrar aún no hay mira,
            // así que los gestos discretos siguen de respaldo hasta que el mando calibre.
            if (punteroActivo && core != null && core.PadInput.IsCalibrated(MenuSlot)) return;
            if (gesture.Slot != MenuSlot) return;
            List<VisualElement> cards;
            FocusList focus;
            if (shown == MenuScreen.Games)
            {
                cards = gameCards;
                focus = gameFocus;
            }
            else if (shown == MenuScreen.Difficulty)
            {
                cards = levelCards;
                focus = levelFocus;
            }
            else return;

            if (!focus.Move(FocusList.StepFor(gesture.Type), Time.unscaledTime)) return;
            Paint(cards, focus);
            core.Connection.SendHaptic(MenuSlot, TapPattern);
        }

        // Botón: entrar. Pausa, en Dificultad: volver a elegir juego (el mando no tiene otro botón).
        private void OnButton(int slot, string action)
        {
            if (slot != MenuSlot) return;
            if (shown == MenuScreen.Games && action == PadButton.Confirm)
            {
                EnterDifficulty(menu.Choosable[gameFocus.Index]);
            }
            else if (shown == MenuScreen.Difficulty && action == PadButton.Confirm)
            {
                core.Launch(menu.Launch(chosen, (Difficulty)levelFocus.Index));
            }
            else if (shown == MenuScreen.Difficulty && action == PadButton.Pause)
            {
                menuScreen = MenuScreen.Games;
            }
        }

        private void EnterDifficulty(MenuEntry game)
        {
            chosen = game;
            if (chosenClass != null) difficultyScreen.RemoveFromClassList(chosenClass);
            chosenClass = GameCards.ClassFor(game.Id);
            difficultyScreen.AddToClassList(chosenClass);
            difficultyScreen.Q<Label>(className: "nombre-juego").text = GameCards.For(game.Id).Name;

            // Las cerradas se ven apagadas y el foco no llega a ellas: Fácil siempre está
            // abierta y las demás se abren en orden, así que alcanza con acortar la lista.
            for (int i = 0; i < levelCards.Count; i++)
            {
                var level = (Difficulty)i;
                levelCards[i].EnableInClassList(LockedClass, !menu.IsUnlocked(game, level));
                // El récord se ve solo si ya jugó esa dificultad: nunca un cero (RF-17).
                int best = scores.BestScore(game.Id, level);
                levelCards[i].EnableInClassList(RecordClass, best > 0);
                levelCards[i].Q<Label>(className: "record__puntos").text = best.ToString();
            }
            levelFocus = new FocusList(menu.UnlockedCount(game));
            levelFocus.Reset((int)menu.StartingDifficulty(game));
            Paint(levelCards, levelFocus);
            menuScreen = MenuScreen.Difficulty;
        }

        private static void Paint(List<VisualElement> cards, FocusList focus)
        {
            for (int i = 0; i < cards.Count; i++) cards[i].EnableInClassList(FocusClass, i == focus.Index);
        }
    }
}
