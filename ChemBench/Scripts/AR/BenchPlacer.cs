using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ChemBench
{
    /// <summary>
    /// While placing: moves the Reticle (a bench-sized outline you build in the scene) to the table under the
    /// centre of the screen; a tap places the bench there.
    /// </summary>
    public class BenchPlacer : MonoBehaviour
    {
        public ARRaycastManager raycaster;
        public ARPlaneManager planes;
        [Tooltip("Bench outline object shown on the table while placing.")]
        public GameObject reticle;

        public event Action<Pose> Placed;
        public bool HasTarget { get; private set; }

        static readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();

        void OnDisable()
        {
            if (reticle != null) reticle.SetActive(false);
            HasTarget = false;
        }

        void Update()
        {
            var cam = ChemBenchApp.MainCamera;
            if (cam == null || raycaster == null) return;

            HasTarget = false;
            Pose pose = default;
            var centre = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            if (raycaster.Raycast(centre, hits, TrackableType.PlaneWithinPolygon))
            {
                foreach (var h in hits)
                {
                    var plane = planes != null ? planes.GetPlane(h.trackableId) : null;
                    if (plane != null && plane.alignment != PlaneAlignment.HorizontalUp) continue;
                    pose = h.pose;
                    HasTarget = true;
                    break;
                }
            }

            if (HasTarget)
            {
                // Front edge (-Z) of the bench faces the student.
                Vector3 away = pose.position - cam.transform.position;
                away.y = 0;
                if (away.sqrMagnitude < 1e-4f) away = Vector3.forward;
                pose.rotation = Quaternion.LookRotation(away.normalized, Vector3.up);
                if (reticle != null)
                {
                    reticle.transform.SetPositionAndRotation(pose.position, pose.rotation);
                    // Build the reticle at real size (1x); it is scaled to match the bench.
                    if (ChemBenchApp.Instance != null) reticle.transform.localScale = Vector3.one * ChemBenchApp.Instance.benchScale;
                }
            }
            if (reticle != null && reticle.activeSelf != HasTarget) reticle.SetActive(HasTarget);

            var p = InputShim.GetPointer();
            if (p.began && HasTarget && !InputShim.IsOverUI(p.position)) Placed?.Invoke(pose);
        }
    }
}
