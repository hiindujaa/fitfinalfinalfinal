using System.Collections.Generic;
using ChemBench.Chemistry;
using UnityEngine;

namespace ChemBench
{
    /// <summary>
    /// Safety layer: liquid that misses a container or overflows lands on the bench as a puddle,
    /// and the student is told why it matters.
    /// </summary>
    public class SpillManager : MonoBehaviour
    {
        class Puddle { public Transform t; public Renderer renderer; public float volumeMl; public Vector3 local; }

        [Tooltip("Flat disc prefab (e.g. a very flat cylinder) with an Unlit material.")]
        public GameObject puddlePrefab;
        MaterialPropertyBlock mpb;

        static SpillManager instance;
        readonly List<Puddle> puddles = new List<Puddle>();
        float nextToast;

        public float TotalSpilledMl { get; private set; }
        public int SpillEvents { get; private set; }

        public static SpillManager Instance => instance;

        void Awake() { instance = this; }

        public static void Spill(Mixture m, Vector3 from, bool overflow, string vesselName = null)
        {
            if (m == null || m.IsEmpty) return;
            if (instance == null) return;
            instance.DoSpill(m, from, overflow, vesselName);
        }

        void DoSpill(Mixture m, Vector3 from, bool overflow, string vesselName)
        {
            TotalSpilledMl += (float)m.VolumeMl;
            var bench = ChemBenchApp.Instance != null ? ChemBenchApp.Instance.Bench : null;
            if (bench == null) return;

            Vector3 local = bench.transform.InverseTransformPoint(from);
            bool onBench = bench.ContainsLocal(local);
            if (onBench)
            {
                Vector3 effLocal = bench.EffectsRoot.InverseTransformPoint(bench.transform.TransformPoint(new Vector3(local.x, 0.0015f, local.z)));
                AddToPuddle(effLocal, m);
            }

            if (Time.time < nextToast) return;
            nextToast = Time.time + 4f;
            SpillEvents++;

            double pH = m.PH;
            string hazard = pH < 3 ? "It's acidic: in a real lab it could burn skin. Tell the teacher and neutralise it."
                          : pH > 11 ? "It's strongly alkaline: in a real lab it's corrosive. Tell the teacher and wipe it up carefully."
                          : "Wipe up spills straight away so nobody slips or touches it.";
            string what = overflow ? $"{vesselName ?? "The container"} overflowed!" : (onBench ? "Spill on the bench!" : "Spilled off the bench!");
            ChemBenchApp.Toast($"{what} {hazard}", new Color(0.85f, 0.25f, 0.2f));
        }

        void AddToPuddle(Vector3 local, Mixture m)
        {
            if (puddlePrefab == null) return;
            Puddle p = null;
            foreach (var q in puddles)
                if ((q.local - local).sqrMagnitude < 0.05f * 0.05f) { p = q; break; }
            if (p == null)
            {
                if (puddles.Count >= 30) return;
                var go = Instantiate(puddlePrefab, ChemBenchApp.Instance.Bench.EffectsRoot);
                p = new Puddle { t = go.transform, renderer = go.GetComponentInChildren<Renderer>(), local = local };
                p.t.localPosition = local;
                p.t.localRotation = Quaternion.identity;
                puddles.Add(p);
            }
            p.volumeMl += (float)m.VolumeMl;
            float r = Mathf.Clamp(0.024f * Mathf.Sqrt(p.volumeMl), 0.012f, 0.24f); // diameter
            p.t.localScale = new Vector3(r, p.t.localScale.y, r);
            var c = Vessel.ToColor(m.GetAppearance());
            c.a = 0.55f;
            if (p.renderer != null)
            {
                if (mpb == null) mpb = new MaterialPropertyBlock();
                p.renderer.GetPropertyBlock(mpb);
                mpb.SetColor(ChemMaterials.ColorId, c);
                p.renderer.SetPropertyBlock(mpb);
            }
        }

        public void ClearPuddles()
        {
            foreach (var p in puddles) if (p.t != null) Destroy(p.t.gameObject);
            puddles.Clear();
            TotalSpilledMl = 0;
            SpillEvents = 0;
        }
    }
}
