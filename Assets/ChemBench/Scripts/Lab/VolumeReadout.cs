using UnityEngine;

namespace ChemBench
{
    /// <summary>Approximate volume ("~25 mL") shown beside a vessel. Put a ShowWhenClose on the parent so it only appears when you lean in.</summary>
    public class VolumeReadout : MonoBehaviour
    {
        public Vessel vessel;
        public TextMesh text;
        [Tooltip("Round to this many mL, like the graduations on the glass.")]
        public float resolutionMl = 5f;

        void LateUpdate()
        {
            if (vessel == null || text == null || vessel.Contents == null || !text.gameObject.activeInHierarchy) return;
            float v = Mathf.Round((float)vessel.Contents.VolumeMl / resolutionMl) * resolutionMl;
            text.text = $"~{v:0.#} mL";
        }
    }
}
