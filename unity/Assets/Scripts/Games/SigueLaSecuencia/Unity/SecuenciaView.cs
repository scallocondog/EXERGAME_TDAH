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
        [Header("Arte (opcional: si falta, se dibuja con primitivas)")]
        [Tooltip("Fondo de la escena, quieto y armado a su escala (el tablero está centrado en y = 3,6, " +
                 "detrás de z = 1). Reemplaza el fondo plano.")]
        [SerializeField] private GameObject environmentModel;
        [Tooltip("Botón con una flecha que apunta hacia +Y (adelante). Va delante de la placa de color de " +
                 "cada dirección, girado hacia su lado. La placa sigue siendo la que se enciende.")]
        [SerializeField] private GameObject arrowPadModel;
        [Tooltip("Placa de cada dirección, de frente a la cámara (opcional). Se estira a Pad Size y se tiñe " +
                 "con el color de su dirección; si falta, un bloque.")]
        [SerializeField] private GameObject padPlateModel;
        [Tooltip("Botón del centro para el swing (solo en difícil).")]
        [SerializeField] private GameObject swingPadModel;
        [Tooltip("Ficha de progreso, una por paso. Se tiñe con el color de su estado.")]
        [SerializeField] private GameObject stepModel;

        [Header("Partida")]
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
            public Vector3 Scale;
            // El modelo de Santiago, delante de la placa; null si no hay.
            public Transform Art;
            public Material Material;
            public Color Color;
            public float FlashUntil;
            public Color Flash;
        }

        private readonly Dictionary<GestureType, Pad> pads = new Dictionary<GestureType, Pad>();
        private readonly List<Renderer[]> dots = new List<Renderer[]>();
        private readonly List<Transform> dotRoots = new List<Transform>();
        private readonly List<Material> materials = new List<Material>();
        private MaterialPropertyBlock tint;
        private Shader lit;
        private Material turnMaterial;
        private Material dotMaterial;
        private SigueLaSecuenciaRules rules;
        private float roundPassedUntil;

        public SigueLaSecuenciaRules Rules => rules;

        private void Start()
        {
            lit = Shader.Find("Universal Render Pipeline/Lit");
            tint = new MaterialPropertyBlock();
            dotMaterial = NewMaterial(Color.white);

            if (environmentModel != null) ArtModels.Place(environmentModel, transform, "Ambiente");
            else
                CreateShape(PrimitiveType.Cube, "Fondo", NewMaterial(floorColor),
                    new Vector3(0f, boardCenterY, 1.5f), new Vector3(16f, 9f, 0.1f));
            AddPad(GestureType.TiltForward, forwardColor, new Vector2(0f, padSpacing * 0.85f), 0f);
            AddPad(GestureType.TiltBack, backColor, new Vector2(0f, -padSpacing * 0.85f), 180f);
            AddPad(GestureType.TiltLeft, leftColor, new Vector2(-padSpacing, 0f), 90f);
            AddPad(GestureType.TiltRight, rightColor, new Vector2(padSpacing, 0f), -90f);
            AddPad(GestureType.Swing, swingColor, Vector2.zero, 0f);
            ShowPad(pads[GestureType.Swing], false);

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

            ShowPad(pads[GestureType.Swing], rules.Symbols.Contains(GestureType.Swing));
            foreach (KeyValuePair<GestureType, Pad> pair in pads)
            {
                Pad pad = pair.Value;
                bool flashing = now < pad.FlashUntil;
                bool on = shown == pair.Key;
                pad.Material.color = flashing ? pad.Flash : on ? pad.Color : Color.Lerp(floorColor, pad.Color, 0.3f);
                float grow = on || flashing ? 1.12f : 1f;
                pad.Shape.localScale = pad.Scale * grow;
                if (pad.Art != null) pad.Art.localScale = Vector3.one * grow;
            }

            turnMaterial.color = rules.Phase == SequencePhase.Repeat ? turnColor : idleColor;
            for (int i = 0; i < dots.Count; i++)
            {
                bool done = now < roundPassedUntil || (rules.Phase == SequencePhase.Repeat && i < rules.InputIndex);
                ArtModels.Tint(dots[i], done ? hitColor : watching && i == rules.ShownIndex ? swingColor : idleColor, tint);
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
                Transform dot = stepModel != null
                    ? ArtModels.Fit(stepModel, transform, $"Paso {i + 1}", 0.4f)
                    : CreateShape(PrimitiveType.Sphere, $"Paso {i + 1}", dotMaterial, Vector3.zero, Vector3.one * 0.35f).transform;
                dot.localPosition = new Vector3((i - (length - 1) / 2f) * gap, y, 0.5f);
                dotRoots.Add(dot);
                dots.Add(dot.GetComponentsInChildren<Renderer>());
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
            foreach (Transform dot in dotRoots) Destroy(dot.gameObject);
            dotRoots.Clear();
            dots.Clear();
        }

        // La placa de color siempre está: es la que se enciende. El modelo, si hay, va
        // delante y girado hacia su dirección (su flecha apunta hacia +Y).
        private void AddPad(GestureType type, Color color, Vector2 offset, float arrowDegrees)
        {
            bool swing = type == GestureType.Swing;
            Material material = NewMaterial(color);
            var position = new Vector3(offset.x, boardCenterY + offset.y, 0f);
            Transform plate;
            Vector3 scale = PadScale(type);
            if (!swing && padPlateModel != null)
            {
                // De lado 1 y estirada a lo ancho y alto: queda del tamaño del bloque, con el grosor del modelo.
                plate = ArtModels.Fit(padPlateModel, transform, $"Panel {type}", 1f);
                plate.localPosition = position;
                foreach (Renderer part in plate.GetComponentsInChildren<Renderer>()) part.sharedMaterial = material;
                scale = new Vector3(padSize, padSize, 1f);
            }
            else
            {
                plate = CreateShape(swing ? PrimitiveType.Cylinder : PrimitiveType.Cube, $"Panel {type}", material,
                    position, scale).transform;
            }

            GameObject model = swing ? swingPadModel : arrowPadModel;
            Transform art = null;
            if (model != null)
            {
                art = ArtModels.Fit(model, transform, $"Botón {type}", padSize * 0.8f);
                art.localPosition = position + new Vector3(0f, 0f, -0.3f);
                art.localRotation = Quaternion.Euler(0f, 0f, arrowDegrees);
            }
            pads[type] = new Pad { Shape = plate, Scale = scale, Art = art, Material = material, Color = color };
        }

        private static void ShowPad(Pad pad, bool visible)
        {
            pad.Shape.gameObject.SetActive(visible);
            if (pad.Art != null) pad.Art.gameObject.SetActive(visible);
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
