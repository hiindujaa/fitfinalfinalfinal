using UnityEngine;

namespace ChemBench
{
    /// <summary>
    /// Editor / desktop fallback so the team can iterate without deploying to a phone:
    /// WASD move, R/F up/down, right-drag look, hold-click to lift glassware, Q/E to tilt it.
    /// </summary>
    public class DesktopRig : MonoBehaviour
    {
        public float moveSpeed = 0.5f;
        public float lookSpeed = 0.15f;
        float yaw, pitch;

        void Start()
        {
            var e = transform.eulerAngles;
            yaw = e.y;
            pitch = e.x > 180 ? e.x - 360 : e.x;
        }

        void Update()
        {
            if (InputShim.LookHeld())
            {
                Vector2 d = InputShim.LookDelta();
                yaw += d.x * lookSpeed;
                pitch = Mathf.Clamp(pitch - d.y * lookSpeed, -89f, 89f);
            }
            transform.rotation = Quaternion.Euler(pitch, yaw, 0);

            Vector3 m = InputShim.MoveAxes();
            Vector3 flatF = transform.forward; flatF.y = 0; flatF.Normalize();
            Vector3 flatR = transform.right; flatR.y = 0; flatR.Normalize();
            transform.position += (flatR * m.x + Vector3.up * m.y + flatF * m.z) * moveSpeed * Time.deltaTime;
        }
    }
}
