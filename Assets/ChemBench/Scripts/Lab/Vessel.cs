using System;
using System.Collections.Generic;
using ChemBench.Chemistry;
using UnityEngine;

namespace ChemBench
{
    /// <summary>
    /// Anything that holds liquid: beaker, flask, test tube, dish, burette tube.
    /// Holds the chemistry (a Mixture) and the shape maths (volume <-> liquid height) from its inner profile.
    /// Pouring, visuals and readouts are separate components on the same object.
    /// Origin = centre of the base, +Y = up the vessel.
    /// </summary>
    [DisallowMultipleComponent]
    public class Vessel : MonoBehaviour
    {
        public static readonly List<Vessel> All = new List<Vessel>();

        [Tooltip("Name shown to the student and in messages.")]
        public string displayName = "Beaker";

        [Tooltip("Inner shape: x = radius, y = height in metres, from the bottom up.")]
        public Vector2[] innerProfile = { new Vector2(0f, 0f), new Vector2(0.034f, 0f), new Vector2(0.034f, 0.095f) };

        [Tooltip("Can liquid be poured into this vessel?")]
        public bool canReceive = true;

        [Tooltip("How far (m, at bench scale 1) from the mouth a falling stream still lands inside.")]
        public float catchRadius = 0.03f;

        /// <summary>Set while this vessel is held and locked over another one: pours go there.</summary>
        [NonSerialized] public Vessel LockedTarget;

        /// <summary>(this, part received, source vessel or null)</summary>
        public event Action<Vessel, Mixture, Vessel> Received;

        public float HeightM { get; private set; }
        public float MouthRadius { get; private set; }
        public float BodyRadius { get; private set; }
        public float CapacityMl { get; private set; }

        Mixture contents;
        float[] volTable;
        float tableStep;
        const int TableSteps = 256;
        LiquidVisual liquidVisual;

        public Mixture Contents
        {
            get
            {
                if (contents == null && ChemBenchApp.Instance != null) contents = new Mixture(ChemBenchApp.Instance.Db);
                return contents;
            }
        }

        void Awake()
        {
            EnsureGeometry();
            liquidVisual = GetComponent<LiquidVisual>();
        }

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void Update()
        {
            if (Contents != null) Contents.Step(Time.deltaTime);
        }

        // ---------------- shape ----------------

        /// <summary>Works in the editor too (used by the lab builder for burette markings).</summary>
        public void EnsureGeometry()
        {
            if (volTable != null) return;
            HeightM = innerProfile[innerProfile.Length - 1].y;
            MouthRadius = innerProfile[innerProfile.Length - 1].x;
            BodyRadius = 0f;
            foreach (var p in innerProfile) BodyRadius = Mathf.Max(BodyRadius, p.x);

            volTable = new float[TableSteps + 1];
            tableStep = HeightM / TableSteps;
            double v = 0;
            float prevArea = Mathf.PI * Mathf.Pow(RadiusAt(0f), 2);
            for (int i = 1; i <= TableSteps; i++)
            {
                float area = Mathf.PI * Mathf.Pow(RadiusAt(i * tableStep), 2);
                v += 0.5 * (area + prevArea) * tableStep * 1e6; // m^3 -> mL
                prevArea = area;
                volTable[i] = (float)v;
            }
            CapacityMl = volTable[TableSteps];
        }

        float RadiusAt(float y)
        {
            for (int i = 0; i < innerProfile.Length - 1; i++)
            {
                Vector2 a = innerProfile[i], b = innerProfile[i + 1];
                if (b.y <= a.y) continue;
                if (y >= a.y && y <= b.y) return Mathf.Lerp(a.x, b.x, (y - a.y) / (b.y - a.y));
            }
            return y <= innerProfile[0].y ? innerProfile[0].x : innerProfile[innerProfile.Length - 1].x;
        }

        public float HeightForVolume(float ml)
        {
            EnsureGeometry();
            if (ml <= 0) return 0;
            if (ml >= volTable[TableSteps]) return HeightM;
            int lo = 0, hi = TableSteps;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) / 2;
                if (volTable[mid] < ml) lo = mid; else hi = mid;
            }
            float t = (ml - volTable[lo]) / Mathf.Max(1e-6f, volTable[hi] - volTable[lo]);
            return (lo + t) * tableStep;
        }

        public float LevelM => Contents == null ? 0 : HeightForVolume((float)Contents.VolumeMl);
        public Vector3 MouthWorld => transform.TransformPoint(0, HeightM, 0);
        public Vector3 SurfaceWorld => transform.TransformPoint(0, LevelM, 0);
        public float TiltDegrees => Vector3.Angle(transform.up, Vector3.up);

        /// <summary>Lowest point of the rim: where liquid leaves when tilted.</summary>
        public Vector3 LipWorld
        {
            get
            {
                Vector3 d = transform.InverseTransformDirection(Vector3.down);
                d.y = 0;
                if (d.sqrMagnitude < 1e-6f) d = Vector3.right;
                d.Normalize();
                return transform.TransformPoint(d * MouthRadius + Vector3.up * HeightM);
            }
        }

        // ---------------- liquid ----------------

        public void Fill(string substanceId, double molarity, float volumeMl)
        {
            Contents.AddSolution(substanceId, molarity, volumeMl / 1000.0);
        }

        public void Empty() { Contents?.Clear(); }

        public void Receive(Mixture part, Vessel source)
        {
            if (part == null || (part.IsEmpty && part.Contents.Count == 0)) return;
            if (!canReceive) { SpillManager.Spill(part, MouthWorld, false); return; }
            if (liquidVisual != null) liquidVisual.NoteIncoming(part);
            Contents.Merge(part);
            if (Contents.VolumeMl > CapacityMl + 1e-6)
            {
                var excess = Contents.TakeVolume((Contents.VolumeMl - CapacityMl) / 1000.0);
                SpillManager.Spill(excess, MouthWorld, true, displayName);
            }
            Received?.Invoke(this, part, source);
        }

        /// <summary>Move volumeMl out of this vessel into target (or spill it).</summary>
        public void Transfer(float volumeMl, Vector3 from, Vessel target)
        {
            if (volumeMl <= 0 || Contents == null || Contents.IsEmpty) return;
            var part = Contents.TakeVolume(volumeMl / 1000.0);
            if (target != null) target.Receive(part, this);
            else SpillManager.Spill(part, from, false);
        }

        /// <summary>The receiving vessel whose mouth is under a point, if any.</summary>
        public static Vessel FindBelow(Vector3 point, Vessel exclude)
        {
            Vessel best = null;
            float bestY = float.NegativeInfinity;
            foreach (var v in All)
            {
                if (v == exclude || !v.canReceive || v.Contents == null) continue;
                Vector3 mouth = v.MouthWorld;
                if (mouth.y > point.y - 0.003f) continue;
                float dx = point.x - mouth.x, dz = point.z - mouth.z;
                float r = v.catchRadius * ChemBenchApp.S;
                if (dx * dx + dz * dz > r * r) continue;
                if (mouth.y > bestY) { best = v; bestY = mouth.y; }
            }
            return best;
        }

        /// <summary>Where a falling stream from 'from' lands (liquid surface of the target, or the bench).</summary>
        public static Vector3 LandingPoint(Vector3 from, Vessel target)
        {
            if (target != null)
            {
                float y = target.Contents.IsEmpty ? target.transform.position.y : target.SurfaceWorld.y;
                return new Vector3(from.x, y, from.z);
            }
            var bench = ChemBenchApp.Instance != null ? ChemBenchApp.Instance.Bench : null;
            float floor = bench != null ? bench.transform.position.y : from.y - 0.5f;
            return new Vector3(from.x, Mathf.Min(floor, from.y), from.z);
        }

        public static Color ToColor(Mixture.Appearance look)
        {
            var c = new Color(look.Liquid.r, look.Liquid.g, look.Liquid.b, Mathf.Max(0.35f, look.Liquid.a + 0.25f));
            return Color.Lerp(c, new Color(look.CloudColour.r, look.CloudColour.g, look.CloudColour.b, 0.95f), look.Cloudiness);
        }
    }
}
