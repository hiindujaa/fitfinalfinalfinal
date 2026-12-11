using UnityEngine;

namespace ChemBench
{
    /// <summary>
    /// 50 mL burette. The tap angle sets the flow: nearly closed = drops, open = stream.
    /// The scale is real size, so reading it to 0.05 mL means leaning in with the phone.
    /// </summary>
    public class Burette : MonoBehaviour, IResettable
    {
        [Header("Parts (set up in the prefab)")]
        public Vessel tube;
        public Stopcock tap;
        public Transform tip;
        public PourStream stream;
        [Tooltip("Object that follows the liquid level (holds the reading text).")]
        public Transform readingRoot;
        [Tooltip("Text showing the reading, e.g. 12.35 mL.")]
        public TextMesh readingText;

        [Header("Filling")]
        public string substance = "NaOH";
        public float molarity = 0.1f;
        public float fillMl = 50f;

        [Header("Flow")]
        public float maxFlowMlPerSec = 1.4f;
        public float dropMl = 0.05f;
        [Tooltip("Below this flow (mL/s) the burette delivers single drops.")]
        public float dropwiseBelow = 0.35f;

        public float ZeroVolumeMl { get; private set; }
        public float DeliveredMl { get; private set; }
        public float FlowMlPerSec { get; private set; }
        public float Reading => tube.Contents == null ? 0 : ZeroVolumeMl - (float)tube.Contents.VolumeMl;

        float dropAccum;

        public void ResetForExperiment()
        {
            tube.Empty();
            tube.Fill(substance, molarity, fillMl);
            ZeroVolumeMl = fillMl;
            DeliveredMl = 0;
            dropAccum = 0;
            tap.SetAngle(0);
        }

        void Update()
        {
            if (tube == null || tube.Contents == null) return;
            float a = tap.Openness;
            float flow = a < 0.04f ? 0f : maxFlowMlPerSec * Mathf.Pow((a - 0.04f) / 0.96f, 2.2f);
            if (tube.Contents.IsEmpty) flow = 0;
            FlowMlPerSec = flow;

            Vector3 tipPos = tip.position;
            var target = Vessel.FindBelow(tipPos, tube);
            Vector3 land = Vessel.LandingPoint(tipPos, target);

            if (flow <= 0) { stream.Hide(); dropAccum = 0; }
            else
            {
                Color colour = Vessel.ToColor(tube.Contents.GetAppearance());
                if (flow < dropwiseBelow)
                {
                    stream.Hide();
                    dropAccum += flow * Time.deltaTime;
                    while (dropAccum >= dropMl && !tube.Contents.IsEmpty)
                    {
                        dropAccum -= dropMl;
                        Deliver(dropMl, tipPos, target);
                        Fx.Drop(tipPos, land.y, colour);
                    }
                }
                else
                {
                    Deliver(Mathf.Min(flow * Time.deltaTime, (float)tube.Contents.VolumeMl), tipPos, target);
                    stream.Show(tipPos, land, flow * 8f, colour);
                }
            }

            if (readingRoot != null) readingRoot.position = tube.SurfaceWorld;
            if (readingText != null)
            {
                if (readingText.gameObject.activeInHierarchy)
                    readingText.text = $"{Mathf.Max(0, Mathf.Round(Reading / 0.05f) * 0.05f):0.00} mL";
            }
        }

        void Deliver(float ml, Vector3 from, Vessel target)
        {
            if (ml <= 0) return;
            DeliveredMl += ml;
            tube.Transfer(ml, from, target);
        }
    }
}
