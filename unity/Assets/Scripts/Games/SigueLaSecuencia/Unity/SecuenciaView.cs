// RF-12: escena de Sigue la secuencia; dibuja el tablero y la secuencia que exponen las reglas
using System.Collections.Generic;
using System.Linq;
using MoviMente.Gestures;
using UnityEngine;

namespace MoviMente.Games.SigueLaSecuencia
{
    // Solo presentación. Cuatro paneles en cruz, uno por dirección de inclinación, y
    // en difícil un círculo al centro para el swing. Al mostrar la secuencia se
    // enciende el panel de cada paso; en el turno del jugador se enciende el que
    // hace. Arriba, una barra celeste (el color del Mando 1) dice "tu turno"; abajo,
    // un punto por paso muestra cuánto lleva.
    public sealed class SecuenciaView : MonoBehaviour
    {
        [SerializeField] private Difficulty difficulty = Difficulty.Easy;
        [SerializeField] private float padSpacing = 2.4f;
        [SerializeField] private float padSize = 1.7f;
        [SerializeField] private float boardCenterY = 3.6f;
        [SerializeField] private float flashSeconds = 0.3f;
        // Tokens de docs/ux/sistema-visual.md; un color por dirección, para no depender de leer.
        [SerializeField] private Color floorColor = new Color32(0x1b, 0x41, 0x50, 0xff);
        [SerializeField] private Color leftColor = new Color32(0xf2, 0xa6, 0x5a, 0xff);
        [SerializeField] private Color rightColor = new Color32(0x9d, 0x8d, 0xf1, 0xff);
        [SerializeField] private Color forwardColor = new Color32(0x58, 0xcf, 0xa6, 0xff);
        [SerializeField] private Color backColor = new Color32(0xef, 0xc0, 0x5f, 0xff);
        [SerializeField] private Color swingColor = new Color32(0xf3, 0xf8, 0xf9, 0xff);
        [SerializeField] private Color turnColor = new Color32(0x1e, 0xb0, 0xf5, 0xff);
        [SerializeField] private Color idleColor = new Color32(0x2a, 0x5b, 0x6c, 0xff);
        [SerializeField] private Color hitColor = new Color32(0x58, 0xcf, 0xa6, 0xff);
        // El error se marca suave, sin rojo fuerte (RNF-05).
        [SerializeField] private Color errorColor = new Color32(0xe7, 0x9a, 0x86, 0xff);

        private sealed class Pad
        {
            public Transform Shape;
            public Material Material;
            public Color Color;
            public float FlashUntil;
            public Color Flash;
        }

        private readonly Dictionary<GestureType, Pad> pads = new Dictionary<GestureType, Pad>();
        private readonly List<Renderer> dots = new List<Renderer>();
        private readonly List<Material> materials = new List<Material>();
        private Shader lit;
        private Material turnMaterial;
        private Material dotIdle;
        private Material dotOn;
        private Material dotDone;
        private SigueLaSecuenciaRules rules;
        private float roundPassedUntil;

        public SigueLaSecuenciaRules Rules => rules;

        private void Start()
        {
            lit = Shader.Find("Universal Render Pipeline/Lit");
            dotIdle = NewMaterial(idleColor);
            dotOn = NewMaterial(swingColor);
            dotDone = NewMaterial(hitColor);

            CreateShape(PrimitiveType.Cube, "Fondo", NewMaterial(floorColor),
                new Vector3(0f, boardCenterY, 1.5f), new Vector3(16f, 9f, 0.1f));
            AddPad(GestureType.TiltForward, PrimitiveType.Cube, forwardColor, new Vector2(0f, padSpacing * 0.85f));
            AddPad(GestureType.TiltBack, PrimitiveType.Cube, backColor, new Vector2(0f, -padSpacing * 0.85f));
            AddPad(GestureType.TiltLeft, PrimitiveType.Cube, leftColor, new Vector2(-padSpacing, 0f));
            AddPad(GestureType.TiltRight, PrimitiveType.Cube, rightColor, new Vector2(padSpacing, 0f));
            AddPad(GestureType.Swing, PrimitiveType.Cylinder, swingColor, Vector2.zero);
            pads[GestureType.Swing].Shape.gameObject.SetActive(false);

            turnMaterial = NewMaterial(idleColor);
            CreateShape(PrimitiveType.Cube, "Turno", turnMaterial,
                new Vector3(0f, boardCenterY + padSpacing * 0.85f + padSize, 0.5f), new Vector3(3f, 0.35f, 0.1f));

            difficulty = CoreSystems.Instance.TakeRequestedDifficulty(difficulty);
            CoreSystems.Instance.Runner.Begin(SigueLaSecuenciaGame.CreateDefinition(onRulesCreated: Bind), difficulty,
                SigueLaSecuenciaRules.PlayerSlot);
        }

        private void OnDestroy()
        {
            Unbind();
            if (CoreSystems.Instance != null) CoreSystems.Instance.Runner.End();
            foreach (Material material in materials) Destroy(material);
        }

        private void Update()
        {
            if (rules == null) return;
            float now = Time.time;
            bool watching = rules.Phase == SequencePhase.Watch;
            GestureType? shown = watching && rules.ShownIndex >= 0 ? rules.Sequence[rules.ShownIndex] : (GestureType?)null;

            pads[GestureType.Swing].Shape.gameObject.SetActive(rules.Symbols.Contains(GestureType.Swing));
            foreach (KeyValuePair<GestureType, Pad> pair in pads)
            {
                Pad pad = pair.Value;
                bool flashing = now < pad.FlashUntil;
                bool on = shown == pair.Key;
                pad.Material.color = flashing ? pad.Flash : on ? pad.Color : Color.Lerp(floorColor, pad.Color, 0.3f);
                float grow = on || flashing ? 1.12f : 1f;
                pad.Shape.localScale = PadScale(pair.Key) * grow;
            }

            turnMaterial.color = rules.Phase == SequencePhase.Repeat ? turnColor : idleColor;
            for (int i = 0; i < dots.Count; i++)
            {
                bool done = now < roundPassedUntil || (rules.Phase == SequencePhase.Repeat && i < rules.InputIndex);
                dots[i].sharedMaterial = done ? dotDone : watching && i == rules.ShownIndex ? dotOn : dotIdle;
            }
        }

        // Las reglas cambian en cada partida y al reintentar.
        private void Bind(SigueLaSecuenciaRules next)
        {
            Unbind();
            rules = next;
            rules.RoundStarted += OnRoundStarted;
            rules.InputJudged += OnInputJudged;
            rules.RoundFinished += OnRoundFinished;
        }

        private void Unbind()
        {
            if (rules != null)
            {
                rules.RoundStarted -= OnRoundStarted;
                rules.InputJudged -= OnInputJudged;
                rules.RoundFinished -= OnRoundFinished;
            }
            ClearDots();
            rules = null;
        }

        // Un punto por paso, centrados debajo del tablero.
        private void OnRoundStarted(int length)
        {
            ClearDots();
            const float gap = 0.6f;
            float y = boardCenterY - padSpacing * 0.85f - padSize;
            for (int i = 0; i < length; i++)
            {
                float x = (i - (length - 1) / 2f) * gap;
                GameObject dot = CreateShape(PrimitiveType.Sphere, $"Paso {i + 1}", dotIdle,
                    new Vector3(x, y, 0.5f), Vector3.one * 0.35f);
                dots.Add(dot.GetComponent<Renderer>());
            }
        }

        private void OnInputJudged(int index, GestureType given, bool correct)
        {
            if (!pads.TryGetValue(given, out Pad pad)) return;
            pad.Flash = correct ? pad.Color : Color.Lerp(floorColor, errorColor, 0.6f);
            pad.FlashUntil = Time.time + flashSeconds;
        }

        private void OnRoundFinished(bool passed)
        {
            if (passed) roundPassedUntil = Time.time + SigueLaSecuenciaRules.FeedbackSeconds;
        }

        private void ClearDots()
        {
            foreach (Renderer dot in dots) Destroy(dot.gameObject);
            dots.Clear();
        }

        private void AddPad(GestureType type, PrimitiveType shape, Color color, Vector2 offset)
        {
            Material material = NewMaterial(color);
            GameObject view = CreateShape(shape, $"Panel {type}", material,
                new Vector3(offset.x, boardCenterY + offset.y, 0f), PadScale(type));
            pads[type] = new Pad { Shape = view.transform, Material = material, Color = color };
        }

        // El círculo del swing es un cilindro mirando a la cámara.
        private Vector3 PadScale(GestureType type) => type == GestureType.Swing
            ? new Vector3(padSize * 0.7f, 0.15f, padSize * 0.7f)
            : new Vector3(padSize, padSize, 0.3f);

        private GameObject CreateShape(PrimitiveType type, string objectName, Material material, Vector3 position,
            Vector3 scale)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            shape.name = objectName;
            Destroy(shape.GetComponent<Collider>());
            shape.transform.SetParent(transform, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;
            if (type == PrimitiveType.Cylinder) shape.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shape.GetComponent<Renderer>().sharedMaterial = material;
            return shape;
        }

        private Material NewMaterial(Color color)
        {
            var material = new Material(lit) { color = color };
            materials.Add(material);
            return material;
        }
    }
}
