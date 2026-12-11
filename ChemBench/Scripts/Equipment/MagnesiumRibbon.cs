using System;
using UnityEngine;

namespace ChemBench
{
    /// <summary>A strip of magnesium. Hold it over a beaker (green ring) and tap to drop it in. It shrinks as it reacts.</summary>
    public class MagnesiumRibbon : MonoBehaviour, IDroppable, IResettable
    {
        [Tooltip("Amount of magnesium in this strip (mol). 0.005 mol = 0.12 g")]
        public float moles = 0.005f;
        public Transform strip;
        [Tooltip("Objects to hide once it is in the beaker (e.g. its label).")]
        public GameObject[] hideWhenDropped;

        public Vessel Inside { get; private set; }
        public event Action<MagnesiumRibbon, Vessel> Dropped;

        Vector3 stripScale;
        bool scaleCaptured;

        void Awake() { CaptureScale(); }

        void CaptureScale()
        {
            if (scaleCaptured || strip == null) return;
            stripScale = strip.localScale;
            scaleCaptured = true;
        }

        public void ResetForExperiment()
        {
            CaptureScale();
            Inside = null;
            if (strip != null) { strip.localScale = stripScale; strip.gameObject.SetActive(true); }
            SetPickable(true);
        }

        void SetPickable(bool on)
        {
            var g = GetComponent<Grabbable>(); if (g != null) g.enabled = on;
            var col = GetComponent<Collider>(); if (col != null) col.enabled = on;
            var sh = GetComponent<BlobShadow>(); if (sh != null) sh.enabled = on;
            if (hideWhenDropped != null) foreach (var h in hideWhenDropped) if (h != null) h.SetActive(on);
        }

        public bool OnDroppedInto(Vessel target)
        {
            if (target == null || target.Contents == null || target.Contents.IsEmpty) return false;
            target.Contents.AddSolid("Mg(s)", moles);
            Inside = target;
            SetPickable(false);
            transform.SetParent(target.transform, false);
            transform.localPosition = new Vector3(0, 0.003f, 0);
            transform.localRotation = Quaternion.Euler(0, 30, 0);
            transform.localScale = Vector3.one;
            Dropped?.Invoke(this, target);
            return true;
        }

        void Update()
        {
            if (Inside == null || strip == null) return;
            float frac = (float)(Inside.Contents.Moles("Mg(s)") / moles);
            if (frac < 0.01f) { strip.gameObject.SetActive(false); return; }
            strip.gameObject.SetActive(true);
            float k = Mathf.Sqrt(Mathf.Clamp01(frac));
            strip.localScale = new Vector3(stripScale.x * k, stripScale.y, stripScale.z * k);
        }
    }

    /// <summary>Things that can be dropped into the vessel they are held over (instead of being put on the bench).</summary>
    public interface IDroppable { bool OnDroppedInto(Vessel target); }
}
