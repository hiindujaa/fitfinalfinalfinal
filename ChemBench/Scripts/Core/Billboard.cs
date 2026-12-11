using UnityEngine;

namespace ChemBench
{
    /// <summary>Keeps an object turned towards the camera around the vertical axis.</summary>
    public class Billboard : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = ChemBenchApp.MainCamera;
            if (cam == null) return;
            Vector3 d = transform.position - cam.transform.position;
            d.y = 0;
            if (d.sqrMagnitude < 1e-6f) return;
            transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
        }
    }
}
