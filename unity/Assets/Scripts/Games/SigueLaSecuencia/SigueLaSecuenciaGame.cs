// RF-09, RF-12, RNF-08: registro de Sigue la secuencia en el catálogo
using System;
using MoviMente.Gestures;

namespace MoviMente.Games.SigueLaSecuencia
{
    public static class SigueLaSecuenciaGame
    {
        public const string Id = "sigue-la-secuencia";
        public const string SceneName = "Game_SigueLaSecuencia";

        private static readonly GestureType[] Directions =
        {
            GestureType.TiltLeft, GestureType.TiltRight, GestureType.TiltForward, GestureType.TiltBack,
        };

        // onRulesCreated le entrega a la escena las reglas de cada partida
        // (también al reintentar) para que dibuje el tablero.
        public static MinigameDefinition CreateDefinition(Func<Random> randomFactory = null,
            Action<SigueLaSecuenciaRules> onRulesCreated = null)
        {
            randomFactory ??= () => new Random();
            return new MinigameDefinition(Id, SceneName, () =>
                {
                    var rules = new SigueLaSecuenciaRules(randomFactory());
                    onRulesCreated?.Invoke(rules);
                    return rules;
                },
                // docs/gestos.md: fácil y medio, las cuatro direcciones; difícil suma el swing.
                easy: new DifficultyProfile(180f, Directions),
                medium: new DifficultyProfile(240f, Directions),
                hard: new DifficultyProfile(300f,
                    GestureType.TiltLeft, GestureType.TiltRight, GestureType.TiltForward, GestureType.TiltBack,
                    GestureType.Swing));
        }
    }
}
