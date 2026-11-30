// RF-09, RF-14, RNF-08: registro de Equilibrio en el catálogo
using System;

namespace MoviMente.Games.Equilibrio
{
    public static class EquilibrioGame
    {
        public const string Id = "equilibrio";
        public const string SceneName = "Game_Equilibrio";

        // onRulesCreated le entrega a la escena las reglas de cada partida
        // (también al reintentar) para que dibuje la bandada y los aros.
        public static MinigameDefinition CreateDefinition(Func<Random> randomFactory = null,
            Action<EquilibrioRules> onRulesCreated = null)
        {
            randomFactory ??= () => new Random();
            return new MinigameDefinition(Id, SceneName, () =>
                {
                    var rules = new EquilibrioRules(randomFactory());
                    onRulesCreated?.Invoke(rules);
                    return rules;
                },
                // Solo inclinación continua, como Atrapa lo correcto: lo brusco se mide
                // con la inclinación y no con sacudir, que se confunde con el swing.
                easy: new DifficultyProfile(180f),
                medium: new DifficultyProfile(240f),
                hard: new DifficultyProfile(300f));
        }
    }
}
