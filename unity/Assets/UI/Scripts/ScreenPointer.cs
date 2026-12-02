// RF-08: posición normalizada y seguimiento suave de la mira del menú
using MoviMente.Gestures;
using UnityEngine;

namespace MoviMente.UI
{
    public static class ScreenPointer
    {
        public static Vector2 Target(TiltAxes tilt, float sensibilidad, bool invertirY)
        {
            float baseY = invertirY ? -tilt.Y : tilt.Y;
            return new Vector2(
                Mathf.Clamp01(0.5f + tilt.X * 0.5f * sensibilidad),
                Mathf.Clamp01(0.5f + baseY * 0.5f * sensibilidad));
        }

        public static Vector2 Smooth(Vector2 actual, Vector2 objetivo, float suavizadoPorSeg, float dt)
        {
            dt = Mathf.Max(0f, dt);
            float t = Mathf.Clamp01(1f - Mathf.Exp(-suavizadoPorSeg * dt));
            return Vector2.Lerp(actual, objetivo, t);
        }
    }
}
