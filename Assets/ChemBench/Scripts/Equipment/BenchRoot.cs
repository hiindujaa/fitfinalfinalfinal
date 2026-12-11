using UnityEngine;

namespace ChemBench
{
    /// <summary>
    /// The lab bench placed on a real table. Local origin = centre of the top surface; -Z is the front edge (towards the student).
    /// Experiments live under it as child objects.
    /// </summary>
    public class BenchRoot : MonoBehaviour
    {
        [Tooltip("Size of the bench top (m, before scaling).")]
        public float width = 0.9f;
        public float depth = 0.5f;
        [Tooltip("Parent of the experiment objects.")]
        public Transform experimentsRoot;
        [Tooltip("Parent for spill puddles and contact shadows created while playing.")]
        public Transform effectsRoot;

        public SpillManager Spills => GetComponent<SpillManager>();
        public Transform EffectsRoot => effectsRoot != null ? effectsRoot : transform;

        public bool ContainsLocal(Vector3 local) =>
            Mathf.Abs(local.x) <= width * 0.5f && Mathf.Abs(local.z) <= depth * 0.5f;

        /// <summary>Project a world point onto the bench top, keeping a footprint fully on the bench.</summary>
        public Vector3 ClampToTop(Vector3 world, float footprintRadius)
        {
            Vector3 l = transform.InverseTransformPoint(world);
            float hx = Mathf.Max(0, width * 0.5f - footprintRadius);
            float hz = Mathf.Max(0, depth * 0.5f - footprintRadius);
            l.x = Mathf.Clamp(l.x, -hx, hx);
            l.z = Mathf.Clamp(l.z, -hz, hz);
            l.y = 0;
            return transform.TransformPoint(l);
        }

        public Vector3 LocalToWorld(Vector3 local) => transform.TransformPoint(local);

        public Plane TopPlane => new Plane(transform.up, transform.position);
    }
}
