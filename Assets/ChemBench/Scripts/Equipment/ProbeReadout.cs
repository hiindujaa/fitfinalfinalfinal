using UnityEngine;

namespace ChemBench
{
    /// <summary>Thermometer (plus optional pH and gas volume) for a vessel, with a live reading above it.</summary>
    public class ProbeReadout : MonoBehaviour
    {
        public Vessel target;
        public TextMesh text;
        public bool showTemperature = true;
        public bool showPH;
        public bool showGas;

        void Update()
        {
            if (target == null || text == null || target.Contents == null) return;
            var m = target.Contents;
            string s = "";
            if (showTemperature) s += $"{m.TemperatureC:0.0} °C";
            if (showPH) s += (s.Length > 0 ? "\n" : "") + $"pH {m.PH:0.0}";
            if (showGas) s += (s.Length > 0 ? "\n" : "") + $"gas {m.TotalGasMol * 24000.0:0} mL";
            text.text = s;
        }
    }
}
