// RF-14, RF-15: pruebas de Equilibrio sobre una sesión real
using System;
using System.Collections.Generic;
using System.Linq;
using MoviMente.Gestures;
using NUnit.Framework;

namespace MoviMente.Games.Equilibrio.Tests
{
    public sealed class EquilibrioTests
    {
        private const float Frame = 1f / 60f;

        private EquilibrioRules rules;
        private GameSession session;
        private List<TrialResult> trials;
        private float tiltX;

        private void Start(Difficulty difficulty = Difficulty.Medium, int seed = 7)
        {
            var definition = EquilibrioGame.CreateDefinition(() => new Random(seed), r => rules = r);
            tiltX = 0f;
            session = new GameSession(definition, difficulty, _ => new TiltAxes(tiltX, 0f));
            trials = new List<TrialResult>();
            session.TrialReported += trials.Add;
            session.BeginCountdown();
            session.Tick(GameSession.CountdownSeconds);
        }

        private void Run(float seconds, Action eachFrame = null)
        {
            for (float t = 0f; t < seconds; t += Frame)
            {
                eachFrame?.Invoke();
                session.Tick(Frame);
            }
        }

        // Inclina lo justo para que la guía quede en esa X.
        private void GuideTo(float fieldX) => tiltX = fieldX / EquilibrioRules.LeaderReach;

        // Guía con calma hacia el aro más próximo, como lo haría un niño concentrado:
        // nunca cambia la inclinación más rápido de lo que asusta a los peces.
        private void FollowNextGate()
        {
            Gate next = rules.Gates.OrderBy(g => g.Y).FirstOrDefault();
            if (next == null) return;
            float target = next.X / EquilibrioRules.LeaderReach;
            float maxStep = rules.Tuning.CalmTiltRate * 0.5f * Frame;
            tiltX += Math.Max(-maxStep, Math.Min(maxStep, target - tiltX));
        }

        [Test]
        public void SeRegistraEnElCatalogo_SinGestosDiscretos()
        {
            var catalog = new MinigameCatalog();
            catalog.Register(EquilibrioGame.CreateDefinition());

            MinigameDefinition game = catalog.Find(EquilibrioGame.Id);
            Assert.That(game.SceneName, Is.EqualTo("Game_Equilibrio"));
            foreach (Difficulty d in new[] { Difficulty.Easy, Difficulty.Medium, Difficulty.Hard })
                Assert.That(game.Profile(d).Gestures, Is.Empty);
        }

        [Test]
        public void LaBandadaSigueLaInclinacion()
        {
            Start();
            tiltX = 0.5f;

            Run(3f);

            Assert.That(rules.Leader.X, Is.EqualTo(0.5f * EquilibrioRules.LeaderReach).Within(0.01f));
            Assert.That(rules.Flock.Center.X, Is.EqualTo(rules.Leader.X).Within(0.1f));
        }

        [Test]
        public void GuiarLaBandadaPorLosAros_SonAciertosConTiempoDeReaccion()
        {
            Start();

            Run(40f, FollowNextGate);

            Assert.That(trials.Count, Is.GreaterThan(10));
            Assert.That(trials.All(t => t.Outcome == TrialOutcome.Hit), Is.True,
                string.Join(", ", trials.Select(t => t.Outcome)));
            Assert.That(trials.All(t => t.ReactionSeconds >= 0f), Is.True);
        }

        [Test]
        public void DejarLaBandadaLejosDelAro_EsOmision()
        {
            Start();
            Run(0.5f);
            Gate gate = null;
            rules.GateSpawned += g => gate ??= g;
            Run(rules.Tuning.GateIntervalSeconds + 0.1f);
            Assert.That(gate, Is.Not.Null);

            // La guía al lado contrario del aro, con calma.
            float away = gate.X > 0f ? -0.8f : 0.8f;
            Run(rules.Tuning.GateTravelSeconds + 0.2f, () => tiltX += Math.Max(-0.01f, Math.Min(0.01f, away - tiltX)));

            TrialResult first = trials.First();
            Assert.That(first.Outcome, Is.EqualTo(TrialOutcome.Omission));
            Assert.That(first.ReactionSeconds, Is.Null);
            Assert.That(trials.Any(t => t.Outcome == TrialOutcome.Error), Is.False, "Equilibrio no tiene errores de comisión");
        }

        [Test]
        public void InclinarDeGolpe_AsustaALosPecesYLaBandadaSeAbre()
        {
            Start();
            Run(2f);
            float calmSpread = rules.Flock.Spread;

            // De un lado al otro varias veces por segundo.
            int frame = 0;
            Run(2f, () => tiltX = (frame++ / 10) % 2 == 0 ? 1f : -1f);

            Assert.That(rules.Calm, Is.LessThan(0.3f));
            Assert.That(rules.Flock.Spread, Is.GreaterThan(calmSpread * 1.5f));
        }

        [Test]
        public void MoverseDespacio_NoAsustaYLaCalmaVuelveSola()
        {
            Start();
            int frame = 0;
            Run(1f, () => tiltX = (frame++ / 10) % 2 == 0 ? 1f : -1f);
            Assert.That(rules.Calm, Is.LessThan(1f));

            // Barrido lento de un lado al otro: no asusta, y la calma se recupera.
            tiltX = 0f;
            Run(4f, () => tiltX = Math.Min(1f, tiltX + 0.5f * Frame));

            Assert.That(rules.Calm, Is.EqualTo(1f));
        }

        [Test]
        public void MasDificil_ArosMasAngostosMasSeguidosYMenosToleranciaAlMovimientoBrusco()
        {
            EquilibrioTuning easy = EquilibrioTuning.Easy, medium = EquilibrioTuning.Medium, hard = EquilibrioTuning.Hard;

            Assert.That(hard.GateHalfWidth, Is.LessThan(medium.GateHalfWidth));
            Assert.That(medium.GateHalfWidth, Is.LessThan(easy.GateHalfWidth));
            Assert.That(hard.GateIntervalSeconds, Is.LessThan(medium.GateIntervalSeconds));
            Assert.That(medium.GateIntervalSeconds, Is.LessThan(easy.GateIntervalSeconds));
            Assert.That(hard.CalmTiltRate, Is.LessThan(medium.CalmTiltRate));
            Assert.That(medium.CalmTiltRate, Is.LessThan(easy.CalmTiltRate));
        }

        [Test]
        public void EnDificil_GuiarConCalmaTambienAlcanza()
        {
            Start(Difficulty.Hard);

            Run(40f, FollowNextGate);

            int hits = trials.Count(t => t.Outcome == TrialOutcome.Hit);
            Assert.That(hits, Is.GreaterThanOrEqualTo((int)(trials.Count * 0.8f)),
                string.Join(", ", trials.Select(t => t.Outcome)));
        }

        [Test]
        public void ElCaminoUsaLosTresCarrilesYCambiaDeCarrilEnCadaAro()
        {
            Start(Difficulty.Hard, seed: 21);
            var lanes = new List<int>();
            rules.GateSpawned += g =>
            {
                Assert.That(Math.Abs(g.X), Is.LessThanOrEqualTo(EquilibrioRules.GateLimitX));
                lanes.Add((int)Math.Round(g.X / EquilibrioRules.LaneX));
            };

            Run(120f);

            Assert.That(lanes.Count, Is.GreaterThan(40));
            for (int i = 1; i < lanes.Count; i++) Assert.That(lanes[i], Is.Not.EqualTo(lanes[i - 1]));
            foreach (int lane in new[] { -1, 0, 1 })
                Assert.That(lanes.Count(l => l == lane), Is.GreaterThan(lanes.Count / 5), $"carril {lane}");
        }

        // Dos estrellas desbloquean la dificultad siguiente (SessionMetrics.TwoStarsRatio = 0,5):
        // con el celular quieto no alcanza, ni derecho, ni en un carril, ni entre dos carriles.
        [TestCase(Difficulty.Easy, 0f)]
        [TestCase(Difficulty.Medium, 0f)]
        [TestCase(Difficulty.Hard, 0f)]
        [TestCase(Difficulty.Easy, 0.73f)]
        [TestCase(Difficulty.Medium, -0.73f)]
        [TestCase(Difficulty.Hard, 0.73f)]
        [TestCase(Difficulty.Easy, 0.365f)]
        [TestCase(Difficulty.Medium, -0.365f)]
        [TestCase(Difficulty.Hard, 0.365f)]
        public void SinMoverElCelular_NoAlcanzaParaDosEstrellas(Difficulty difficulty, float heldTilt)
        {
            foreach (int seed in new[] { 1, 2, 3, 4, 5 })
            {
                Start(difficulty, seed);
                tiltX = heldTilt;

                Run(EquilibrioGame.CreateDefinition().Profile(difficulty).DurationSeconds);

                float hitRatio = (float)trials.Count(t => t.Outcome == TrialOutcome.Hit) / trials.Count;
                Assert.That(hitRatio, Is.LessThan(0.45f), $"semilla {seed}");
            }
        }

        [Test]
        public void MismaSemilla_MismaPartida()
        {
            Start(seed: 13);
            Run(30f, FollowNextGate);
            string first = string.Join(";", rules.Flock.Boids.Select(b => b.Position)) + "|" +
                           string.Join(";", rules.Gates.Select(g => g.X));

            Start(seed: 13);
            Run(30f, FollowNextGate);
            string second = string.Join(";", rules.Flock.Boids.Select(b => b.Position)) + "|" +
                            string.Join(";", rules.Gates.Select(g => g.X));
            Assert.That(second, Is.EqualTo(first));
        }

        [Test]
        public void EnPausa_NadaSeMueve()
        {
            Start();
            Run(3f);
            string before = string.Join(";", rules.Flock.Boids.Select(b => b.Position)) + "|" +
                            string.Join(";", rules.Gates.Select(g => g.Y));
            int reported = trials.Count;
            session.PauseByPlayer();
            tiltX = 1f;

            Run(5f);

            string after = string.Join(";", rules.Flock.Boids.Select(b => b.Position)) + "|" +
                           string.Join(";", rules.Gates.Select(g => g.Y));
            Assert.That(after, Is.EqualTo(before));
            Assert.That(trials.Count, Is.EqualTo(reported));
        }
    }
}
