// ChemBench AR - chemistry data model.
// Pure C# (no UnityEngine dependency) so the engine can be unit-tested outside Unity.
// Data lives in Resources/ChemBench/chemdata.json: adding an experiment means adding data, not code.
using System;
using System.Collections.Generic;

namespace ChemBench.Chemistry
{
    // ---------- JSON shapes (field names match chemdata.json; JsonUtility-compatible) ----------

    [Serializable] public class ChemDatabaseJson
    {
        public SpeciesJson[] species;
        public SubstanceJson[] substances;
        public PrecipitationRule[] precipitations;
        public MetalAcidRule[] metalAcid;
        public IndicatorJson[] indicators;
    }

    [Serializable] public class SpeciesJson
    {
        public string id;
        public string name;
        public int charge;
        public string kind;            // ion | weakAcid | weakBase | indicator | solid | metal | neutral
        public double ka;              // weakAcid: Ka. weakBase: Ka of the conjugate acid (e.g. NH4+)
        public float[] colour;         // rgba tint in solution (ions) or of the solid
        public string colourName;      // word used in observations, e.g. "pale blue"
        public float colourStrength;   // tint weight per mol/L
        public float[] flameColour;    // rgba, for flame tests
        public bool settles;           // stays behind when the container is poured (e.g. metal ribbon)
    }

    [Serializable] public class SubstanceComponent { public string species; public double n; }

    [Serializable] public class SubstanceJson
    {
        public string id;
        public string name;
        public string formula;
        public SubstanceComponent[] components; // moles of species per mole of substance
    }

    // cation(a) + anion(b) <=> product(s).  anion "OH-" is implicit (derived from pH).
    [Serializable] public class PrecipitationRule
    {
        public string cation; public int a;
        public string anion;  public int b;
        public double ksp;
        public string product;
    }

    // metal(s) + 2H+ -> ion + gas.  rate in mol/s per (mol/L H+), scaled by (n/refMoles)^(2/3) for surface area.
    [Serializable] public class MetalAcidRule
    {
        public string metal; public string ion;
        public double rate; public double refMoles;
        public double dH;   // J/mol, negative = exothermic
        public string gas;
    }

    [Serializable] public class ColourStop { public float pH; public float[] colour; }

    [Serializable] public class IndicatorJson
    {
        public string species;
        public float strength;   // tint weight per mol/L
        public ColourStop[] stops;
    }

    // ---------- runtime model ----------

    public enum SpeciesKind { Ion, WeakAcid, WeakBase, Indicator, Solid, Metal, Neutral }

    public struct ChemColour
    {
        public float r, g, b, a;
        public ChemColour(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }

        public static ChemColour From(float[] v, ChemColour fallback)
        {
            if (v == null || v.Length < 3) return fallback;
            return new ChemColour(v[0], v[1], v[2], v.Length > 3 ? v[3] : 1f);
        }

        public static ChemColour Lerp(ChemColour x, ChemColour y, float t)
        {
            t = t < 0 ? 0 : (t > 1 ? 1 : t);
            return new ChemColour(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t);
        }
    }

    public sealed class Species
    {
        public string Id, Name;
        public int Charge;
        public SpeciesKind Kind;
        public double Ka;
        public bool HasColour; public ChemColour Colour; public float ColourStrength;
        public string ColourName;
        public bool HasFlame;  public ChemColour Flame;
        public bool Settles;
        public Indicator Indicator; // set for indicator species
    }

    public sealed class Indicator
    {
        public float Strength;
        public float[] StopPH;
        public ChemColour[] StopColour;

        public ChemColour ColourAt(double pH)
        {
            int n = StopPH.Length;
            if (pH <= StopPH[0]) return StopColour[0];
            if (pH >= StopPH[n - 1]) return StopColour[n - 1];
            for (int i = 0; i < n - 1; i++)
            {
                if (pH <= StopPH[i + 1])
                {
                    float t = (float)((pH - StopPH[i]) / (StopPH[i + 1] - StopPH[i]));
                    return ChemColour.Lerp(StopColour[i], StopColour[i + 1], t);
                }
            }
            return StopColour[n - 1];
        }
    }

    public sealed class Substance
    {
        public string Id, Name, Formula;
        public SubstanceComponent[] Components;
    }

    public sealed class ChemDatabase
    {
        public const double Kw = 1e-14;
        public const double RoomTemperatureC = 20.0;
        public const double NeutralisationHeatJPerMol = 57300.0;
        public const double WaterHeatCapacityJPerGK = 4.18;

        readonly Dictionary<string, Species> species = new Dictionary<string, Species>();
        readonly Dictionary<string, Substance> substances = new Dictionary<string, Substance>();
        public readonly List<PrecipitationRule> Precipitations = new List<PrecipitationRule>();
        public readonly List<MetalAcidRule> MetalAcid = new List<MetalAcidRule>();

        public IEnumerable<Species> AllSpecies => species.Values;
        public IEnumerable<Substance> AllSubstances => substances.Values;

        public ChemDatabase(ChemDatabaseJson json)
        {
            if (json == null) throw new ArgumentNullException(nameof(json));
            var white = new ChemColour(1, 1, 1, 1);

            foreach (var s in json.species ?? new SpeciesJson[0])
            {
                var sp = new Species
                {
                    Id = s.id, Name = string.IsNullOrEmpty(s.name) ? s.id : s.name,
                    Charge = s.charge, Kind = ParseKind(s.kind, s.id), Ka = s.ka,
                    HasColour = s.colour != null && s.colour.Length >= 3,
                    Colour = ChemColour.From(s.colour, white),
                    ColourStrength = s.colourStrength,
                    ColourName = s.colourName,
                    HasFlame = s.flameColour != null && s.flameColour.Length >= 3,
                    Flame = ChemColour.From(s.flameColour, white),
                    Settles = s.settles
                };
                species[sp.Id] = sp;
            }

            foreach (var s in json.substances ?? new SubstanceJson[0])
            {
                var sub = new Substance { Id = s.id, Name = s.name, Formula = s.formula, Components = s.components ?? new SubstanceComponent[0] };
                foreach (var c in sub.Components) GetSpecies(c.species); // validate early
                substances[sub.Id] = sub;
            }

            foreach (var ind in json.indicators ?? new IndicatorJson[0])
            {
                var sp = GetSpecies(ind.species);
                int n = ind.stops?.Length ?? 0;
                if (n == 0) throw new Exception($"Indicator '{ind.species}' has no colour stops");
                var indicator = new Indicator { Strength = ind.strength, StopPH = new float[n], StopColour = new ChemColour[n] };
                for (int i = 0; i < n; i++)
                {
                    indicator.StopPH[i] = ind.stops[i].pH;
                    indicator.StopColour[i] = ChemColour.From(ind.stops[i].colour, white);
                }
                sp.Indicator = indicator;
            }

            foreach (var r in json.precipitations ?? new PrecipitationRule[0])
            {
                GetSpecies(r.cation); GetSpecies(r.product);
                if (r.anion != "OH-") GetSpecies(r.anion);
                if (r.a <= 0) r.a = 1;
                if (r.b <= 0) r.b = 1;
                Precipitations.Add(r);
            }

            foreach (var r in json.metalAcid ?? new MetalAcidRule[0])
            {
                GetSpecies(r.metal); GetSpecies(r.ion);
                if (r.refMoles <= 0) r.refMoles = 0.001;
                MetalAcid.Add(r);
            }
        }

        static SpeciesKind ParseKind(string kind, string id)
        {
            switch ((kind ?? "").ToLowerInvariant())
            {
                case "ion": return SpeciesKind.Ion;
                case "weakacid": return SpeciesKind.WeakAcid;
                case "weakbase": return SpeciesKind.WeakBase;
                case "indicator": return SpeciesKind.Indicator;
                case "solid": return SpeciesKind.Solid;
                case "metal": return SpeciesKind.Metal;
                case "neutral": case "": return SpeciesKind.Neutral;
                default: throw new Exception($"Unknown species kind '{kind}' for '{id}'");
            }
        }

        public Species GetSpecies(string id)
        {
            if (id != null && species.TryGetValue(id, out var s)) return s;
            throw new KeyNotFoundException($"ChemBench: unknown species '{id}'. Add it to chemdata.json.");
        }

        public bool TryGetSpecies(string id, out Species s) => species.TryGetValue(id ?? "", out s);

        public Substance GetSubstance(string id)
        {
            if (id != null && substances.TryGetValue(id, out var s)) return s;
            throw new KeyNotFoundException($"ChemBench: unknown substance '{id}'. Add it to chemdata.json.");
        }
    }
}
