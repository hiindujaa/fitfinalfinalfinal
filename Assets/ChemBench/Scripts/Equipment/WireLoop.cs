using System;
using ChemBench.Chemistry;
using UnityEngine;

namespace ChemBench
{
    /// <summary>
    /// Nichrome wire loop for flame tests. Hold it over a sample dish (green ring) for a moment to pick up some
    /// sample, then move it into the lit burner flame: the flame takes the colour of the metal ion.
    /// </summary>
    [RequireComponent(typeof(Grabbable))]
    public class WireLoop : MonoBehaviour, IResettable
    {
        public BunsenBurner burner;
        [Tooltip("The small disc on the loop that shows the sample.")]
        public Renderer sampleBead;
        [Tooltip("Point on the loop that has to go into the flame.")]
        public Transform loopTip;
        public float loadSeconds = 0.5f;
        [Tooltip("How close (m, at bench scale 1) the loop must be to the flame, horizontally.")]
        public float flameReach = 0.07f;

        /// <summary>Raised with the sample's name each time a loaded loop goes into a lit flame.</summary>
        public event Action<string> FlameTested;

        public string LoadedFrom { get; private set; }

        Grabbable grab;
        Material beadMat;
        Vessel hoverDish;
        float hoverTime;
        bool hasColour;
        Color flameColour;
        float lastTestTime = -10f;

        void Awake()
        {
            grab = GetComponent<Grabbable>();
            if (sampleBead != null) beadMat = sampleBead.material;
        }

        public void ResetForExperiment()
        {
            LoadedFrom = null;
            hasColour = false;
            hoverDish = null;
            if (sampleBead != null) sampleBead.gameObject.SetActive(false);
        }

        void Update()
        {
            if (InteractionController.Held != grab) { hoverDish = null; return; }

            // Loading: hold it over a sample dish.
            var dish = InteractionController.LockTarget;
            if (dish != null && dish.Contents.TryGetFlameColour(out ChemColour fc))
            {
                if (dish != hoverDish) { hoverDish = dish; hoverTime = 0; }
                hoverTime += Time.deltaTime;
                if (hoverTime > loadSeconds && LoadedFrom != dish.displayName)
                {
                    LoadedFrom = dish.displayName;
                    flameColour = new Color(fc.r, fc.g, fc.b, 1f);
                    hasColour = true;
                    var look = dish.Contents.GetAppearance();
                    if (beadMat != null)
                        beadMat.SetColor(ChemMaterials.ColorId, new Color(Mathf.Lerp(look.Liquid.r, 1, 0.5f), Mathf.Lerp(look.Liquid.g, 1, 0.5f), Mathf.Lerp(look.Liquid.b, 1, 0.5f), 1f));
                    if (sampleBead != null) sampleBead.gameObject.SetActive(true);
                    ChemBenchApp.Toast($"Sample from {dish.displayName} on the loop. Now hold it in the flame.", new Color(0.2f, 0.35f, 0.25f));
                }
            }
            else hoverDish = null;

            // Testing: loop in the lit flame.
            if (burner != null && burner.Lit && hasColour)
            {
                Vector3 a = loopTip != null ? loopTip.position : transform.position, b = burner.FlamePoint;
                float dx = a.x - b.x, dz = a.z - b.z;
                if (Mathf.Sqrt(dx * dx + dz * dz) < flameReach * ChemBenchApp.S)
                {
                    burner.ShowColour(flameColour);
                    if (Time.time - lastTestTime > 1.5f) FlameTested?.Invoke(LoadedFrom);
                    lastTestTime = Time.time;
                }
            }
        }
    }
}
