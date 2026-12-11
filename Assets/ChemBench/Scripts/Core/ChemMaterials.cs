using UnityEngine;

namespace ChemBench
{
    /// <summary>Shader property names used by the ChemBench shaders (set from scripts with MaterialPropertyBlocks).</summary>
    public static class ChemMaterials
    {
        public static readonly int ColorId = Shader.PropertyToID("_Color");
        public static readonly int EmissionId = Shader.PropertyToID("_Emission");
        public static readonly int FillYId = Shader.PropertyToID("_FillY");
        public static readonly int CloudId = Shader.PropertyToID("_Cloud");
        public static readonly int CloudColorId = Shader.PropertyToID("_CloudColor");
    }
}
