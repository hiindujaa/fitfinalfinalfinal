using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChemBench
{
    /// <summary>What a vessel is filled with when its experiment starts. Edit the list in the Inspector.</summary>
    [RequireComponent(typeof(Vessel))]
    public class StartingContents : MonoBehaviour, IResettable
    {
        [Serializable]
        public class Fill
        {
            [Tooltip("Substance id from chemdata.json, e.g. HCl, NaOH, CuSO4, water, universal")]
            public string substance = "HCl";
            [Tooltip("Concentration in mol/L")]
            public float molarity = 0.1f;
            public float volumeMl = 25f;
        }

        public List<Fill> fills = new List<Fill>();

        public void ResetForExperiment()
        {
            var v = GetComponent<Vessel>();
            v.Empty();
            foreach (var f in fills) v.Fill(f.substance, f.molarity, f.volumeMl);
        }
    }

    /// <summary>Anything that needs putting back to its starting state when an experiment (re)starts.</summary>
    public interface IResettable { void ResetForExperiment(); }
}
