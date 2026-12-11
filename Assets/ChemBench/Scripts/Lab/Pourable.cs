using UnityEngine;

namespace ChemBench
{
    /// <summary>
    /// Tilt-to-pour. When the vessel tilts past the angle where its liquid reaches the lip, it pours:
    /// a stream (beakers) or single drops (dropper bottles). Tilt further to pour faster.
    /// If the vessel is locked over another one (see InteractionController), everything goes into that one.
    /// </summary>
    [RequireComponent(typeof(Vessel))]
    public class Pourable : MonoBehaviour
    {
        public enum Style { Stream, Drops }

        public Style style = Style.Stream;
        [Tooltip("Volume of one drop (mL), for the Drops style.")]
        public float dropVolumeMl = 0.05f;
        [Tooltip("Radius (m) used for the pour threshold angle. Bigger = starts pouring at a smaller tilt.")]
        public float pourRadius = 0.034f;
        [Tooltip("Flow (mL/s) at a full extra 90 degrees of tilt.")]
        public float maxFlowMlPerSec = 120f;
        public PourStream stream;

        public float FlowMlPerSec { get; private set; }

        Vessel vessel;
        float dropAccum;

        void Awake() { vessel = GetComponent<Vessel>(); }

        void Update()
        {
            FlowMlPerSec = 0;
            var contents = vessel.Contents;
            if (contents == null || contents.IsEmpty) { Stop(); return; }

            float tilt = vessel.TiltDegrees;
            float crit = Mathf.Atan2(vessel.HeightM - vessel.LevelM, pourRadius) * Mathf.Rad2Deg;
            if (tilt <= crit) { Stop(); return; }

            float excess = Mathf.Sin(Mathf.Min(tilt - crit, 90f) * Mathf.Deg2Rad);
            float flow = maxFlowMlPerSec * Mathf.Pow(excess, 1.5f) * (pourRadius / 0.034f);
            Vector3 lip = vessel.LipWorld;
            var target = vessel.LockedTarget != null && vessel.LockedTarget.Contents != null ? vessel.LockedTarget : Vessel.FindBelow(lip, vessel);
            Vector3 aim = target != null ? new Vector3(target.MouthWorld.x, lip.y, target.MouthWorld.z) : lip;
            Vector3 land = Vessel.LandingPoint(aim, target);
            Color colour = Vessel.ToColor(contents.GetAppearance());

            if (style == Style.Drops)
            {
                if (stream != null) stream.Hide();
                float dropsPerSec = Mathf.Clamp(flow * 0.4f, 0.7f, 4f);
                dropAccum += dropsPerSec * Time.deltaTime;
                while (dropAccum >= 1f && !contents.IsEmpty)
                {
                    dropAccum -= 1f;
                    vessel.Transfer(Mathf.Min(dropVolumeMl, (float)contents.VolumeMl), lip, target);
                    Fx.Drop(new Vector3(land.x, lip.y, land.z), land.y, colour);
                }
                FlowMlPerSec = dropsPerSec * dropVolumeMl;
            }
            else
            {
                vessel.Transfer(Mathf.Min(flow * Time.deltaTime, (float)contents.VolumeMl), lip, target);
                FlowMlPerSec = flow;
                if (stream != null) stream.Show(lip, land, flow, colour);
            }
        }

        void Stop()
        {
            dropAccum = 0;
            if (stream != null) stream.Hide();
        }
    }
}
