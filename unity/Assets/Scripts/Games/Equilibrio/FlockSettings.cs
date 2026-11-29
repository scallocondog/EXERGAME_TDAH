// RF-14: pesos y radios del flocking; las pruebas apagan reglas para verlas por separado
namespace MoviMente.Games.Equilibrio
{
    public sealed class FlockSettings
    {
        // Velocidad en unidades del campo por segundo (el campo mide 2 de ancho).
        public float MaxSpeed { get; set; } = 1.6f;
        // Tope de cada fuerza de steering, para que ningún giro sea brusco.
        public float MaxForce { get; set; } = 5f;
        // Qué tan rápido corrige cada pez su velocidad hacia la deseada (por segundo):
        // con 4, en ~0,25 s; con 1 los peces se sienten pesados.
        public float Responsiveness { get; set; } = 4f;
        // Hasta dónde ve cada pez a sus vecinos (alineación y cohesión).
        public float NeighborRadius { get; set; } = 0.35f;
        // Más cerca que esto, el pez se aparta (separación).
        public float SeparationRadius { get; set; } = 0.11f;
        // A esta distancia de la guía el pez empieza a frenar.
        public float ArriveRadius { get; set; } = 0.35f;

        public float Separation { get; set; } = 1.5f;
        public float Alignment { get; set; } = 0.6f;
        public float Cohesion { get; set; } = 0.8f;
        public float Seek { get; set; } = 1f;
        // Empuje de vuelta cuando un pez sale de su zona.
        public float Containment { get; set; } = 2f;

        // Con miedo (calma 0) el radio y el peso de la separación crecen: la bandada se abre.
        public float ScatterRadiusBoost { get; set; } = 2f;
        public float ScatterWeightBoost { get; set; } = 2f;
        // Fracción del seguimiento de la guía que queda con miedo total.
        public float ScaredSeek { get; set; } = 0.3f;
    }
}
