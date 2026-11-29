// RF-12: repetir una secuencia de gestos que crece en cada ronda (memoria de trabajo)
using System;
using System.Collections.Generic;
using MoviMente.Gestures;

namespace MoviMente.Games.SigueLaSecuencia
{
    public enum SequencePhase
    {
        // Antes de empezar (instrucciones y cuenta regresiva).
        Waiting,
        // La TV muestra la secuencia, paso a paso. Los gestos no cuentan.
        Watch,
        // Turno del jugador: repite la secuencia con el mando.
        Repeat,
        // Pausa corta después de cada ronda, para el refuerzo.
        Feedback,
    }

    // Cada gesto pedido es un ensayo: el correcto es acierto, otro gesto es error y
    // ninguno a tiempo es omisión. Si repite la ronda entera, la secuencia suma un
    // gesto; si se equivoca o no responde, se le vuelve a mostrar la misma (el error
    // se corrige, no se castiga: RNF-05) y, tras dos rondas falladas seguidas, se
    // acorta en uno.
    public sealed class SigueLaSecuenciaRules : MinigameRules
    {
        public const int PlayerSlot = 1;
        public const float FirstRoundDelaySeconds = 1f;
        public const float StepGapSeconds = 0.3f;
        public const float FeedbackSeconds = 1.2f;
        public const int FailuresBeforeShorter = 2;
        // En difícil el latigazo del swing puede pasar por una inclinación antes de
        // reconocerse: una inclinación espera esto por si llega un swing, y después de
        // un swing se ignoran las inclinaciones del rebote.
        public const float SwingWindowSeconds = 0.15f;
        public const float SwingReboundSeconds = 0.4f;

        private static readonly GestureType[] Directions =
        {
            GestureType.TiltLeft, GestureType.TiltRight, GestureType.TiltForward, GestureType.TiltBack,
        };

        private readonly Random random;
        private readonly List<GestureType> sequence = new List<GestureType>();
        private readonly List<GestureType> symbols = new List<GestureType>(Directions);
        private SecuenciaTuning tuning = SecuenciaTuning.Medium;
        private float phaseStartedAt;
        private float promptAt;
        private int lastShown = -1;
        private int failedRounds;
        private bool lastRoundPassed;
        private GestureType? pending;
        private float pendingAt;
        private float lastSwingAt = float.NegativeInfinity;

        public SigueLaSecuenciaRules(Random random) =>
            this.random = random ?? throw new ArgumentNullException(nameof(random));

        // Largo de la secuencia de la ronda que empieza.
        public event Action<int> RoundStarted;
        public event Action<int, GestureType> StepShown;
        public event Action TurnStarted;
        // Paso, gesto que hizo y si era el pedido.
        public event Action<int, GestureType, bool> InputJudged;
        // true si repitió la ronda entera.
        public event Action<bool> RoundFinished;

        public SequencePhase Phase { get; private set; } = SequencePhase.Waiting;
        public IReadOnlyList<GestureType> Sequence => sequence;
        public IReadOnlyList<GestureType> Symbols => symbols;
        // Paso que la TV muestra encendido ahora; -1 entre pasos o fuera de Watch.
        public int ShownIndex { get; private set; } = -1;
        // Cuántos pasos de la ronda ya repitió bien.
        public int InputIndex { get; private set; }
        public SecuenciaTuning Tuning => tuning;

        public override void OnStart()
        {
            tuning = SecuenciaTuning.For(Context.Difficulty);
            if (tuning.UsesSwing) symbols.Add(GestureType.Swing);
            while (sequence.Count < tuning.StartLength) sequence.Add(NextSymbol());
            StartRound(Context.ElapsedSeconds + FirstRoundDelaySeconds);
        }

        public override void OnTick(float deltaSeconds)
        {
            float now = Context.ElapsedSeconds;
            switch (Phase)
            {
                case SequencePhase.Watch:
                    Show(now);
                    break;
                case SequencePhase.Repeat:
                    ResolvePending(now);
                    if (Phase == SequencePhase.Repeat && now - promptAt >= tuning.InputTimeoutSeconds)
                    {
                        Context.Report(TrialOutcome.Omission, PlayerSlot);
                        FinishRound(false, now);
                    }
                    break;
                case SequencePhase.Feedback:
                    if (now - phaseStartedAt >= FeedbackSeconds) NextRound(now);
                    break;
            }
        }

        public override void OnGesture(GestureEvent gesture)
        {
            if (Phase != SequencePhase.Repeat) return;
            float now = Context.ElapsedSeconds;
            if (gesture.Type == GestureType.Swing)
            {
                // La inclinación que esperaba era el comienzo del latigazo.
                pending = null;
                lastSwingAt = now;
                Judge(GestureType.Swing, now);
                return;
            }
            if (now - lastSwingAt < SwingReboundSeconds) return;
            if (tuning.UsesSwing)
            {
                pending = gesture.Type;
                pendingAt = now;
                return;
            }
            Judge(gesture.Type, now);
        }

        private void StartRound(float at)
        {
            Phase = SequencePhase.Watch;
            phaseStartedAt = at;
            ShownIndex = -1;
            lastShown = -1;
            InputIndex = 0;
            pending = null;
            RoundStarted?.Invoke(sequence.Count);
        }

        // Paso i encendido durante StepSeconds, con StepGapSeconds apagado entre pasos.
        private void Show(float now)
        {
            float t = now - phaseStartedAt;
            if (t < 0f)
            {
                ShownIndex = -1;
                return;
            }
            float slot = tuning.StepSeconds + StepGapSeconds;
            int index = (int)(t / slot);
            if (index >= sequence.Count)
            {
                ShownIndex = -1;
                Phase = SequencePhase.Repeat;
                promptAt = now;
                TurnStarted?.Invoke();
                return;
            }
            bool lit = t - index * slot < tuning.StepSeconds;
            ShownIndex = lit ? index : -1;
            if (!lit || index == lastShown) return;
            lastShown = index;
            StepShown?.Invoke(index, sequence[index]);
        }

        private void ResolvePending(float now)
        {
            if (pending == null || now - pendingAt < SwingWindowSeconds) return;
            GestureType given = pending.Value;
            pending = null;
            Judge(given, pendingAt);
        }

        private void Judge(GestureType given, float at)
        {
            bool correct = given == sequence[InputIndex];
            Context.Report(correct ? TrialOutcome.Hit : TrialOutcome.Error, PlayerSlot, at - promptAt);
            InputJudged?.Invoke(InputIndex, given, correct);
            if (!correct)
            {
                FinishRound(false, at);
                return;
            }
            InputIndex++;
            promptAt = at;
            if (InputIndex == sequence.Count) FinishRound(true, at);
        }

        private void FinishRound(bool passed, float at)
        {
            Phase = SequencePhase.Feedback;
            phaseStartedAt = at;
            pending = null;
            lastRoundPassed = passed;
            failedRounds = passed ? 0 : failedRounds + 1;
            RoundFinished?.Invoke(passed);
        }

        private void NextRound(float now)
        {
            if (lastRoundPassed)
            {
                // Al tope ya no crece: sigue con una secuencia nueva del mismo largo.
                if (sequence.Count < tuning.MaxLength) sequence.Add(NextSymbol());
                else Regenerate();
            }
            else if (failedRounds >= FailuresBeforeShorter && sequence.Count > tuning.StartLength)
            {
                sequence.RemoveAt(sequence.Count - 1);
                failedRounds = 0;
            }
            StartRound(now);
        }

        private void Regenerate()
        {
            int length = sequence.Count;
            sequence.Clear();
            while (sequence.Count < length) sequence.Add(NextSymbol());
        }

        // Nunca tres iguales seguidos: cuesta contarlos y no ejercita la memoria.
        private GestureType NextSymbol()
        {
            int n = sequence.Count;
            GestureType next;
            do next = symbols[random.Next(symbols.Count)];
            while (n >= 2 && sequence[n - 1] == next && sequence[n - 2] == next);
            return next;
        }
    }
}
