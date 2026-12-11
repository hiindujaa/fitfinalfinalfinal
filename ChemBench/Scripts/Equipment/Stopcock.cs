using UnityEngine;

namespace ChemBench
{
    /// <summary>A tap the student turns by dragging on it. 0 = closed, 90 = fully open.</summary>
    public class Stopcock : MonoBehaviour
    {
        public Transform handle;
        public float maxAngle = 90f;

        public float Angle { get; private set; }
        public float Openness => Angle / maxAngle;

        public void Turn(float degrees) => SetAngle(Angle + degrees);

        public void SetAngle(float a)
        {
            Angle = Mathf.Clamp(a, 0f, maxAngle);
            if (handle != null) handle.localRotation = Quaternion.Euler(0, 0, Angle);
        }
    }
}
