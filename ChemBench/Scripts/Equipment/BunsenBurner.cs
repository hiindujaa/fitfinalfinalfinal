using UnityEngine;

namespace ChemBench
{
    /// <summary>Bunsen burner. Tap to light or turn off. A loaded wire loop held in the flame colours it.</summary>
    public class BunsenBurner : MonoBehaviour, ITappable, IResettable
    {
        [Header("Parts (set up in the prefab)")]
        public GameObject flame;
        public Transform outerFlame;
        public Transform innerFlame;
        public Renderer outerRenderer;
        [Tooltip("Where samples go: the hottest part of the flame.")]
        public Transform flamePoint;

        [Header("Look")]
        public Color normalFlame = new Color(0.35f, 0.55f, 1f, 0.45f);
        public float colourFadeSeconds = 2.5f;

        public bool Lit { get; private set; }
        public Vector3 FlamePoint => flamePoint != null ? flamePoint.position : transform.position;

        Color testColour;
        float testT;
        Material outerMat;

        void Awake()
        {
            if (outerRenderer != null) outerMat = outerRenderer.material;
        }

        public void ResetForExperiment() => SetLit(false, silent: true);

        public void OnTapped() => SetLit(!Lit, silent: false);

        void SetLit(bool lit, bool silent)
        {
            Lit = lit;
            testT = 0;
            if (flame != null) flame.SetActive(lit);
            if (!silent)
                ChemBenchApp.Toast(lit ? "Burner lit. Hot! Keep hands and paper away from the flame." : "Burner off.", new Color(0.2f, 0.3f, 0.5f));
        }

        public void ShowColour(Color c)
        {
            if (!Lit) return;
            testColour = c;
            testT = 1f;
        }

        void Update()
        {
            if (!Lit || outerFlame == null) return;
            float t = Time.time;
            float flicker = 1f + 0.06f * Mathf.Sin(t * 23f) + 0.04f * Mathf.Sin(t * 37f + 1.3f);
            float grow = 1f + testT * 0.6f;
            outerFlame.localScale = new Vector3(grow, flicker * grow, grow);
            if (innerFlame != null) innerFlame.localScale = new Vector3(1f, 1f / flicker, 1f);
            if (outerMat != null)
                outerMat.SetColor(ChemMaterials.ColorId, Color.Lerp(normalFlame, new Color(testColour.r, testColour.g, testColour.b, 0.9f), testT));
            if (testT > 0) testT = Mathf.Max(0, testT - Time.deltaTime / colourFadeSeconds);
        }
    }
}
