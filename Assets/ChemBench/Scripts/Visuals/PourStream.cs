using UnityEngine;

namespace ChemBench
{
    /// <summary>Visible stream of liquid from a lip to where it lands. Width follows flow rate.</summary>
    public class PourStream : MonoBehaviour
    {
        public LineRenderer line;
        Material mat;
        const int Points = 10;

        void Awake()
        {
            if (line == null) line = GetComponent<LineRenderer>();
            mat = line.material; // per-stream copy so each can have its own colour
            line.enabled = false;
        }

        public void Show(Vector3 from, Vector3 to, float flowMlPerSec, Color colour)
        {
            if (mat == null) Awake();
            line.enabled = true;
            if (line.positionCount != Points) line.positionCount = Points;
            mat.SetColor(ChemMaterials.ColorId, colour);
            float w = Mathf.Clamp(0.0015f + flowMlPerSec * 0.00012f, 0.0015f, 0.009f) * ChemBenchApp.S;
            line.startWidth = w;
            line.endWidth = w * 0.6f;
            // Slight outward arc: liquid leaves the lip moving away from the vessel, then falls.
            Vector3 outward = from - transform.parent.position;
            outward.y = 0;
            outward = outward.sqrMagnitude > 1e-6f ? outward.normalized : Vector3.zero;
            float arc = Mathf.Clamp(flowMlPerSec * 0.0004f, 0.002f, 0.015f);
            for (int i = 0; i < Points; i++)
            {
                float t = i / (float)(Points - 1);          // normalised fall time
                Vector3 p = from + outward * arc * t;        // constant horizontal speed
                p.y = from.y - (from.y - to.y) * t * t;      // accelerating fall
                line.SetPosition(i, p);
            }
        }

        public void Hide()
        {
            if (line != null && line.enabled) line.enabled = false;
        }
    }
}
