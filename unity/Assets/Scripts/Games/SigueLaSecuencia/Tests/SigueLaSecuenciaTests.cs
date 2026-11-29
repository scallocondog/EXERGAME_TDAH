// RF-12, RF-15: pruebas de Sigue la secuencia sobre una sesión real
using System;
using System.Collections.Generic;
using System.Linq;
using MoviMente.Gestures;
using NUnit.Framework;

namespace MoviMente.Games.SigueLaSecuencia.Tests
{
    public sealed class SigueLaSecuenciaTests
    {
        private const float Frame = 1f / 60f;

        private SigueLaSecuenciaRules rules;
        private GameSession session;
        private List<TrialResult> trials;
        private List<GestureType> judged;

        private void Start(Difficulty difficulty = Difficulty.Medium, int seed = 7)
        {
            var definition = SigueLaSecuenciaGame.CreateDefinition(() => new Random(seed), r => rules = r);
            session = new GameSession(definition, difficulty, _ => TiltAxes.Neutral);
            trials = new List<TrialResult>();
            judged = new List<GestureType>();
            session.TrialReported += trials.Add;
            rules.InputJudged += (_, given, _) => judged.Add(given);
            session.BeginCountdown();
            session.Tick(GameSession.CountdownSeconds);
        }

        private void Run(float seconds)
        {
            for (float t = 0f; t < seconds; t += Frame) session.Tick(Frame);
        }

        private void Gesture(GestureType type) => session.HandleGesture(new GestureEvent(1, type, 1f, 0));

        private void WaitForTurn()
        {
            for (int i = 0; i < 6000 && rules.Phase != SequencePhase.Repeat; i++) session.Tick(Frame);
            Assert.That(rules.Phase, Is.EqualTo(SequencePhase.Repeat), "nunca llegó el turno del jugador");
        }

        // Repite la secuencia como un niño que la recuerda: un gesto por vez, sin apuro.
        private void RepeatSequence()
        {
            foreach (GestureType step in rules.Sequence.ToList())
            {
                Gesture(step);
                Run(0.5f);
            }
        }

        private GestureType WrongFor(GestureType expected) => rules.Symbols.First(s => s != expected);

        [Test]
        public void SeRegistraEnElCatalogo_ConInclinacionesYSwingEnDificil()
        {
            var catalog = new MinigameCatalog();
            catalog.Register(SigueLaSecuenciaGame.CreateDefinition());
            MinigameDefinition game = catalog.Find(SigueLaSecuenciaGame.Id);

            Assert.That(game.SceneName, Is.EqualTo("Game_SigueLaSecuencia"));
            Assert.That(game.Profile(Difficulty.Easy).Gestures, Has.Count.EqualTo(4).And.No.Member(GestureType.Swing));
            Assert.That(game.Profile(Difficulty.Medium).Gestures, Has.Count.EqualTo(4).And.No.Member(GestureType.Swing));
            Assert.That(game.Profile(Difficulty.Hard).Gestures, Has.Member(GestureType.Swing).And.No.Member(GestureType.Shake));
        }

        [Test]
        public void MuestraLaSecuenciaPasoAPaso_YDespuesEsElTurnoDelJugador()
        {
            Start();
            var shown = new List<(int Index, GestureType Type)>();
            rules.StepShown += (i, type) => shown.Add((i, type));
            float started = session.ElapsedSeconds;

            WaitForTurn();

            float expected = SigueLaSecuenciaRules.FirstRoundDelaySeconds
                             + rules.Sequence.Count * (SecuenciaTuning.Medium.StepSeconds + SigueLaSecuenciaRules.StepGapSeconds);
            Assert.That(rules.Sequence.Count, Is.EqualTo(SecuenciaTuning.Medium.StartLength));
            Assert.That(shown.Select(s => s.Index), Is.EqualTo(Enumerable.Range(0, rules.Sequence.Count)));
            Assert.That(shown.Select(s => s.Type), Is.EqualTo(rules.Sequence));
            Assert.That(session.ElapsedSeconds - started, Is.EqualTo(expected).Within(2 * Frame));
        }

        [Test]
        public void RepetirBien_SonAciertosConReaccion_YLaSecuenciaSumaUnGesto()
        {
            Start();
            WaitForTurn();
            List<GestureType> before = rules.Sequence.ToList();

            RepeatSequence();
            Run(SigueLaSecuenciaRules.FeedbackSeconds);

            Assert.That(trials.Count, Is.EqualTo(before.Count));
            Assert.That(trials.All(t => t.Outcome == TrialOutcome.Hit && t.ReactionSeconds >= 0f), Is.True);
            Assert.That(rules.Sequence.Count, Is.EqualTo(before.Count + 1));
            Assert.That(rules.Sequence.Take(before.Count), Is.EqualTo(before), "la secuencia crece al final, sin cambiar lo anterior");
        }

        [Test]
        public void ElTiempoDeReaccionSeMideDesdeElTurnoYDesdeElPasoAnterior()
        {
            Start();
            WaitForTurn();

            Run(0.5f);
            Gesture(rules.Sequence[0]);
            Run(0.3f);
            Gesture(rules.Sequence[1]);

            Assert.That(trials[0].ReactionSeconds, Is.EqualTo(0.5f).Within(2 * Frame));
            Assert.That(trials[1].ReactionSeconds, Is.EqualTo(0.3f).Within(2 * Frame));
        }

        [Test]
        public void Equivocarse_EsUnError_YSeVuelveAMostrarLaMisma()
        {
            Start();
            WaitForTurn();
            List<GestureType> before = rules.Sequence.ToList();

            Gesture(WrongFor(before[0]));
            Assert.That(rules.Phase, Is.EqualTo(SequencePhase.Feedback));
            Run(SigueLaSecuenciaRules.FeedbackSeconds + Frame);

            Assert.That(trials.Select(t => t.Outcome), Is.EqualTo(new[] { TrialOutcome.Error }));
            Assert.That(rules.Phase, Is.EqualTo(SequencePhase.Watch));
            Assert.That(rules.Sequence, Is.EqualTo(before));
        }

        [Test]
        public void NoResponder_EsOmision_YSeVuelveAMostrarLaMisma()
        {
            Start();
            WaitForTurn();
            List<GestureType> before = rules.Sequence.ToList();

            Run(SecuenciaTuning.Medium.InputTimeoutSeconds + 0.1f);

            Assert.That(trials.Count, Is.EqualTo(1));
            Assert.That(trials[0].Outcome, Is.EqualTo(TrialOutcome.Omission));
            Assert.That(trials[0].ReactionSeconds, Is.Null);
            Run(SigueLaSecuenciaRules.FeedbackSeconds);
            Assert.That(rules.Sequence, Is.EqualTo(before));
        }

        [Test]
        public void DosRondasFalladasSeguidas_AcortanLaSecuencia_PeroNuncaPorDebajoDelInicio()
        {
            Start();
            WaitForTurn();
            RepeatSequence();
            WaitForTurn();
            int grown = rules.Sequence.Count;

            for (int round = 0; round < 2; round++)
            {
                Gesture(WrongFor(rules.Sequence[0]));
                WaitForTurn();
            }
            Assert.That(rules.Sequence.Count, Is.EqualTo(grown - 1));

            for (int round = 0; round < 4; round++)
            {
                Gesture(WrongFor(rules.Sequence[0]));
                WaitForTurn();
            }
            Assert.That(rules.Sequence.Count, Is.EqualTo(SecuenciaTuning.Medium.StartLength));
        }

        [Test]
        public void LosGestosMientrasSeMuestra_NoCuentan()
        {
            Start();
            Run(SigueLaSecuenciaRules.FirstRoundDelaySeconds + 0.2f);
            Assert.That(rules.Phase, Is.EqualTo(SequencePhase.Watch));

            foreach (GestureType type in rules.Symbols) Gesture(type);
            Run(0.2f);

            Assert.That(trials, Is.Empty);
            Assert.That(rules.Phase, Is.EqualTo(SequencePhase.Watch));
        }

        [Test]
        public void NoPasaDelTope_YNuncaHayTresGestosIgualesSeguidos()
        {
            Start(Difficulty.Easy);
            int longest = 0;
            while (session.RemainingSeconds > 20f)
            {
                WaitForTurn();
                List<GestureType> s = rules.Sequence.ToList();
                for (int i = 2; i < s.Count; i++)
                    Assert.That(s[i] == s[i - 1] && s[i] == s[i - 2], Is.False, string.Join(",", s));
                longest = Math.Max(longest, s.Count);
                Assert.That(s.Count, Is.LessThanOrEqualTo(SecuenciaTuning.Easy.MaxLength));
                RepeatSequence();
            }

            Assert.That(longest, Is.EqualTo(SecuenciaTuning.Easy.MaxLength));
        }

        [Test]
        public void EnDificil_UnaInclinacionSeJuzgaRecienCuandoNoLlegoUnSwing()
        {
            Start(Difficulty.Hard);
            WaitForTurn();

            Gesture(GestureType.TiltLeft);
            Assert.That(judged, Is.Empty);
            Run(SigueLaSecuenciaRules.SwingWindowSeconds + 2 * Frame);

            Assert.That(judged, Is.EqualTo(new[] { GestureType.TiltLeft }));
        }

        [Test]
        public void EnDificil_ElSwingGanaALaInclinacionQueLoAcompaña_YElReboteNoCuenta()
        {
            // Una partida que empiece pidiendo un swing.
            int seed = 0;
            do Start(Difficulty.Hard, ++seed);
            while (rules.Sequence[0] != GestureType.Swing && seed < 200);
            Assert.That(rules.Sequence[0], Is.EqualTo(GestureType.Swing));
            WaitForTurn();

            Gesture(GestureType.TiltForward);
            Run(0.05f);
            Gesture(GestureType.Swing);
            Gesture(GestureType.TiltBack);
            Run(SigueLaSecuenciaRules.SwingWindowSeconds + 0.1f);

            Assert.That(judged, Is.EqualTo(new[] { GestureType.Swing }));
            Assert.That(trials.Single().Outcome, Is.EqualTo(TrialOutcome.Hit));
        }

        [Test]
        public void MismaSemilla_MismaPartida()
        {
            Start(seed: 13);
            Run(25f);
            string first = string.Join(",", rules.Sequence) + rules.Phase;

            Start(seed: 13);
            Run(25f);
            Assert.That(string.Join(",", rules.Sequence) + rules.Phase, Is.EqualTo(first));
        }

        [Test]
        public void EnPausa_NoCorreElTiempoParaResponder()
        {
            Start();
            WaitForTurn();
            session.PauseByPlayer();

            Run(SecuenciaTuning.Medium.InputTimeoutSeconds * 2f);
            Gesture(rules.Sequence[0]);

            Assert.That(trials, Is.Empty);
            Assert.That(rules.Phase, Is.EqualTo(SequencePhase.Repeat));
        }
    }
}
