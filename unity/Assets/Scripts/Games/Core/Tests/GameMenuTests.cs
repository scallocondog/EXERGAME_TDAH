// RF-09, RF-17, CU-05: pruebas de qué se puede elegir en el menú de juegos
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace MoviMente.Games.Tests
{
    public sealed class GameMenuTests
    {
        private readonly Dictionary<string, Difficulty> unlocked = new Dictionary<string, Difficulty>();
        private readonly Dictionary<string, Difficulty> last = new Dictionary<string, Difficulty>();

        // NUnit usa la misma instancia para todas las pruebas de la clase.
        [SetUp]
        public void SetUp()
        {
            unlocked.Clear();
            last.Clear();
        }

        private GameMenu Create()
        {
            var catalog = new MinigameCatalog();
            catalog.Register(TestGames.Create(null, "atrapa"));
            catalog.Register(TestGames.Create(null, "corta"));
            return new GameMenu(catalog, new[] { "atrapa", "secuencia", "corta" },
                id => unlocked.TryGetValue(id, out Difficulty d) ? d : Difficulty.Easy,
                id => last.TryGetValue(id, out Difficulty d) ? d : (Difficulty?)null);
        }

        [Test]
        public void MuestraLasTarjetasEnOrden_YSoloSeEligenLasQueExisten()
        {
            GameMenu menu = Create();

            Assert.That(menu.Entries.Select(e => e.Id), Is.EqualTo(new[] { "atrapa", "secuencia", "corta" }));
            Assert.That(menu.Entries[1].Available, Is.False, "Sigue la secuencia se ve, pero todavía no se juega");
            Assert.That(menu.Choosable.Select(e => e.Id), Is.EqualTo(new[] { "atrapa", "corta" }));
        }

        [Test]
        public void SinRecords_SoloFacilEstaAbierta()
        {
            GameMenu menu = Create();
            MenuEntry atrapa = menu.Choosable[0];

            Assert.That(menu.UnlockedCount(atrapa), Is.EqualTo(1));
            Assert.That(menu.IsUnlocked(atrapa, Difficulty.Easy), Is.True);
            Assert.That(menu.IsUnlocked(atrapa, Difficulty.Medium), Is.False);
        }

        [Test]
        public void LosDesbloqueosSonPorJuego()
        {
            unlocked["corta"] = Difficulty.Hard;
            GameMenu menu = Create();

            Assert.That(menu.UnlockedCount(menu.Choosable[0]), Is.EqualTo(1));
            Assert.That(menu.UnlockedCount(menu.Choosable[1]), Is.EqualTo(3));
        }

        [Test]
        public void ElFocoDeDificultadEmpiezaEnLaUltimaElegida()
        {
            unlocked["corta"] = Difficulty.Hard;
            last["corta"] = Difficulty.Medium;
            GameMenu menu = Create();

            Assert.That(menu.StartingDifficulty(menu.Choosable[1]), Is.EqualTo(Difficulty.Medium));
            Assert.That(menu.StartingDifficulty(menu.Choosable[0]), Is.EqualTo(Difficulty.Easy), "la primera vez, fácil");
        }

        [Test]
        public void ConfirmarLanzaLaEscenaDelJuegoConLaDificultad()
        {
            unlocked["atrapa"] = Difficulty.Medium;
            GameMenu menu = Create();

            GameLaunch launch = menu.Launch(menu.Choosable[0], Difficulty.Medium);

            Assert.That(launch.GameId, Is.EqualTo("atrapa"));
            Assert.That(launch.SceneName, Is.EqualTo("Game_Prueba"));
            Assert.That(launch.Difficulty, Is.EqualTo(Difficulty.Medium));
        }

        [Test]
        public void NoSeLanzaUnaDificultadBloqueadaNiUnJuegoQueNoExiste()
        {
            GameMenu menu = Create();

            Assert.Throws<ArgumentException>(() => menu.Launch(menu.Choosable[0], Difficulty.Hard));
            Assert.Throws<ArgumentException>(() => menu.Launch(menu.Entries[1], Difficulty.Easy));
        }
    }
}
