// RF-09, RNF-08: el único lugar que conoce todos los minijuegos
using MoviMente.Games.AtrapaLoCorrecto;
using MoviMente.Games.CortaSinFallar;
using MoviMente.Games.Equilibrio;

namespace MoviMente.Games
{
    // Agregar un minijuego = registrarlo aquí y ponerlo en MenuOrder.
    public static class MinigameRegistry
    {
        public const string MenuSceneName = "MainMenu";
        // RF-12: se ve en el menú, pero hasta que exista no recibe foco.
        public const string SigueLaSecuenciaId = "sigue-la-secuencia";

        // Orden de las tarjetas, como en la maqueta (docs/ux/maqueta/).
        public static readonly string[] MenuOrder =
        {
            AtrapaLoCorrectoGame.Id,
            SigueLaSecuenciaId,
            CortaSinFallarGame.Id,
            EquilibrioGame.Id,
        };

        public static MinigameCatalog CreateCatalog()
        {
            var catalog = new MinigameCatalog();
            catalog.Register(AtrapaLoCorrectoGame.CreateDefinition());
            catalog.Register(CortaSinFallarGame.CreateDefinition());
            catalog.Register(EquilibrioGame.CreateDefinition());
            return catalog;
        }
    }
}
