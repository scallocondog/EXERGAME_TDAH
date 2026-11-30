// RF-04, RF-08, RF-09: un mando simulado que habla el protocolo, para probar escenas sin celular
using System.Collections;
using System.Globalization;
using MoviMente.Gestures;
using MoviMente.Net;
using MoviMente.UI;
using NUnit.Framework;
using UnityEngine;

namespace MoviMente.Games.Tests
{
    // Manda a GameLink los mismos mensajes que reenvía el servidor (docs/protocolo-ws.md):
    // conexión del mando, botones y muestras de movimiento. Así la prueba recorre el
    // mismo camino que el celular real: GameLink → PadInputHub → reconocedor de gestos.
    public sealed class MandoSimulado
    {
        private const int Slot = 1;
        private const float TiltDegrees = 35f;

        private readonly CoreSystems core;
        private GestureType? lastGesture;
        private int seq;
        private long timestamp = 1000;
        // +1 o -1: hacia dónde hay que inclinar para pasar a la opción siguiente.
        private int nextSign;

        public MandoSimulado(CoreSystems core)
        {
            this.core = core;
            core.PadInput.GestureDetected += gesture => lastGesture = gesture.Type;
        }

        // Sin servidor, ServerConnection reintenta y cada intento fallido desconecta los
        // mandos. Se cortan los reintentos antes de conectar el mando simulado.
        public IEnumerator StopReconnecting()
        {
            ServerConnection connection = core.Connection;
            for (float waited = 0f; waited < 10f; waited += Time.unscaledDeltaTime)
            {
                connection.CancelInvoke();
                if (connection.Status == ConnectionStatus.Disconnected && !connection.IsInvoking("Connect")) yield break;
                yield return null;
            }
            Assert.Fail("ServerConnection no dejó de reintentar");
        }

        public void Connect(int slot = Slot) => Receive($"{{\"t\":\"pad_state\",\"slot\":{slot},\"value\":\"connected\"}}");

        public void Press(string action) => Receive($"{{\"t\":\"button\",\"slot\":{Slot},\"action\":\"{action}\"}}");

        // Unas muestras quietas y la calibración: esa pose pasa a ser la neutra (CU-03).
        public IEnumerator Calibrate()
        {
            for (int i = 0; i < 20; i++)
            {
                Motion(0f);
                yield return null;
            }
            Receive($"{{\"t\":\"calibrate\",\"slot\":{Slot}}}");
            yield return null;
        }

        // Descubre hacia qué lado hay que inclinar para ir a la opción siguiente, según
        // la configuración de gestos (InvertX), mirando qué gesto reconoció. Esa
        // inclinación puede mover el foco: después hay que llevarlo a una opción conocida.
        public IEnumerator LearnDirection()
        {
            lastGesture = null;
            yield return Tilt(1f);
            Assert.That(lastGesture, Is.Not.Null, "el reconocedor no vio la inclinación");
            nextSign = FocusList.StepFor(lastGesture.Value) > 0 ? 1 : -1;
        }

        // Inclina para mover el foco una opción (step +1 o -1) y vuelve al centro.
        public IEnumerator MoveFocus(int step)
        {
            Assert.That(nextSign, Is.Not.Zero, "primero LearnDirection");
            yield return Tilt(step * nextSign);
        }

        // En los extremos el foco se queda quieto: alcanza con ir hacia atrás de sobra.
        public IEnumerator MoveFocusToFirst(int options)
        {
            for (int i = 0; i < options; i++) yield return MoveFocus(-1);
        }

        private IEnumerator Tilt(float sign)
        {
            for (int i = 0; i < 6; i++)
            {
                Motion(sign * TiltDegrees);
                yield return null;
            }
            for (int i = 0; i < 6; i++)
            {
                Motion(0f);
                yield return null;
            }
            // El foco espera 350 ms entre movimientos (FocusList.CooldownSeconds).
            yield return new WaitForSecondsRealtime(FocusList.CooldownSeconds + 0.1f);
        }

        private void Motion(float gamma)
        {
            timestamp += 16;
            Receive(string.Format(CultureInfo.InvariantCulture,
                "{{\"t\":\"motion\",\"slot\":{0},\"seq\":{1},\"ts\":{2},\"ori\":{{\"alpha\":0,\"beta\":0,\"gamma\":{3}}},\"acc\":{{\"x\":0,\"y\":9.81,\"z\":0}}}}",
                Slot, seq++, timestamp, gamma));
        }

        private void Receive(string json) => core.Connection.Link.Receive(json);
    }
}
