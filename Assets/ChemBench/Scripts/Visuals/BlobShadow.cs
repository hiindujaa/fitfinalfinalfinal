using UnityEngine;

namespace ChemBench
{
    /// <summary>
    /// Keeps a soft shadow (a flat child object with a dark see-through material) on the bench under its object,
    /// spreading and fading as the object is lifted. Makes virtual glassware look like it sits on the real table.
    /// </summary>
    public class BlobShadow : MonoBehaviour
    {
        [Tooltip("Flat dark disc, a child of this object.")]
        public Transform shadow;
        public float maxAlpha = 0.32f;

        Renderer rend;
        MaterialPropertyBlock mpb;
        Vector3 baseScale;

        void Awake()
        {
            if (shadow == null) { enabled = false; return; }
            rend = shadow.GetComponentInChildren<Renderer>();
            mpb = new MaterialPropertyBlock();
            baseScale = shadow.localScale;
        }

        void OnDisable() { if (shadow != null) shadow.gameObject.SetActive(false); }
        void OnEnable() { if (shadow != null) shadow.gameObject.SetActive(true); }

        void LateUpdate()
        {
            var app = ChemBenchApp.Instance;
            if (app == null || app.Bench == null) return;
            var bench = app.Bench.transform;
            Vector3 local = bench.InverseTransformPoint(transform.position);
            float h = Mathf.Max(0, local.y);
            shadow.position = bench.TransformPoint(new Vector3(local.x, 0.0008f, local.z));
            shadow.rotation = bench.rotation;
            float spread = 1f + h * 3f;
            shadow.localScale = new Vector3(baseScale.x * spread, baseScale.y, baseScale.z * spread);
            if (rend != null)
            {
                rend.GetPropertyBlock(mpb);
                mpb.SetColor(ChemMaterials.ColorId, new Color(0, 0, 0, maxAlpha * Mathf.Clamp01(1f - h / 0.35f)));
                rend.SetPropertyBlock(mpb);
            }
        }
    }
}
