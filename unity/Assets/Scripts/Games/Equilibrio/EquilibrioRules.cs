// RF-14: guiar la bandada por el camino de aros con el celular estable (autorregulación)
using System;
using System.Collections.Generic;

namespace MoviMente.Games.Equilibrio
{
    // El jugador inclina el celular y mueve una guía; los peces la siguen con
    // flocking. Los aros bajan por un camino que serpentea: si al menos
    // PassRatio de los peces cruza dentro del aro es acierto, si no, omisión.
    // Inclinar de golpe asusta a los peces y la bandada se abre; con calma se
    // vuelve a juntar sola. El error se corrige solo, no se castiga (RNF-05).
    public sealed class EquilibrioRules : MinigameRules
    {
        public const int PlayerSlot = 1;
        public const int BoidCount = 10;
        // Altura a la que nada la bandada; los aros se cuentan al llegar aquí.
        public const float FlockLineY = 0.22f;
        public const float GateSpawnY = 1f;
        // Inclinar del todo lleva la guía hasta aquí.
        public const float LeaderReach = 0.85f;
        public const float PassRatio = 0.6f;
        // Los aros quedan donde la guía los alcanza con margen.
        public const float GateLimitX = 0.7f;
        // Zona en la que nadan los peces.
        public static readonly Vec2 BoundsMin = new Vec2(-0.95f, FlockLineY - 0.16f);
        public static readonly Vec2 BoundsMax = new Vec2(0.95f, FlockLineY + 0.16f);

        private const float FirstGateDelaySeconds = 1f;
        private const float SpawnRadius = 0.15f;
        // Suaviza el temblor del sensor antes de medir qué tan brusco fue el movimiento.
        private const float TiltFollowRate = 10f;
        // Calma que se pierde por cada unidad de exceso de velocidad, y la que se recupera por segundo.
        private const float AgitationGain = 0.5f;
        private const float CalmRecoveryPerSecond = 0.4f;

        private readonly Random random;
        private readonly List<Gate> gates = new List<Gate>();
        private EquilibrioTuning tuning = EquilibrioTuning.Medium;
        private float smoothedTilt;
        private float nextGateAt;
        private float lastGateX;
        private int nextId;

        public EquilibrioRules(Random random)
        {
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            // La bandada existe desde antes de empezar: se ve en las instrucciones.
            Flock = Flock.Spawn(BoidCount, new Vec2(0f, FlockLineY), SpawnRadius, random);
            Leader = new Vec2(0f, FlockLineY);
        }

        public event Action<Gate> GateSpawned;
        // true si la bandada pasó por el aro.
        public event Action<Gate, bool> GateResolved;

        public Flock Flock { get; }
        public Vec2 Leader { get; private set; }
        // 1 = tranquilos; baja al inclinar de golpe y vuelve sola.
        public float Calm { get; private set; } = 1f;
        public IReadOnlyList<Gate> Gates => gates;
        public EquilibrioTuning Tuning => tuning;

        public override void OnStart()
        {
            tuning = EquilibrioTuning.For(Context.Difficulty);
            nextGateAt = Context.ElapsedSeconds + FirstGateDelaySeconds;
        }

        public override void OnTick(float deltaSeconds)
        {
            float now = Context.ElapsedSeconds;
            MoveLeader(deltaSeconds);
            Flock.Step(Leader, Calm, deltaSeconds, BoundsMin, BoundsMax);
            MoveGates(deltaSeconds, now);
            while (now >= nextGateAt)
            {
                SpawnGate(nextGateAt);
                nextGateAt += tuning.GateIntervalSeconds;
            }
        }

        // Fracción de peces que hoy cruzarían dentro del aro.
        public float InsideRatio(Gate gate)
        {
            int inside = 0;
            foreach (Boid boid in Flock.Boids)
            {
                if (Math.Abs(boid.Position.X - gate.X) <= gate.HalfWidth) inside++;
            }
            return (float)inside / Flock.Boids.Count;
        }

        // Posición, no velocidad: inclinar del todo lleva la guía al borde. Lo que
        // asusta es la rapidez del cambio de inclinación, no cuánto se inclina.
        private void MoveLeader(float deltaSeconds)
        {
            float tilt = Math.Max(-1f, Math.Min(1f, Context.GetTilt(PlayerSlot).X));
            float previous = smoothedTilt;
            smoothedTilt += (tilt - smoothedTilt) * (1f - (float)Math.Exp(-TiltFollowRate * deltaSeconds));
            Leader = new Vec2(smoothedTilt * LeaderReach, FlockLineY);

            if (deltaSeconds <= 0f) return;
            float excess = Math.Abs(smoothedTilt - previous) / deltaSeconds - tuning.CalmTiltRate;
            Calm = excess > 0f
                ? Math.Max(0f, Calm - excess * AgitationGain * deltaSeconds)
                : Math.Min(1f, Calm + CalmRecoveryPerSecond * deltaSeconds);
        }

        private void MoveGates(float deltaSeconds, float now)
        {
            float speed = (GateSpawnY - FlockLineY) / tuning.GateTravelSeconds;
            for (int i = gates.Count - 1; i >= 0; i--)
            {
                Gate gate = gates[i];
                gate.Y -= speed * deltaSeconds;
                bool aligned = InsideRatio(gate) >= PassRatio;
                if (aligned && gate.AlignedAt == null) gate.AlignedAt = now;
                if (gate.Y > FlockLineY) continue;

                gates.RemoveAt(i);
                if (aligned) Context.Report(TrialOutcome.Hit, PlayerSlot, gate.AlignedAt - gate.SpawnedAt);
                else Context.Report(TrialOutcome.Omission, PlayerSlot);
                GateResolved?.Invoke(gate, aligned);
            }
        }

        // El camino serpentea: cada aro se corre a un lado respecto del anterior,
        // y si se saldría del campo va hacia el otro.
        private void SpawnGate(float at)
        {
            float shift = tuning.MinShift + (float)random.NextDouble() * (tuning.MaxShift - tuning.MinShift);
            if (random.Next(2) == 0) shift = -shift;
            float x = lastGateX + shift;
            if (Math.Abs(x) > GateLimitX) x = lastGateX - shift;
            x = Math.Max(-GateLimitX, Math.Min(GateLimitX, x));
            lastGateX = x;

            var gate = new Gate(nextId++, x, tuning.GateHalfWidth, at, GateSpawnY);
            gates.Add(gate);
            GateSpawned?.Invoke(gate);
        }
    }
}
