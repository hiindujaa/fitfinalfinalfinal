using UnityEngine;

namespace ChemBench
{
    /// <summary>Shows its children only when the camera is close (the "lean in to read" mechanic).</summary>
    public class ShowWhenClose : MonoBehaviour
    {
        public float distance = 0.35f;
        public GameObject target;

        void LateUpdate()
        {
            var cam = ChemBenchApp.MainCamera;
            if (cam == null || target == null) return;
            bool close = Vector3.Distance(cam.transform.position, transform.position) < distance * ChemBenchApp.S;
            if (target.activeSelf != close) target.SetActive(close);
        }
    }
}
