// RF-14: pruebas del flocking, cada regla por separado y la bandada completa
using System;
using System.Linq;
using NUnit.Framework;

namespace MoviMente.Games.Equilibrio.Tests
{
    public sealed class FlockTests
    {
        private const float Frame = 1f / 60f;
        private static readonly Vec2 Min = new Vec2(-5f, -5f);
        private static readonly Vec2 Max = new Vec2(5f, 5f);

        // Solo la regla pedida; las demás en cero.
        private static FlockSettings Only(float separation = 0f, float alignment = 0f, float cohesion = 0f, float seek = 0f) =>
            new FlockSettings { Separation = separation, Alignment = alignment, Cohesion = cohesion, Seek = seek, Containment = 0f };

        private static void Run(Flock flock, Vec2 goal, float seconds, float calm = 1f)
        {
            for (float t = 0f; t < seconds; t += Frame) flock.Step(goal, calm, Frame, Min, Max);
        }

        [Test]
        public void Separacion_ApartaADosPecesMuyJuntos()
        {
            var flock = new Flock(new[] { new Vec2(0f, 0f), new Vec2(0.03f, 0f) }, Only(separation: 1f));

            Run(flock, Vec2.Zero, 1f);

            Assert.That(flock.Boids[0].Position.DistanceTo(flock.Boids[1].Position), Is.GreaterThan(0.1f));
            Assert.That(flock.Boids[0].Position.X, Is.LessThan(0f), "cada uno se va para su lado");
        }

        [Test]
        public void Cohesion_JuntaALosPecesDispersos()
        {
            var flock = new Flock(new[] { new Vec2(-0.15f, 0f), new Vec2(0.15f, 0f), new Vec2(0f, 0.15f), new Vec2(0f, -0.15f) },
                Only(cohesion: 1f));
            float before = flock.Spread;

            Run(flock, Vec2.Zero, 1f);

            Assert.That(flock.Spread, Is.LessThan(before * 0.5f));
        }

        [Test]
        public void Alineacion_IgualaLaVelocidadDeLosVecinos()
        {
            // Lentos, para que sigan siendo vecinos mientras se alinean.
            var flock = new Flock(new[] { new Vec2(0f, 0f), new Vec2(0.1f, 0f), new Vec2(0f, 0.1f) },
                new[] { new Vec2(0.3f, 0f), new Vec2(0f, 0.3f), new Vec2(-0.15f, 0.15f) }, Only(alignment: 1f));

            Run(flock, Vec2.Zero, 1f);

            Vec2 first = flock.Boids[0].Velocity;
            foreach (Boid boid in flock.Boids) Assert.That(boid.Velocity.DistanceTo(first), Is.LessThan(0.05f));
        }

        [Test]
        public void Seguimiento_LlevaLaBandadaHastaLaGuiaYFrena()
        {
            Flock flock = Flock.Spawn(10, new Vec2(-0.6f, 0f), 0.15f, new Random(3));
            var goal = new Vec2(0.6f, 0f);

            Run(flock, goal, 3f);

            Assert.That(flock.Center.DistanceTo(goal), Is.LessThan(0.1f));
            Assert.That(flock.Boids.Max(b => b.Velocity.Length), Is.LessThan(0.2f), "al llegar se queda casi quieta");
        }

        // Juntarse y separarse no pueden frenar a la bandada entera: si frenaran,
        // llegaría tarde a los aros aunque el jugador guíe bien.
        [Test]
        public void LejosDeLaGuia_LaBandadaNadaCasiAVelocidadMaxima()
        {
            Flock flock = Flock.Spawn(10, new Vec2(-3f, 0f), 0.15f, new Random(3));

            Run(flock, new Vec2(3f, 0f), 1.5f);

            float average = flock.Boids.Average(b => b.Velocity.X);
            Assert.That(average, Is.GreaterThan(flock.Settings.MaxSpeed * 0.85f));
        }

        [Test]
        public void ConSeparacion_LosPecesNoSeAmontonanSobreLaGuia()
        {
            Flock flock = Flock.Spawn(10, Vec2.Zero, 0.15f, new Random(3));

            Run(flock, Vec2.Zero, 3f);

            float closest = float.MaxValue;
            for (int i = 0; i < flock.Boids.Count; i++)
            for (int j = i + 1; j < flock.Boids.Count; j++)
                closest = Math.Min(closest, flock.Boids[i].Position.DistanceTo(flock.Boids[j].Position));
            Assert.That(closest, Is.GreaterThan(0.04f));
        }

        [Test]
        public void ConMiedo_LaBandadaSeAbreYConCalmaSeVuelveAJuntar()
        {
            Flock flock = Flock.Spawn(10, Vec2.Zero, 0.15f, new Random(3));
            Run(flock, Vec2.Zero, 3f);
            float calmSpread = flock.Spread;

            Run(flock, Vec2.Zero, 1.5f, calm: 0f);
            float scaredSpread = flock.Spread;
            Run(flock, Vec2.Zero, 3f);

            Assert.That(scaredSpread, Is.GreaterThan(calmSpread * 1.5f));
            Assert.That(flock.Spread, Is.LessThan(calmSpread * 1.2f));
        }

        [Test]
        public void LaVelocidadNuncaPasaElMaximo_AunqueArranqueMasRapido()
        {
            var flock = new Flock(new[] { new Vec2(-3f, 0f), new Vec2(-3f, 0.05f), new Vec2(-3.05f, 0f) },
                new[] { new Vec2(4f, 0f), new Vec2(0f, -4f), new Vec2(3f, 3f) });

            for (int i = 0; i < 120; i++)
            {
                flock.Step(new Vec2(3f, 0f), 0f, Frame, Min, Max);
                foreach (Boid boid in flock.Boids)
                    Assert.That(boid.Velocity.Length, Is.LessThanOrEqualTo(flock.Settings.MaxSpeed + 1e-4f));
            }
        }

        [Test]
        public void FueraDeSuZona_ElPezVuelve()
        {
            var flock = new Flock(new[] { new Vec2(1f, 0f) },
                new FlockSettings { Separation = 0f, Alignment = 0f, Cohesion = 0f, Seek = 0f, Containment = 2f });

            for (float t = 0f; t < 2f; t += Frame) flock.Step(Vec2.Zero, 1f, Frame, new Vec2(-0.5f, -0.5f), new Vec2(0.5f, 0.5f));

            Assert.That(flock.Boids[0].Position.X, Is.LessThan(0.6f));
        }

        [Test]
        public void UnCuadroLento_DaLoMismoQueVariosCuadrosCortos()
        {
            Flock slow = Flock.Spawn(10, Vec2.Zero, 0.15f, new Random(4));
            Flock smooth = Flock.Spawn(10, Vec2.Zero, 0.15f, new Random(4));
            var goal = new Vec2(0.5f, 0.2f);

            slow.Step(goal, 1f, 0.25f, Min, Max);
            for (int i = 0; i < 15; i++) smooth.Step(goal, 1f, Frame, Min, Max);

            for (int i = 0; i < slow.Boids.Count; i++)
                Assert.That(slow.Boids[i].Position.DistanceTo(smooth.Boids[i].Position), Is.LessThan(1e-4f));
        }

        [Test]
        public void MismaSemilla_MismasPosiciones()
        {
            Flock a = Flock.Spawn(10, Vec2.Zero, 0.15f, new Random(9));
            Flock b = Flock.Spawn(10, Vec2.Zero, 0.15f, new Random(9));
            Run(a, new Vec2(0.4f, 0.1f), 2f);
            Run(b, new Vec2(0.4f, 0.1f), 2f);

            Assert.That(string.Join(";", b.Boids.Select(x => x.Position)), Is.EqualTo(string.Join(";", a.Boids.Select(x => x.Position))));
        }

        [Test]
        public void BandadaVacia_SeRechaza()
        {
            Assert.Throws<ArgumentException>(() => new Flock(Array.Empty<Vec2>()));
        }
    }
}
