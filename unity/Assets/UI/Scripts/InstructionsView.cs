// RF-10: la demostración del gesto, lo único que se anima en bucle (RNF-05)
using UnityEngine;
using UnityEngine.UIElements;

namespace MoviMente.UI
{
    internal sealed class InstructionsView
    {
        // docs/ux/sistema-visual.md §5: ciclo de 2,4 s, celular ±18° y canasta ±170 px.
        private const float CycleSeconds = 2.4f;
        private const float TiltDegrees = 18f;
        private const float SlidePixels = 170f;
        // Swing: el celular va de -35° a +35° de golpe y vuelve despacio.
        private const float SwingDegrees = 35f;
        private const float FruitRisePixels = 260f;
        private const float HalfDriftPixels = 120f;
        private const float HalfDropPixels = 70f;
        private const float HalfTurnDegrees = 25f;
        // Equilibrio: inclinación lenta; el pez se desliza siguiéndola.
        private const float BalanceCycle = 3.2f;
        private const float FishSlidePixels = 150f;
        // Sigue la secuencia: tres movimientos y una pausa antes de repetir.
        private const float SequenceCycle = 3.6f;

        private readonly VisualElement demo;
        private readonly VisualElement phone;
        private readonly VisualElement basket;
        private readonly VisualElement leftHalf;
        private readonly VisualElement rightHalf;
        private readonly VisualElement cut;
        private readonly VisualElement fish;
        private readonly VisualElement[] steps;
        private GestureDemo shown;

        public InstructionsView(VisualElement instructions)
        {
            demo = instructions.Q("demo");
            phone = instructions.Q("demo-celular");
            basket = instructions.Q("demo-canasta");
            leftHalf = instructions.Q("demo-fruta-izquierda");
            rightHalf = instructions.Q("demo-fruta-derecha");
            cut = instructions.Q("demo-tajo");
            fish = instructions.Q("demo-pez");
            steps = new[]
            {
                instructions.Q("demo-paso-0"),
                instructions.Q("demo-paso-1"),
                instructions.Q("demo-paso-2"),
            };
        }

        // Sin demostración conocida, la caja no se muestra: mejor nada que un gesto equivocado.
        public void Show(GestureDemo next)
        {
            shown = next;
            demo.style.display = next == GestureDemo.None ? DisplayStyle.None : DisplayStyle.Flex;
            demo.EnableInClassList("demo--swing", next == GestureDemo.Swing);
            demo.EnableInClassList("demo--equilibrio", next == GestureDemo.Balance);
            demo.EnableInClassList("demo--secuencia", next == GestureDemo.Sequence);
            // El celular es compartido: lo dejo en reposo y cada Tick lo vuelve a animar.
            phone.style.rotate = new Rotate(new Angle(0f, AngleUnit.Degree));
            phone.style.translate = new Translate(0f, 0f);
        }

        public void Tick(float now)
        {
            if (shown == GestureDemo.Tilt) TickTilt(now);
            else if (shown == GestureDemo.Swing) TickSwing(now);
            else if (shown == GestureDemo.Balance) TickBalance(now);
            else if (shown == GestureDemo.Sequence) TickSequence(now);
        }

        // Un coseno da la ida y vuelta suave de la maqueta: arranca inclinado a la
        // izquierda y la canasta sigue al celular.
        private void TickTilt(float now)
        {
            float wave = -Mathf.Cos(2f * Mathf.PI * now / CycleSeconds);
            phone.style.rotate = new Rotate(new Angle(TiltDegrees * wave, AngleUnit.Degree));
            basket.style.translate = new Translate(SlidePixels * wave, 0f);
        }

        // Equilibrio: el celular se inclina despacio y el pez se desliza siguiéndolo,
        // con un leve vaivén vertical.
        private void TickBalance(float now)
        {
            float wave = -Mathf.Cos(2f * Mathf.PI * now / BalanceCycle);
            phone.style.rotate = new Rotate(new Angle(TiltDegrees * wave, AngleUnit.Degree));
            float bob = 10f * Mathf.Sin(4f * Mathf.PI * now / BalanceCycle);
            fish.style.translate = new Translate(FishSlidePixels * wave, bob);
        }

        // Sigue la secuencia: tres movimientos en orden (izquierda, arriba, derecha) y
        // una pausa antes de repetir; cada ficha se enciende a su turno.
        private void TickSequence(float now)
        {
            float p = Mathf.Repeat(now, SequenceCycle) / SequenceCycle;
            int active = -1;
            float lean = 0f;
            float lift = 0f;
            if (p < 0.22f) { active = 0; lean = -1f; }
            else if (p < 0.44f) { active = 1; lift = -1f; }
            else if (p < 0.66f) { active = 2; lean = 1f; }
            for (int i = 0; i < steps.Length; i++) steps[i].EnableInClassList("activo", i == active);
            phone.style.rotate = new Rotate(new Angle(TiltDegrees * 0.85f * lean, AngleUnit.Degree));
            // Poco alzado: en "adelante" el celular no debe tocar el borde de la caja.
            phone.style.translate = new Translate(0f, 14f * lift);
        }

        // La fruta sube a la franja, el celular da el latigazo, aparece el tajo, la
        // fruta se parte y el celular vuelve despacio a su lugar.
        private void TickSwing(float now)
        {
            float p = Mathf.Repeat(now, CycleSeconds) / CycleSeconds;

            phone.style.rotate = new Rotate(new Angle(SwingDegrees * Swing(p), AngleUnit.Degree));

            float rise = 1f - EaseOut(Mathf.InverseLerp(0f, 0.35f, p));
            float split = Mathf.InverseLerp(0.45f, 0.75f, p);
            float fruitOpacity = p < 0.45f ? 1f : 1f - split;
            PaintHalf(leftHalf, -1f, rise, split, fruitOpacity);
            PaintHalf(rightHalf, 1f, rise, split, fruitOpacity);

            cut.style.opacity = p < 0.4f ? 0f : 1f - Mathf.InverseLerp(0.4f, 0.62f, p);
        }

        // De -1 a 1: quieto, latigazo rápido, pausa arriba y vuelta despacio.
        private static float Swing(float p)
        {
            if (p < 0.35f) return -1f;
            if (p < 0.45f) return Mathf.Lerp(-1f, 1f, EaseIn(Mathf.InverseLerp(0.35f, 0.45f, p)));
            if (p < 0.6f) return 1f;
            return Mathf.Lerp(1f, -1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 0.95f, p)));
        }

        private static void PaintHalf(VisualElement half, float side, float rise, float split, float opacity)
        {
            half.style.translate = new Translate(side * HalfDriftPixels * split,
                FruitRisePixels * rise + HalfDropPixels * split * split);
            half.style.rotate = new Rotate(new Angle(side * HalfTurnDegrees * split, AngleUnit.Degree));
            half.style.opacity = opacity;
        }

        private static float EaseIn(float t) => t * t;

        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
    }
}
