// RF-14: un aro del camino; pasar la bandada por él es un acierto
namespace MoviMente.Games.Equilibrio
{
    public sealed class Gate
    {
        internal Gate(int id, float x, float halfWidth, float spawnedAt, float y)
        {
            Id = id;
            X = x;
            HalfWidth = halfWidth;
            SpawnedAt = spawnedAt;
            Y = y;
        }

        public int Id { get; }
        public float X { get; }
        public float HalfWidth { get; }
        public float SpawnedAt { get; }
        public float Y { get; internal set; }
        // Primera vez que la bandada quedó alineada con el aro: de ahí sale el tiempo de reacción.
        public float? AlignedAt { get; internal set; }
    }
}
