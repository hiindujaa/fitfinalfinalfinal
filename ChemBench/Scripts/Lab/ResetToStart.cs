using UnityEngine;

namespace ChemBench
{
    /// <summary>Remembers where an object started (parent, position, rotation, scale) and puts it back on restart.</summary>
    public class ResetToStart : MonoBehaviour
    {
        Transform startParent;
        Vector3 startPos, startScale;
        Quaternion startRot;
        bool captured;

        void Awake() { Capture(); }

        public void Capture()
        {
            if (captured) return;
            startParent = transform.parent;
            startPos = transform.localPosition;
            startRot = transform.localRotation;
            startScale = transform.localScale;
            captured = true;
        }

        public void Restore()
        {
            if (!captured) { Capture(); return; }
            if (transform.parent != startParent) transform.SetParent(startParent, false);
            transform.localPosition = startPos;
            transform.localRotation = startRot;
            transform.localScale = startScale;
            gameObject.SetActive(true);
            var g = GetComponent<Grabbable>();
            if (g != null) g.StopMoving();
        }
    }
}
