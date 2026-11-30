// RF-14: técnica Flocking (boids de Reynolds) para la bandada de Equilibrio
using System;
using System.Collections.Generic;

namespace MoviMente.Games.Equilibrio
{
    // Cada pez decide solo con lo que ve cerca, y de eso sale el movimiento de grupo:
    //   separación: apartarse de los que están demasiado cerca;
    //   alineación: igualar la velocidad de los vecinos;
    //   cohesión:   ir hacia el centro de los vecinos;
    //   seguimiento: ir hacia la guía que mueve el jugador, frenando al llegar.
    // La calma (0 a 1) viene de las reglas: con miedo la separación crece y la
    // cohesión se apaga, así la bandada se abre; al volver la calma se junta sola.
    public sealed class Flock
    {
        private const float MaxStepSeconds = 1f / 60f;

        private readonly List<Boid> boids = new List<Boid>();
        private readonly FlockSettings settings;
        private Vec2[] forces = Array.Empty<Vec2>();

        public Flock(IReadOnlyList<Vec2> positions, FlockSettings settings = null) : this(positions, null, settings)
        {
        }

        // velocities puede ser null: los peces arrancan quietos.
        public Flock(IReadOnlyList<Vec2> positions, IReadOnlyList<Vec2> velocities, FlockSettings settings = null)
        {
            if (positions == null || positions.Count == 0)
                throw new ArgumentException("La bandada necesita al menos un pez", nameof(positions));
            if (velocities != null && velocities.Count != positions.Count)
                throw new ArgumentException("Una velocidad por pez", nameof(velocities));

            this.settings = settings ?? new FlockSettings();
            for (int i = 0; i < positions.Count; i++) boids.Add(new Boid(i, positions[i], velocities?[i] ?? Vec2.Zero));
            forces = new Vec2[boids.Count];
        }

        // Peces repartidos al azar en un círculo, quietos.
        public static Flock Spawn(int count, Vec2 center, float radius, Random random, FlockSettings settings = null)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            var positions = new Vec2[count];
            for (int i = 0; i < count; i++)
            {
                double angle = random.NextDouble() * 2.0 * Math.PI;
                double distance = Math.Sqrt(random.NextDouble()) * radius;
                positions[i] = center + new Vec2((float)(Math.Cos(angle) * distance), (float)(Math.Sin(angle) * distance));
            }
            return new Flock(positions, settings);
        }

        public IReadOnlyList<Boid> Boids => boids;
        public FlockSettings Settings => settings;

        public Vec2 Center
        {
            get
            {
                Vec2 sum = Vec2.Zero;
                foreach (Boid boid in boids) sum += boid.Position;
                return sum / boids.Count;
            }
        }

        // Distancia media de los peces al centro: cuánto se abrió la bandada.
        public float Spread
        {
            get
            {
                Vec2 center = Center;
                float sum = 0f;
                foreach (Boid boid in boids) sum += boid.Position.DistanceTo(center);
                return sum / boids.Count;
            }
        }

        public void Step(Vec2 goal, float calm, float deltaSeconds, Vec2 boundsMin, Vec2 boundsMax)
        {
            if (deltaSeconds <= 0f) return;
            // Un cuadro lento (carga de escena, pausa del editor) se parte en pasos
            // cortos: con un paso largo las fuerzas se pasarían de largo y oscilarían.
            int steps = (int)Math.Ceiling(deltaSeconds / MaxStepSeconds);
            for (int i = 0; i < steps; i++) Integrate(goal, calm, deltaSeconds / steps, boundsMin, boundsMax);
        }

        private void Integrate(Vec2 goal, float calm, float deltaSeconds, Vec2 boundsMin, Vec2 boundsMax)
        {
            calm = Math.Max(0f, Math.Min(1f, calm));
            float fear = 1f - calm;
            float separationRadius = settings.SeparationRadius * (1f + settings.ScatterRadiusBoost * fear);
            float separationWeight = settings.Separation * (1f + settings.ScatterWeightBoost * fear);
            float seekWeight = settings.Seek * (settings.ScaredSeek + (1f - settings.ScaredSeek) * calm);

            // Primero todas las fuerzas con las posiciones de este cuadro y después
            // se mueve: el orden de los peces no cambia el resultado.
            for (int i = 0; i < boids.Count; i++)
            {
                Boid boid = boids[i];
                forces[i] = Separation(i, separationRadius) * separationWeight
                            + Alignment(i) * (settings.Alignment * calm)
                            + Cohesion(i) * (settings.Cohesion * calm)
                            + Arrive(boid, goal, settings.ArriveRadius) * seekWeight
                            + Contain(boid, boundsMin, boundsMax) * settings.Containment;
            }

            for (int i = 0; i < boids.Count; i++)
            {
                Boid boid = boids[i];
                boid.Velocity = (boid.Velocity + forces[i] * deltaSeconds).ClampLength(settings.MaxSpeed);
                boid.Position += boid.Velocity * deltaSeconds;
            }
        }

        // Empuja lejos de cada vecino demasiado cercano, más fuerte cuanto más se metió
        // en su radio. Crece desde cero en el borde del radio: si saltara de golpe, la
        // bandada temblaría al quedarse quieta.
        private Vec2 Separation(int index, float radius)
        {
            Boid boid = boids[index];
            Vec2 away = Vec2.Zero;
            for (int j = 0; j < boids.Count; j++)
            {
                if (j == index) continue;
                Vec2 offset = boid.Position - boids[j].Position;
                float distance = offset.Length;
                if (distance >= radius) continue;
                // Dos peces en el mismo punto: se separan hacia lados opuestos según su número.
                Vec2 direction = distance > 1e-6f ? offset / distance : new Vec2(index < j ? -1f : 1f, 0f);
                away += direction * (1f - distance / radius);
            }
            if (away.Length < 1e-6f) return Vec2.Zero;
            return Push(away.Normalized * (settings.MaxSpeed * Math.Min(1f, away.Length)));
        }

        // Igualar la velocidad media de los vecinos (velocity matching de Reynolds).
        private Vec2 Alignment(int index)
        {
            Boid boid = boids[index];
            Vec2 sum = Vec2.Zero;
            int count = 0;
            for (int j = 0; j < boids.Count; j++)
            {
                if (j == index || boid.Position.DistanceTo(boids[j].Position) >= settings.NeighborRadius) continue;
                sum += boids[j].Velocity;
                count++;
            }
            return count == 0 ? Vec2.Zero : SteerTowards(boid, sum / count);
        }

        // Ir hacia el centro de los vecinos, moviéndose con ellos: la velocidad deseada
        // es la del grupo más un tirón hacia su centro. Así juntarse no frena a la
        // bandada cuando nada hacia la guía.
        private Vec2 Cohesion(int index)
        {
            Boid boid = boids[index];
            Vec2 positions = Vec2.Zero;
            Vec2 velocities = Vec2.Zero;
            int count = 0;
            for (int j = 0; j < boids.Count; j++)
            {
                if (j == index || boid.Position.DistanceTo(boids[j].Position) >= settings.NeighborRadius) continue;
                positions += boids[j].Position;
                velocities += boids[j].Velocity;
                count++;
            }
            if (count == 0) return Vec2.Zero;
            Vec2 toCenter = positions / count - boid.Position;
            Vec2 desired = velocities / count + toCenter * (settings.MaxSpeed / settings.NeighborRadius);
            return SteerTowards(boid, desired.ClampLength(settings.MaxSpeed));
        }

        // Seek con frenado: a toda velocidad lejos del objetivo, cada vez más lento al llegar.
        private Vec2 Arrive(Boid boid, Vec2 target, float slowingRadius)
        {
            Vec2 offset = target - boid.Position;
            float distance = offset.Length;
            float speed = settings.MaxSpeed * Math.Min(1f, distance / slowingRadius);
            return SteerTowards(boid, offset.Normalized * speed);
        }

        // Vuelve hacia adentro con más ganas cuanto más se salió (a 0,1 afuera, a toda velocidad).
        private Vec2 Contain(Boid boid, Vec2 min, Vec2 max)
        {
            Vec2 p = boid.Position;
            float x = p.X < min.X ? min.X - p.X : p.X > max.X ? max.X - p.X : 0f;
            float y = p.Y < min.Y ? min.Y - p.Y : p.Y > max.Y ? max.Y - p.Y : 0f;
            var back = new Vec2(x, y);
            if (back.Length < 1e-6f) return Vec2.Zero;
            return Push(back.Normalized * (settings.MaxSpeed * Math.Min(1f, back.Length / 0.1f)));
        }

        // Steering de Reynolds: fuerza = velocidad deseada − velocidad actual, con tope.
        private Vec2 SteerTowards(Boid boid, Vec2 desiredVelocity) =>
            ((desiredVelocity - boid.Velocity) * settings.Responsiveness).ClampLength(settings.MaxForce);

        // Empuje sin restar la velocidad actual: apartarse de un vecino o volver a la
        // zona no frena al pez, que sigue nadando con la bandada.
        private Vec2 Push(Vec2 velocity) => (velocity * settings.Responsiveness).ClampLength(settings.MaxForce);
    }
}
