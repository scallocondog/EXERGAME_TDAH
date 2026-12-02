// RF-08: pruebas del objetivo y del suavizado de la mira continua del menú
using MoviMente.Gestures;
using NUnit.Framework;
using UnityEngine;

namespace MoviMente.UI.Tests
{
    public sealed class ScreenPointerTests
    {
        [Test]
        public void InclinacionNeutra_CentraLaMira()
        {
            Assert.That(ScreenPointer.Target(TiltAxes.Neutral, 1f, false),
                Is.EqualTo(new Vector2(0.5f, 0.5f)));
        }

        [TestCase(1f, 1f, 1f)]
        [TestCase(-1f, 1f, 0f)]
        [TestCase(1f, 2f, 1f)]
        [TestCase(-1f, 2f, 0f)]
        public void InclinacionExtrema_LimitaLaMiraALaPantalla(float tilt, float sensibilidad, float esperado)
        {
            Vector2 target = ScreenPointer.Target(new TiltAxes(tilt, tilt), sensibilidad, false);
            Assert.That(target, Is.EqualTo(new Vector2(esperado, esperado)));
        }

        [TestCase(1f, false, 1f)]
        [TestCase(1f, true, 0f)]
        [TestCase(-1f, false, 0f)]
        [TestCase(-1f, true, 1f)]
        public void InvertirY_CambiaElSentidoVertical(float y, bool invertirY, float esperado)
        {
            Vector2 target = ScreenPointer.Target(new TiltAxes(0.5f, y), 1f, invertirY);
            Assert.That(target.x, Is.EqualTo(0.75f));
            Assert.That(target.y, Is.EqualTo(esperado));
        }

        [Test]
        public void SensibilidadCero_MantieneLaMiraCentrada()
        {
            Assert.That(ScreenPointer.Target(new TiltAxes(1f, -1f), 0f, false),
                Is.EqualTo(new Vector2(0.5f, 0.5f)));
        }

        [TestCase(0.1f, 0.9f)]
        [TestCase(0.9f, 0.1f)]
        public void Suavizado_SeAcercaSinSobrepasarEnAmbosEjes(float inicio, float fin)
        {
            var actual = new Vector2(inicio, 1f - inicio);
            var objetivo = new Vector2(fin, 1f - fin);
            for (int i = 0; i < 60; i++)
            {
                Vector2 siguiente = ScreenPointer.Smooth(actual, objetivo, 12f, 1f / 60f);
                Assert.That(Vector2.Distance(siguiente, objetivo),
                    Is.LessThan(Vector2.Distance(actual, objetivo)));
                Assert.That(siguiente.x, Is.InRange(Mathf.Min(actual.x, objetivo.x), Mathf.Max(actual.x, objetivo.x)));
                Assert.That(siguiente.y, Is.InRange(Mathf.Min(actual.y, objetivo.y), Mathf.Max(actual.y, objetivo.y)));
                actual = siguiente;
            }
        }

        [TestCase(0f)]
        [TestCase(-0.1f)]
        public void TiempoNoPositivo_NoMueveLaMira(float dt)
        {
            var actual = new Vector2(0.2f, 0.8f);
            Assert.That(ScreenPointer.Smooth(actual, Vector2.one, 12f, dt), Is.EqualTo(actual));
        }

        [TestCase(0f)]
        [TestCase(-12f)]
        public void SuavizadoNoPositivo_NoMueveLaMira(float suavizado)
        {
            var actual = new Vector2(0.2f, 0.8f);
            Assert.That(ScreenPointer.Smooth(actual, Vector2.one, suavizado, 0.1f), Is.EqualTo(actual));
        }

        [Test]
        public void TiempoGrande_AlcanzaElObjetivoSinSobrepasarlo()
        {
            Assert.That(ScreenPointer.Smooth(Vector2.zero, Vector2.one, 12f, 100f), Is.EqualTo(Vector2.one));
        }

        [Test]
        public void DividirElTiempo_ConservaElSeguimientoExponencial()
        {
            Vector2 unPaso = ScreenPointer.Smooth(Vector2.zero, Vector2.one, 12f, 0.1f);
            Vector2 diezPasos = Vector2.zero;
            for (int i = 0; i < 10; i++) diezPasos = ScreenPointer.Smooth(diezPasos, Vector2.one, 12f, 0.01f);
            Assert.That(Vector2.Distance(unPaso, diezPasos), Is.LessThan(0.000001f));
        }
    }
}
