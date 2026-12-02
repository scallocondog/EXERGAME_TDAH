// RF-14: escena de Equilibrio; dibuja la bandada, la guía y los aros que exponen las reglas
using System.Collections.Generic;
using UnityEngine;

namespace MoviMente.Games.Equilibrio
{
    // Solo presentación. Qué es acierto u omisión y cómo nada cada pez lo deciden
    // las reglas; aquí solo se copian posiciones y se orienta cada pez a su rumbo.
    public sealed class EquilibrioView : MonoBehaviour
    {
        // Delante de los peces: la guía nunca queda tapada por la bandada.
        private const float GuideDepth = -0.4f;

        [Header("Arte (opcional: si falta, se dibuja con primitivas)")]
        [Tooltip("El pez, mirando hacia +Y. Se escala a Fish Size.")]
        [SerializeField] private GameObject fishModel;
        [Tooltip("Fondo de la escena (río, algas, piedras), quieto y armado a la escala de la escena: " +
                 "el campo va de x −6 a 6 y de y 0 a 7, y el fondo detrás de z = 1. Reemplaza el agua plana.")]
        [SerializeField] private GameObject environmentModel;
        [Tooltip("Boya o poste: va uno en cada borde de la abertura del aro. Se escala a Buoy Size.")]
        [SerializeField] private GameObject buoyModel;
        [Tooltip("La guía que mueve el celular (burbuja, luz). Se escala a Guide Size.")]
        [SerializeField] private GameObject guideModel;
        [SerializeField] private float buoySize = 0.45f;
        [SerializeField] private float guideSize = 0.35f;

        [Header("Partida")]
        [SerializeField] private Difficulty difficulty = Difficulty.Easy;
        [SerializeField] private float fieldHalfWidth = 6f;
        [SerializeField] private float fieldHeight = 7f;
        [SerializeField] private float fishSize = 0.6f;
        [SerializeField] private float turnRate = 10f;
        // Tokens de docs/ux/sistema-visual.md.
        [SerializeField] private Color waterColor = new Color32(0x1b, 0x41, 0x50, 0xff);
        [SerializeField] private Color fishColor = new Color32(0xf2, 0xa6, 0x5a, 0xff);
        // La guía es lo que mueve el celular: se ve, pero no compite con los peces.
        [SerializeField] private Color guideColor = new Color32(0x3f, 0x82, 0x99, 0xff);
        [SerializeField] private Color buoyColor = new Color32(0xef, 0xc0, 0x5f, 0xff);
        [SerializeField] private Color openingColor = new Color32(0x24, 0x59, 0x6b, 0xff);
        // La abertura se pinta de verde mientras la bandada está alineada: el niño ve que va bien.
        [SerializeField] private Color alignedColor = new Color32(0x58, 0xcf, 0xa6, 0xff);
        [SerializeField] private float passedFadeSeconds = 0.3f;

        private readonly List<Transform> fish = new List<Transform>();
        private readonly Dictionary<int, GateView> gates = new Dictionary<int, GateView>();
        private readonly List<Material> materials = new List<Material>();
        private Material fishMaterial;
        private Material buoyMaterial;
        private Material openingMaterial;
        private Material alignedMaterial;
        private Transform guide;
        private EquilibrioRules rules;

        private sealed class GateView
        {
            public GameObject Root;
            public Renderer Opening;
        }

        public EquilibrioRules Rules => rules;

        private void Start()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            fishMaterial = NewMaterial(lit, fishColor);
            buoyMaterial = NewMaterial(lit, buoyColor);
            openingMaterial = NewMaterial(lit, openingColor);
            alignedMaterial = NewMaterial(lit, alignedColor);

            if (environmentModel != null) ArtModels.Place(environmentModel, transform, "Ambiente");
            else
                CreateShape(PrimitiveType.Cube, "Agua", NewMaterial(lit, waterColor), transform,
                    new Vector3(0f, fieldHeight / 2f, 1.5f), new Vector3(fieldHalfWidth * 2.4f, fieldHeight * 1.2f, 0.1f));
            guide = guideModel != null
                ? ArtModels.Fit(guideModel, transform, "Guía", guideSize)
                : CreateShape(PrimitiveType.Sphere, "Guía", NewMaterial(lit, guideColor), transform,
                    Vector3.zero, Vector3.one * 0.3f).transform;
            guide.localPosition = ToWorld(new Vec2(0f, EquilibrioRules.FlockLineY), GuideDepth);
            ArtModels.NoShadows(guide.gameObject);

            difficulty = CoreSystems.Instance.TakeRequestedDifficulty(difficulty);
            CoreSystems.Instance.Runner.Begin(EquilibrioGame.CreateDefinition(onRulesCreated: Bind), difficulty,
                EquilibrioRules.PlayerSlot);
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

            float turn = 1f - Mathf.Exp(-turnRate * Time.deltaTime);
            for (int i = 0; i < fish.Count; i++)
            {
                Boid boid = rules.Flock.Boids[i];
                fish[i].localPosition = ToWorld(boid.Position, 0f);
                // Mira hacia donde nada; casi quieto, río arriba (hacia los aros).
                var heading = new Vector2(boid.Velocity.X * fieldHalfWidth, boid.Velocity.Y * fieldHeight);
                float angle = heading.sqrMagnitude < 0.25f ? 0f : Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg - 90f;
                fish[i].localRotation = Quaternion.Slerp(fish[i].localRotation, Quaternion.Euler(0f, 0f, angle), turn);
            }

            guide.localPosition = ToWorld(rules.Leader, GuideDepth);

            foreach (Gate gate in rules.Gates)
            {
                if (!gates.TryGetValue(gate.Id, out GateView view)) continue;
                view.Root.transform.localPosition = ToWorld(new Vec2(gate.X, gate.Y), 0.4f);
                view.Opening.sharedMaterial =
                    rules.InsideRatio(gate) >= EquilibrioRules.PassRatio ? alignedMaterial : openingMaterial;
            }
        }

        // Las reglas cambian en cada partida y al reintentar.
        private void Bind(EquilibrioRules next)
        {
            Unbind();
            rules = next;
            foreach (Boid boid in rules.Flock.Boids)
            {
                Transform view = CreateFish($"Pez {boid.Id}");
                view.localPosition = ToWorld(boid.Position, 0f);
                fish.Add(view);
            }
            rules.GateSpawned += OnGateSpawned;
            rules.GateResolved += OnGateResolved;
        }

        private void Unbind()
        {
            if (rules != null)
            {
                rules.GateSpawned -= OnGateSpawned;
                rules.GateResolved -= OnGateResolved;
            }
            foreach (Transform view in fish) Destroy(view.gameObject);
            foreach (GateView view in gates.Values) Destroy(view.Root);
            fish.Clear();
            gates.Clear();
            rules = null;
        }

        // Dos boyas y la abertura entre ellas, que es por donde tiene que pasar la bandada.
        private void OnGateSpawned(Gate gate)
        {
            var root = new GameObject($"Aro {gate.Id}");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = ToWorld(new Vec2(gate.X, gate.Y), 0.4f);
            float width = gate.HalfWidth * 2f * fieldHalfWidth;
            // La abertura queda siempre: es la que se pinta de verde cuando la bandada está alineada.
            GameObject opening = CreateShape(PrimitiveType.Cube, "Abertura", openingMaterial, root.transform,
                new Vector3(0f, 0f, 0.1f), new Vector3(width, 0.25f, 0.05f));
            CreateBuoy("Boya izquierda", root.transform, -width / 2f);
            CreateBuoy("Boya derecha", root.transform, width / 2f);
            // Su sombra caería corrida sobre el agua y parecería un segundo aro (RNF-05).
            ArtModels.NoShadows(root);
            gates.Add(gate.Id, new GateView { Root = root, Opening = opening.GetComponent<Renderer>() });
        }

        private void CreateBuoy(string objectName, Transform gate, float x)
        {
            Transform buoy = buoyModel != null
                ? ArtModels.Fit(buoyModel, gate, objectName, buoySize)
                : CreateShape(PrimitiveType.Sphere, objectName, buoyMaterial, gate, Vector3.zero, Vector3.one * 0.35f).transform;
            buoy.localPosition = new Vector3(x, 0f, 0f);
        }

        // Si pasó, el aro queda verde un instante; si no, se va sin aviso (RNF-05).
        private void OnGateResolved(Gate gate, bool passed)
        {
            if (!gates.Remove(gate.Id, out GateView view)) return;
            if (!passed)
            {
                Destroy(view.Root);
                return;
            }
            foreach (Renderer part in view.Root.GetComponentsInChildren<Renderer>()) part.sharedMaterial = alignedMaterial;
            Destroy(view.Root, passedFadeSeconds);
        }

        private Vector3 ToWorld(Vec2 point, float depth) =>
            new Vector3(point.X * fieldHalfWidth, point.Y * fieldHeight, depth);

        private Transform CreateFish(string objectName) => fishModel != null
            ? ArtModels.Fit(fishModel, transform, objectName, fishSize)
            : CreateShape(PrimitiveType.Capsule, objectName, fishMaterial, transform, Vector3.zero,
                Vector3.one * fishSize * 0.5f).transform;

        private static GameObject CreateShape(PrimitiveType type, string objectName, Material material, Transform parent,
            Vector3 position, Vector3 scale)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            shape.name = objectName;
            Destroy(shape.GetComponent<Collider>());
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;
            shape.GetComponent<Renderer>().sharedMaterial = material;
            return shape;
        }

        private Material NewMaterial(Shader shader, Color color)
        {
            var material = new Material(shader) { color = color };
            materials.Add(material);
            return material;
        }
    }
}
