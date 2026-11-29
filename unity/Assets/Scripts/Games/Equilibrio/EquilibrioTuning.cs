// RF-09, RF-14: lo que cambia entre fácil, medio y difícil
namespace MoviMente.Games.Equilibrio
{
    public sealed class EquilibrioTuning
    {
        public static readonly EquilibrioTuning Easy = new EquilibrioTuning(3.2f, 4.0f, 0.32f, 0.15f, 0.50f, 3.0f);
        public static readonly EquilibrioTuning Medium = new EquilibrioTuning(2.6f, 3.4f, 0.26f, 0.25f, 0.70f, 2.4f);
        public static readonly EquilibrioTuning Hard = new EquilibrioTuning(2.1f, 2.8f, 0.21f, 0.35f, 0.90f, 1.8f);

        private EquilibrioTuning(float gateIntervalSeconds, float gateTravelSeconds, float gateHalfWidth,
            float minShift, float maxShift, float calmTiltRate)
        {
            GateIntervalSeconds = gateIntervalSeconds;
            GateTravelSeconds = gateTravelSeconds;
            GateHalfWidth = gateHalfWidth;
            MinShift = minShift;
            MaxShift = maxShift;
            CalmTiltRate = calmTiltRate;
        }

        public float GateIntervalSeconds { get; }
        // Tiempo que tarda un aro en bajar desde arriba hasta la bandada.
        public float GateTravelSeconds { get; }
        // Medio ancho de la abertura del aro (el campo mide 2).
        public float GateHalfWidth { get; }
        // Cuánto se corre el camino de un aro al siguiente: obliga a mover la bandada.
        public float MinShift { get; }
        public float MaxShift { get; }
        // Cambio de inclinación por segundo (de un lado al otro son 2) a partir del cual
        // los peces se asustan. Más bajo en difícil: hay que moverse con más calma.
        public float CalmTiltRate { get; }

        public static EquilibrioTuning For(Difficulty difficulty) => difficulty switch
        {
            Difficulty.Easy => Easy,
            Difficulty.Medium => Medium,
            _ => Hard,
        };
    }
}
