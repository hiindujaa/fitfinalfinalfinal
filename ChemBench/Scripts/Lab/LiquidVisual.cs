using System;
using ChemBench.Chemistry;
using UnityEngine;

namespace ChemBench
{
    /// <summary>
    /// Shows a vessel's liquid: colour, level that stays flat when tilted, precipitate cloudiness, bubbles,
    /// and a short colour "flash" where new liquid lands before it mixes in.
    /// </summary>
    [RequireComponent(typeof(Vessel))]
    public class LiquidVisual : MonoBehaviour
    {
        [Tooltip("Renderer using the ChemBench/Liquid shader (the 'Liquid' child).")]
        public Renderer liquidRenderer;
        public bool showBubbles = true;
        [Tooltip("How long a colour flash takes to fade (s).")]
        public float flashFadeSeconds = 1.4f;

        Vessel vessel;
        MaterialPropertyBlock mpb;
        Color flashColour;
        float flashT;
        const double MixZoneMl = 0.3;

        void Awake()
        {
            vessel = GetComponent<Vessel>();
            mpb = new MaterialPropertyBlock();
        }

        /// <summary>Called by the Vessel just before new liquid is mixed in.</summary>
        public void NoteIncoming(Mixture part)
        {
            var contents = vessel.Contents;
            if (contents == null || contents.IsEmpty) return;
            var before = contents.GetAppearance();
            var zone = contents.Clone().TakeVolume(Math.Min(MixZoneMl, contents.VolumeMl) / 1000.0);
            zone.Merge(part);
            var local = zone.GetAppearance();
            Color a = ToLiquid(before), b = ToLiquid(local);
            float diff = Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) + Mathf.Abs(a.a - b.a) * 2f;
            if (diff > 0.2f) { flashColour = b; flashT = 1f; }
        }

        static Color ToLiquid(Mixture.Appearance look)
        {
            var c = new Color(look.Liquid.r, look.Liquid.g, look.Liquid.b, look.Liquid.a);
            return Color.Lerp(c, new Color(look.CloudColour.r, look.CloudColour.g, look.CloudColour.b, 0.92f), look.Cloudiness);
        }

        void LateUpdate()
        {
            var contents = vessel.Contents;
            if (liquidRenderer == null || contents == null) return;

            var look = contents.GetAppearance();
            var col = new Color(look.Liquid.r, look.Liquid.g, look.Liquid.b, look.Liquid.a);
            if (flashT > 0)
            {
                col = Color.Lerp(col, flashColour, flashT * 0.85f);
                flashT = Mathf.Max(0, flashT - Time.deltaTime / flashFadeSeconds);
            }

            liquidRenderer.GetPropertyBlock(mpb);
            mpb.SetColor(ChemMaterials.ColorId, col);
            mpb.SetColor(ChemMaterials.CloudColorId, new Color(look.CloudColour.r, look.CloudColour.g, look.CloudColour.b, 1));
            mpb.SetFloat(ChemMaterials.CloudId, look.Cloudiness);
            mpb.SetFloat(ChemMaterials.FillYId, contents.IsEmpty ? -1e5f : vessel.SurfaceWorld.y);
            liquidRenderer.SetPropertyBlock(mpb);
            liquidRenderer.enabled = !contents.IsEmpty;

            if (showBubbles && look.Bubbling > 0 && UnityEngine.Random.value < look.Bubbling * 0.6f)
            {
                Vector2 r = UnityEngine.Random.insideUnitCircle * vessel.BodyRadius * 0.7f;
                Fx.Bubble(transform.TransformPoint(r.x, 0.004f, r.y), vessel.SurfaceWorld.y);
            }
        }
    }
}
