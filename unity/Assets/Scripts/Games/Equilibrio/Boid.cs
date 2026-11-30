// RF-14: un pez de la bandada
namespace MoviMente.Games.Equilibrio
{
    public sealed class Boid
    {
        internal Boid(int id, Vec2 position, Vec2 velocity)
        {
            Id = id;
            Position = position;
            Velocity = velocity;
        }

        public int Id { get; }
        public Vec2 Position { get; internal set; }
        public Vec2 Velocity { get; internal set; }
    }
}
