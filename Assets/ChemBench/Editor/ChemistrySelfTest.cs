using System;
using System.Collections.Generic;
using ChemBench.Chemistry;
using UnityEditor;
using UnityEngine;

namespace ChemBench.EditorTools
{
    /// <summary>
    /// Regression checks for the chemistry engine against textbook values.
    /// Menu: ChemBench > Run Chemistry Self-Test. Run it after any change to Mixture.cs or chemdata.json.
    /// </summary>
    public static class ChemistrySelfTest
    {
        [MenuItem("ChemBench/Run Chemistry Self-Test", priority = 20)]
        public static void Run()
        {
            var json = Resources.Load<TextAsset>("ChemBench/chemdata");
            var db = new ChemDatabase(JsonUtility.FromJson<ChemDatabaseJson>(json.text));
            var results = new List<string>();
            int fails = 0;

            void Check(string name, double actual, double expected, double tol)
            {
                bool ok = Math.Abs(actual - expected) <= tol;
                if (!ok) fails++;
                results.Add($"{(ok ? "PASS" : "FAIL")}  {name}: {actual:0.000} (expected {expected:0.000} ± {tol})");
            }

            Mixture Titrate(string acid, double vBaseMl)
            {
                var m = new Mixture(db);
                m.AddSolution(acid, 0.1, 0.025);
                if (vBaseMl > 0) m.AddSolution("NaOH", 0.1, vBaseMl / 1000.0);
                return m;
            }

            // Strong acid / strong base titration curve
            Check("0.1 M HCl", Titrate("HCl", 0).PH, 1.00, 0.02);
            Check("HCl + 24.9 mL NaOH", Titrate("HCl", 24.9).PH, 3.70, 0.05);
            Check("HCl equivalence", Titrate("HCl", 25.0).PH, 7.00, 0.05);
            Check("HCl + 25.1 mL NaOH", Titrate("HCl", 25.1).PH, 10.30, 0.05);

            // Weak acid
            Check("0.1 M ethanoic acid", Titrate("CH3COOH", 0).PH, 2.88, 0.05);
            Check("Ethanoic half-equivalence = pKa", Titrate("CH3COOH", 12.5).PH, 4.74, 0.05);
            Check("Ethanoic equivalence", Titrate("CH3COOH", 25.0).PH, 8.72, 0.05);

            // Neutralisation heat: 25 mL + 25 mL of 0.1 M -> ~0.69 C rise
            var heat = Titrate("HCl", 25.0);
            Check("Neutralisation temperature rise", heat.TemperatureC - ChemDatabase.RoomTemperatureC, 0.685, 0.05);

            // Precipitation
            var cu = new Mixture(db);
            cu.AddSolution("CuSO4", 0.1, 0.010);
            cu.AddSolution("NaOH", 0.1, 0.020);
            Check("Cu(OH)2 precipitated fraction", cu.Moles("Cu(OH)2(s)") / 0.001, 1.0, 0.01);

            var ag = new Mixture(db);
            ag.AddSolution("AgNO3", 0.1, 0.010);
            ag.AddSolution("NaCl", 0.1, 0.010);
            Check("AgCl precipitated fraction", ag.Moles("AgCl(s)") / 0.001, 1.0, 0.01);

            var agOx = new Mixture(db);
            agOx.AddSolution("AgNO3", 0.1, 0.005);
            agOx.AddSolution("NaOH", 1.0, 0.0001);
            Check("Ag+ + OH- gives silver oxide", agOx.Moles("Ag2O(s)") > 0 ? 1 : 0, 1, 0);

            var fe = new Mixture(db);
            fe.AddSolution("FeCl3", 0.1, 0.005);
            fe.AddSolution("HCl", 1.0, 0.00025);
            Check("Acidified FeCl3 stays clear", fe.Moles("Fe(OH)3(s)"), 0.0, 1e-9);
            for (int i = 0; i < 3; i++) fe.AddSolution("NaOH", 1.0, 0.0001);
            Check("Fe(OH)3 forms after 3 drops of NaOH", fe.Moles("Fe(OH)3(s)") > 5e-5 ? 1 : 0, 1, 0);

            var redissolve = cu.Clone();
            redissolve.AddSolution("HCl", 1.0, 0.010);
            Check("Cu(OH)2 redissolves in excess acid", redissolve.Moles("Cu(OH)2(s)"), 0.0, 1e-6);

            // Indicator colour
            var pink = Titrate("HCl", 26.0);
            pink.AddSolution("phenolphthalein", 0.016, 0.0001);
            Check("Phenolphthalein pink above pH 10 (alpha)", pink.GetAppearance().Liquid.a > 0.5f ? 1 : 0, 1, 0);
            var clear = Titrate("HCl", 20.0);
            clear.AddSolution("phenolphthalein", 0.016, 0.0001);
            Check("Phenolphthalein colourless in acid (alpha)", clear.GetAppearance().Liquid.a, 0.32, 0.05);

            // Magnesium + acid kinetics
            var mg = new Mixture(db);
            mg.AddSolution("HCl", 1.0, 0.050);
            mg.AddSolid("Mg(s)", 0.001);
            for (int i = 0; i < 600; i++) mg.Step(0.1);
            Check("Mg fully reacted in 60 s with 1 M HCl", mg.Moles("Mg(s)"), 0.0, 2e-5);
            Check("H2 released (mol)", mg.TotalGasMol, 0.001, 2e-5);

            // Pouring conserves amounts
            var a = new Mixture(db);
            a.AddSolution("NaCl", 0.5, 0.100);
            var part = a.TakeVolume(0.030);
            Check("Pour: volume left (mL)", a.VolumeMl, 70, 1e-6);
            Check("Pour: Na+ moved", part.Moles("Na+"), 0.015, 1e-9);

            string report = string.Join("\n", results);
            if (fails == 0) Debug.Log("[ChemBench] Chemistry self-test: all passed\n" + report);
            else Debug.LogError($"[ChemBench] Chemistry self-test: {fails} failed\n" + report);
        }
    }
}
