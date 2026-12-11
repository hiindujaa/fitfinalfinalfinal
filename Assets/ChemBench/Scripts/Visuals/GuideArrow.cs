using UnityEngine;

namespace ChemBench
{
    /// <summary>In-world guidance: a glowing bobbing arrow above the next thing to touch, plus a pulsing ring on a bench spot.</summary>
    public class GuideArrow : MonoBehaviour
    {
        public Transform arrow, ring;
        public Renderer arrowRenderer;
        Material arrowMat;
        Vector3? point;
        Vector3? spot;

        void Awake()
        {
            if (arrowRenderer != null) arrowMat = arrowRenderer.material;
        }

        /// <summary>Point the arrow at a world position (arrow tip sits just above it).</summary>
        public void PointAt(Vector3? worldPoint) { point = worldPoint; }

        /// <summary>Highlight a spot on the bench (world position on the top surface).</summary>
        public void MarkSpot(Vector3? worldSpot) { spot = worldSpot; }

        public void Hide() { point = null; spot = null; }

        void LateUpdate()
        {
            float t = Time.time;
            arrow.gameObject.SetActive(point.HasValue);
            if (point.HasValue)
            {
                arrow.position = point.Value + Vector3.up * (0.015f + 0.008f * Mathf.Sin(t * 4f)) * ChemBenchApp.S;
                arrow.localScale = Vector3.one;
                arrow.rotation = Quaternion.AngleAxis(t * 90f, Vector3.up);
                if (arrowMat != null)
                {
                    var c = arrowMat.GetColor(ChemMaterials.ColorId);
                    c.a = 0.65f + 0.3f * Mathf.Sin(t * 5f);
                    arrowMat.SetColor(ChemMaterials.ColorId, c);
                }
            }
            ring.gameObject.SetActive(spot.HasValue);
            if (spot.HasValue)
            {
                ring.position = spot.Value + Vector3.up * 0.0015f;
                ring.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(t * 4f)); // parent (bench) already scaled
            }
        }
    }
}
