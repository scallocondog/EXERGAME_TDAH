// RF-09, RNF-08: el único lugar que conoce todos los minijuegos
using MoviMente.Games.AtrapaLoCorrecto;
using MoviMente.Games.CortaSinFallar;
using MoviMente.Games.Equilibrio;
using MoviMente.Games.SigueLaSecuencia;

namespace MoviMente.Games
{
    // Agregar un minijuego = registrarlo aquí y ponerlo en MenuOrder.
    public static class MinigameRegistry
    {
        public const string MenuSceneName = "MainMenu";

        // Orden de las tarjetas, como en la maqueta (docs/ux/maqueta/).
        public static readonly string[] MenuOrder =
        {
            AtrapaLoCorrectoGame.Id,
            SigueLaSecuenciaGame.Id,
            CortaSinFallarGame.Id,
            EquilibrioGame.Id,
        };

        public static MinigameCatalog CreateCatalog()
        {
            var catalog = new MinigameCatalog();
            catalog.Register(AtrapaLoCorrectoGame.CreateDefinition());
            catalog.Register(SigueLaSecuenciaGame.CreateDefinition());
            catalog.Register(CortaSinFallarGame.CreateDefinition());
            catalog.Register(EquilibrioGame.CreateDefinition());
            return catalog;
        }
    }
}
