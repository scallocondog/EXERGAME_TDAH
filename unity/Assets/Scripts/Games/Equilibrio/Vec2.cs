// RF-14: vector del campo de Equilibrio, sin depender de Unity
using System;
using System.Globalization;

namespace MoviMente.Games.Equilibrio
{
    // Campo: X de -1 (izquierda) a 1 (derecha); Y de 0 (abajo) a 1 (arriba).
    public readonly struct Vec2
    {
        public static readonly Vec2 Zero = new Vec2(0f, 0f);

        public readonly float X;
        public readonly float Y;

        public Vec2(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float Length => (float)Math.Sqrt(X * X + Y * Y);

        public Vec2 Normalized
        {
            get
            {
                float length = Length;
                return length > 1e-6f ? new Vec2(X / length, Y / length) : Zero;
            }
        }

        public Vec2 ClampLength(float max)
        {
            float length = Length;
            return length > max ? this * (max / length) : this;
        }

        public float DistanceTo(Vec2 other) => (other - this).Length;

        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator *(Vec2 v, float k) => new Vec2(v.X * k, v.Y * k);
        public static Vec2 operator /(Vec2 v, float k) => new Vec2(v.X / k, v.Y / k);

        public override string ToString() =>
            string.Format(CultureInfo.InvariantCulture, "({0:0.####}, {1:0.####})", X, Y);
    }
}
