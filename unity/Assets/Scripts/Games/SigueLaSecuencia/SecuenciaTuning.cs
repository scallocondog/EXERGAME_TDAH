// RF-09, RF-12: lo que cambia entre fácil, medio y difícil
namespace MoviMente.Games.SigueLaSecuencia
{
    public sealed class SecuenciaTuning
    {
        public static readonly SecuenciaTuning Easy = new SecuenciaTuning(2, 6, 1.1f, 6f, false);
        public static readonly SecuenciaTuning Medium = new SecuenciaTuning(3, 8, 0.9f, 5f, false);
        public static readonly SecuenciaTuning Hard = new SecuenciaTuning(3, 9, 0.75f, 4f, true);

        private SecuenciaTuning(int startLength, int maxLength, float stepSeconds, float inputTimeoutSeconds,
            bool usesSwing)
        {
            StartLength = startLength;
            MaxLength = maxLength;
            StepSeconds = stepSeconds;
            InputTimeoutSeconds = inputTimeoutSeconds;
            UsesSwing = usesSwing;
        }

        // Largo de la primera ronda; nunca se acorta por debajo de esto.
        public int StartLength { get; }
        // Memoria de trabajo de 8 a 12 años: cerca de 5 a 7 elementos; el tope deja crecer un poco más.
        public int MaxLength { get; }
        // Cuánto se ve encendido cada paso al mostrar la secuencia.
        public float StepSeconds { get; }
        // Sin gesto en este tiempo, el paso pedido es una omisión.
        public float InputTimeoutSeconds { get; }
        // Difícil suma el swing a las cuatro inclinaciones (docs/gestos.md).
        public bool UsesSwing { get; }

        public static SecuenciaTuning For(Difficulty difficulty) => difficulty switch
        {
            Difficulty.Easy => Easy,
            Difficulty.Medium => Medium,
            _ => Hard,
        };
    }
}
