// RF-11 a RF-14: poner el arte de Santiago en las escenas sin tocar las reglas ni las vistas
using UnityEngine;

namespace MoviMente.Games
{
    // Las vistas de los minijuegos dibujan con primitivas; si en el Inspector hay un
    // modelo, va el modelo en su lugar. Esto es lo común a todas.
    public static class ArtModels
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColor = Shader.PropertyToID("_Color");

        // Envuelve el modelo en un objeto vacío, centrado, con su lado más largo igual a
        // size: así cualquier modelo ocupa el lugar de la primitiva, venga a la escala que venga.
        public static Transform Fit(GameObject model, Transform parent, string objectName, float size)
        {
            var holder = new GameObject(objectName);
            holder.transform.SetParent(parent, false);
            GameObject view = Object.Instantiate(model, holder.transform, false);
            Renderer[] renderers = view.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return holder.transform;

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            float largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            float scale = largest > 0f ? size / largest : 1f;
            view.transform.localScale *= scale;
            view.transform.localPosition -= holder.transform.InverseTransformPoint(bounds.center) * scale;
            return holder.transform;
        }

        // Un fondo o ambiente va tal cual: el artista lo arma a la escala de la escena.
        public static GameObject Place(GameObject model, Transform parent, string objectName)
        {
            GameObject view = Object.Instantiate(model, parent, false);
            view.name = objectName;
            return view;
        }

        // Lo que flota (lo que cae, paneles, guías) no proyecta sombra: con suelo y luz de
        // frente, su sombra caería lejos en el pasto, separada del objeto (RNF-05).
        public static void NoShadows(GameObject view)
        {
            foreach (Renderer renderer in view.GetComponentsInChildren<Renderer>())
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        // Tiñe todo un objeto sin crear materiales: sirve igual para primitivas y modelos
        // (URP usa _BaseColor; los materiales viejos, _Color).
        public static void Tint(Renderer[] renderers, Color color, MaterialPropertyBlock block)
        {
            foreach (Renderer renderer in renderers)
            {
                renderer.GetPropertyBlock(block);
                block.SetColor(BaseColor, color);
                block.SetColor(LegacyColor, color);
                renderer.SetPropertyBlock(block);
            }
        }
    }
}
