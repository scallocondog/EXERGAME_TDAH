// RF-09, RNF-08: pruebas del registro que arma el menú de juegos
using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace MoviMente.Games.Tests
{
    public sealed class MinigameRegistryTests
    {
        [Test]
        public void RegistraLosCuatroMinijuegos_YTodosSeEligenEnElOrdenDeLaMaqueta()
        {
            MinigameCatalog catalog = MinigameRegistry.CreateCatalog();
            var menu = new GameMenu(catalog, MinigameRegistry.MenuOrder, _ => Difficulty.Easy);

            string[] order = { "atrapa-lo-correcto", "sigue-la-secuencia", "corta-sin-fallar", "equilibrio" };
            Assert.That(catalog.All.Select(g => g.Id), Is.EqualTo(order));
            Assert.That(menu.Choosable.Select(e => e.Id), Is.EqualTo(order));
        }

        // Si falta una escena en el build, el menú cargaría una escena que no existe.
        [Test]
        public void ElMenuYCadaMinijuegoEstanEnElBuild_YElMenuEsLaPrimera()
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled)
                .Select(s => System.IO.Path.GetFileNameWithoutExtension(s.path)).ToArray();

            Assert.That(scenes.FirstOrDefault(), Is.EqualTo(MinigameRegistry.MenuSceneName));
            foreach (MinigameDefinition game in MinigameRegistry.CreateCatalog().All)
                Assert.That(scenes, Has.Member(game.SceneName));
        }
    }
}
