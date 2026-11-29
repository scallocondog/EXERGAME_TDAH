// RF-09, RF-17, CU-05: qué se puede elegir en el menú de juegos y con qué dificultad
using System;
using System.Collections.Generic;

namespace MoviMente.Games
{
    // Una tarjeta del menú. Si el minijuego todavía no está en el catálogo se ve,
    // pero no recibe foco: el menú mantiene el diseño de cuatro juegos.
    public sealed class MenuEntry
    {
        internal MenuEntry(string id, MinigameDefinition definition)
        {
            Id = id;
            Definition = definition;
        }

        public string Id { get; }
        // Null si el minijuego todavía no existe.
        public MinigameDefinition Definition { get; }
        public bool Available => Definition != null;
    }

    // Lo que el menú pide al confirmar: qué escena cargar y con qué dificultad.
    public readonly struct GameLaunch
    {
        public GameLaunch(string gameId, string sceneName, Difficulty difficulty)
        {
            GameId = gameId;
            SceneName = sceneName;
            Difficulty = difficulty;
        }

        public string GameId { get; }
        public string SceneName { get; }
        public Difficulty Difficulty { get; }
    }

    // Solo decide qué se puede elegir; mover el foco y dibujar es de la UI (RF-08).
    public sealed class GameMenu
    {
        private readonly List<MenuEntry> entries = new List<MenuEntry>();
        private readonly List<MenuEntry> choosable = new List<MenuEntry>();
        private readonly Func<string, Difficulty> highestUnlocked;
        private readonly Func<string, Difficulty?> lastChosen;

        // order: ids en el orden de las tarjetas. highestUnlocked viene de los récords
        // locales (RF-17); lastChosen, de lo que se eligió antes en esta sesión.
        public GameMenu(MinigameCatalog catalog, IEnumerable<string> order, Func<string, Difficulty> highestUnlocked,
            Func<string, Difficulty?> lastChosen = null)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            if (order == null) throw new ArgumentNullException(nameof(order));
            this.highestUnlocked = highestUnlocked ?? throw new ArgumentNullException(nameof(highestUnlocked));
            this.lastChosen = lastChosen;

            foreach (string id in order)
            {
                var entry = new MenuEntry(id, catalog.Find(id));
                entries.Add(entry);
                if (entry.Available) choosable.Add(entry);
            }
        }

        public IReadOnlyList<MenuEntry> Entries => entries;
        // Las tarjetas que reciben foco, en el mismo orden que se ven.
        public IReadOnlyList<MenuEntry> Choosable => choosable;

        // Fácil siempre está abierta; dos estrellas abren la siguiente (RF-17).
        public bool IsUnlocked(MenuEntry game, Difficulty difficulty) => difficulty <= highestUnlocked(game.Id);

        public int UnlockedCount(MenuEntry game) => (int)highestUnlocked(game.Id) + 1;

        // El foco de Dificultad empieza en la última elegida para ese juego
        // (docs/ux/sistema-visual.md §4); la primera vez, en fácil.
        public Difficulty StartingDifficulty(MenuEntry game)
        {
            Difficulty? last = lastChosen?.Invoke(game.Id);
            return last.HasValue && IsUnlocked(game, last.Value) ? last.Value : Difficulty.Easy;
        }

        public GameLaunch Launch(MenuEntry game, Difficulty difficulty)
        {
            if (game == null || !game.Available)
                throw new ArgumentException("Ese minijuego todavía no se puede jugar", nameof(game));
            if (!IsUnlocked(game, difficulty))
                throw new ArgumentException($"{difficulty} todavía no está desbloqueada en {game.Id}", nameof(difficulty));
            return new GameLaunch(game.Id, game.Definition.SceneName, difficulty);
        }
    }
}
