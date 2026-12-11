// ChemBench AR - the contents of one container, and the chemistry that happens in it.
//
// Model (aqueous, 1 g/mL, Kw constant):
//  * Strong acids/bases are stored as their spectator ions only (HCl -> Cl-, NaOH -> Na+).
//    H+ and OH- are never stored: pH comes from the charge balance
//        [H+] - Kw/[H+] + sum(z*c spectators) - sum(weak acid A-) + sum(weak base BH+) = 0
//    solved by bisection. This handles strong/weak acids and bases and any mixture of them.
//  * Precipitation: for each rule, the amount of solid is solved so the ion product equals Ksp
//    (solids redissolve if conditions change). Hydroxide precipitates use [OH-] from pH.
//  * Heat: neutralisation heat from the moles of water formed; mixing averages temperatures.
//  * Kinetics: metal + acid reactions advance in Step(dt), releasing gas and heat.
using System;
using System.Collections.Generic;

namespace ChemBench.Chemistry
{
    public sealed class Mixture
    {
        const double Tiny = 1e-15;

        readonly ChemDatabase db;
        readonly Dictionary<string, double> moles = new Dictionary<string, double>();
        readonly List<string> keyScratch = new List<string>();

        double cachedPH = 7.0;
        bool phDirty = true;

        public double VolumeL { get; private set; }
        public double TemperatureC { get; set; } = ChemDatabase.RoomTemperatureC;
        public double GasRateMolPerSec { get; private set; }
        public double TotalGasMol { get; private set; }

        public Mixture(ChemDatabase db) { this.db = db ?? throw new ArgumentNullException(nameof(db)); }

        public ChemDatabase Database => db;
        public double VolumeMl => VolumeL * 1000.0;
        public bool IsEmpty => VolumeL < 1e-9;
        public IReadOnlyDictionary<string, double> Contents => moles;

        public double Moles(string id) => moles.TryGetValue(id, out var v) ? v : 0.0;
        public double Concentration(string id) => VolumeL > 1e-9 ? Moles(id) / VolumeL : 0.0;

        public double PH
        {
            get
            {
                if (phDirty) { cachedPH = SolvePH(); phDirty = false; }
                return cachedPH;
            }
        }

        public double HConcentration => Math.Pow(10, -PH);
        public double OHConcentration => ChemDatabase.Kw / HConcentration;

        // ---------------- building mixtures ----------------

        /// <summary>Add volumeL of a solution of the given substance at the given molarity.</summary>
        public double AddSolution(string substanceId, double molarity, double volumeL, double temperatureC = ChemDatabase.RoomTemperatureC)
        {
            var part = new Mixture(db) { VolumeL = volumeL, TemperatureC = temperatureC };
            var sub = db.GetSubstance(substanceId);
            foreach (var c in sub.Components) part.AddRaw(c.species, c.n * molarity * volumeL);
            return Merge(part);
        }

        /// <summary>Add a solid (e.g. magnesium ribbon) without changing the volume.</summary>
        public void AddSolid(string speciesId, double mol)
        {
            AddRaw(speciesId, mol);
            Equilibrate();
        }

        public void Clear()
        {
            moles.Clear();
            VolumeL = 0;
            TemperatureC = ChemDatabase.RoomTemperatureC;
            phDirty = true;
        }

        public Mixture Clone()
        {
            var m = new Mixture(db) { VolumeL = VolumeL, TemperatureC = TemperatureC, cachedPH = cachedPH, phDirty = phDirty };
            foreach (var kv in moles) m.moles[kv.Key] = kv.Value;
            return m;
        }

        /// <summary>Remove volumeL of liquid (with everything dissolved or suspended in it). Settling solids stay.</summary>
        public Mixture TakeVolume(double volumeL)
        {
            var part = new Mixture(db) { TemperatureC = TemperatureC };
            if (IsEmpty || volumeL <= 0) return part;

            double f = Math.Min(1.0, volumeL / VolumeL);
            part.VolumeL = VolumeL * f;
            VolumeL -= part.VolumeL;
            if (VolumeL < 1e-9) { VolumeL = 0; f = 1.0; }

            keyScratch.Clear();
            keyScratch.AddRange(moles.Keys);
            foreach (var k in keyScratch)
            {
                if (db.GetSpecies(k).Settles) continue;
                double taken = moles[k] * f;
                if (taken <= 0) continue;
                part.moles[k] = taken;
                SetRaw(k, moles[k] - taken);
            }
            part.phDirty = true;
            part.cachedPH = cachedPH;
            phDirty = true;
            return part;
        }

        /// <summary>Pour another mixture into this one. Returns heat released (J).</summary>
        public double Merge(Mixture other)
        {
            if (other == null || (other.IsEmpty && other.moles.Count == 0)) return 0;

            // Reactive protons / hydroxide before mixing, used to count water formed.
            double rH0 = ReactiveH() + other.ReactiveH();
            double rOH0 = ReactiveOH() + other.ReactiveOH();

            double massA = VolumeMl, massB = other.VolumeMl;
            double total = massA + massB;
            double temp = total > 1e-9 ? (massA * TemperatureC + massB * other.TemperatureC) / total : TemperatureC;

            foreach (var kv in other.moles) AddRaw(kv.Key, kv.Value);
            VolumeL += other.VolumeL;
            TemperatureC = temp;
            phDirty = true;

            double water = Math.Max(0, ((rH0 - ReactiveH()) + (rOH0 - ReactiveOH())) * 0.5);
            double q = water * ChemDatabase.NeutralisationHeatJPerMol;
            AddHeat(q);

            Equilibrate();
            return q;
        }

        public void AddHeat(double joules)
        {
            double massG = VolumeMl;
            if (massG < 1e-6) return;
            TemperatureC += joules / (massG * ChemDatabase.WaterHeatCapacityJPerGK);
            if (TemperatureC > 100) TemperatureC = 100;
        }

        // ---------------- time evolution ----------------

        /// <summary>Advance kinetic reactions (metal + acid) and cooling to room temperature.</summary>
        public void Step(double dt)
        {
            GasRateMolPerSec = 0;
            if (dt <= 0) return;

            if (!IsEmpty)
            {
                foreach (var rule in db.MetalAcid)
                {
                    double nMetal = Moles(rule.metal);
                    if (nMetal <= Tiny) continue;
                    double h = HConcentration;
                    double rate = rule.rate * h * Math.Pow(nMetal / rule.refMoles, 2.0 / 3.0);
                    double available = h * VolumeL * 0.5 + WeakAcidReserve() * 0.5;
                    double dn = Math.Min(Math.Min(rate * dt, nMetal), available);
                    if (dn <= Tiny) continue;
                    SetRaw(rule.metal, nMetal - dn);
                    AddRaw(rule.ion, dn);
                    AddHeat(-rule.dH * dn);
                    GasRateMolPerSec += dn / dt;
                    TotalGasMol += dn;
                    phDirty = true;
                }
                if (GasRateMolPerSec > 0) Equilibrate();
            }

            // Newton cooling towards room temperature (tau ~ 150 s).
            TemperatureC += (ChemDatabase.RoomTemperatureC - TemperatureC) * (1 - Math.Exp(-dt / 150.0));
        }

        // ---------------- appearance ----------------

        public struct Appearance
        {
            public ChemColour Liquid;     // rgba of the solution
            public ChemColour CloudColour;
            public float Cloudiness;      // 0..1, suspended precipitate
            public float Bubbling;        // 0..1, gas evolution
        }

        public Appearance GetAppearance()
        {
            var col = new ChemColour(0.78f, 0.9f, 1.0f, 0.32f); // water: visible but clearly 'colourless'
            float cloud = 0f;
            var cloudCol = new ChemColour(1, 1, 1, 1);
            if (IsEmpty) return new Appearance { Liquid = col, CloudColour = cloudCol };

            double pH = PH;
            float cloudWeightSum = 0f;
            foreach (var kv in moles)
            {
                var sp = db.GetSpecies(kv.Key);
                float c = (float)(kv.Value / VolumeL);
                switch (sp.Kind)
                {
                    case SpeciesKind.Ion:
                        if (!sp.HasColour) break;
                        {
                            // Beer-Lambert style: colour deepens with concentration but never saturates abruptly,
                            // so 0.125 / 0.25 / 0.5 / 1.0 M look visibly different.
                            float w = 1f - (float)Math.Exp(-c * sp.ColourStrength);
                            col = TintTowards(col, sp.Colour, w);
                        }
                        break;
                    case SpeciesKind.Indicator:
                        if (sp.Indicator == null) break;
                        {
                            var ic = sp.Indicator.ColourAt(pH);
                            float w = Clamp01(c * sp.Indicator.Strength) * ic.a;
                            col = TintTowards(col, new ChemColour(ic.r, ic.g, ic.b, Math.Max(ic.a, col.a)), w);
                        }
                        break;
                    case SpeciesKind.Solid:
                        {
                            float w = c * 60f;
                            if (w <= 0) break;
                            cloudCol = ChemColour.Lerp(cloudCol, sp.Colour, cloudWeightSum <= 0 ? 1f : w / (cloudWeightSum + w));
                            cloudWeightSum += w;
                        }
                        break;
                }
            }
            cloud = Clamp01(cloudWeightSum);
            float bubbling = Clamp01((float)Math.Sqrt(GasRateMolPerSec * 4000.0));
            return new Appearance { Liquid = col, CloudColour = cloudCol, Cloudiness = cloud, Bubbling = bubbling };
        }

        /// <summary>
        /// What a student would see, in words (no names that give the answer away):
        /// e.g. "blue solution, pale blue precipitate, fizzing".
        /// </summary>
        public string Describe()
        {
            if (IsEmpty) return "empty";
            var parts = new List<string>();
            string solution = null;
            double best = 0;
            foreach (var kv in moles)
            {
                var sp = db.GetSpecies(kv.Key);
                if (sp.Kind == SpeciesKind.Ion && sp.HasColour && !string.IsNullOrEmpty(sp.ColourName))
                {
                    double w = 1 - Math.Exp(-kv.Value / VolumeL * sp.ColourStrength);
                    if (w > 0.15 && w > best) { best = w; solution = sp.ColourName; }
                }
            }
            parts.Add(solution != null ? solution + " solution" : "colourless solution");
            var seen = new HashSet<string>();
            foreach (var kv in moles)
            {
                var sp = db.GetSpecies(kv.Key);
                if (sp.Kind != SpeciesKind.Solid || kv.Value / VolumeL < 0.002) continue;
                string word = string.IsNullOrEmpty(sp.ColourName) ? "a" : sp.ColourName;
                if (seen.Add(word)) parts.Add(word + " precipitate");
            }
            if (GasRateMolPerSec > 1e-6) parts.Add("fizzing");
            return string.Join(", ", parts);
        }

        /// <summary>Colour this mixture gives a flame (dominant flame-coloured cation, sodium masks others).</summary>
        public bool TryGetFlameColour(out ChemColour colour)
        {
            colour = default;
            double best = 0;
            bool found = false;
            foreach (var kv in moles)
            {
                var sp = db.GetSpecies(kv.Key);
                if (!sp.HasFlame || kv.Value <= best) continue;
                best = kv.Value; colour = sp.Flame; found = true;
            }
            return found;
        }

        static ChemColour TintTowards(ChemColour baseCol, ChemColour tint, float w)
        {
            var rgb = ChemColour.Lerp(baseCol, tint, w);
            rgb.a = Math.Max(baseCol.a, tint.a * w + baseCol.a * (1 - w));
            return rgb;
        }

        static float Clamp01(float v) => v < 0 ? 0 : (v > 1 ? 1 : v);

        // ---------------- internals: pH ----------------

        double SolvePH()
        {
            if (IsEmpty) return 7.0;

            double spectator = 0;
            // Cache weak species to avoid dictionary walks inside the bisection loop.
            int nWeak = 0;
            foreach (var kv in moles)
            {
                var sp = db.GetSpecies(kv.Key);
                if (sp.Kind == SpeciesKind.Ion) spectator += sp.Charge * kv.Value / VolumeL;
                else if (sp.Kind == SpeciesKind.WeakAcid || sp.Kind == SpeciesKind.WeakBase) nWeak++;
            }
            var wc = new double[nWeak];
            var wk = new double[nWeak];
            var isAcid = new bool[nWeak];
            int i = 0;
            foreach (var kv in moles)
            {
                var sp = db.GetSpecies(kv.Key);
                if (sp.Kind != SpeciesKind.WeakAcid && sp.Kind != SpeciesKind.WeakBase) continue;
                wc[i] = kv.Value / VolumeL; wk[i] = sp.Ka; isAcid[i] = sp.Kind == SpeciesKind.WeakAcid; i++;
            }

            double lo = -1.5, hi = 15.5;
            for (int it = 0; it < 70; it++)
            {
                double mid = 0.5 * (lo + hi);
                double h = Math.Pow(10, -mid);
                double g = h - ChemDatabase.Kw / h + spectator;
                for (int j = 0; j < nWeak; j++)
                    g += isAcid[j] ? -wc[j] * wk[j] / (wk[j] + h) : wc[j] * h / (h + wk[j]);
                // g decreases as pH rises: positive g means [H+] is still too high.
                if (g > 0) lo = mid; else hi = mid;
            }
            return 0.5 * (lo + hi);
        }

        /// <summary>Free H+ plus protons still bound to weak acids (moles).</summary>
        double ReactiveH()
        {
            if (IsEmpty) return 0;
            double h = HConcentration;
            double r = h * VolumeL;
            foreach (var kv in moles)
            {
                var sp = db.GetSpecies(kv.Key);
                if (sp.Kind == SpeciesKind.WeakAcid) r += kv.Value * h / (sp.Ka + h);
            }
            return r;
        }

        /// <summary>Free OH- plus unprotonated weak base (moles).</summary>
        double ReactiveOH()
        {
            if (IsEmpty) return 0;
            double h = HConcentration;
            double r = ChemDatabase.Kw / h * VolumeL;
            foreach (var kv in moles)
            {
                var sp = db.GetSpecies(kv.Key);
                if (sp.Kind == SpeciesKind.WeakBase) r += kv.Value * sp.Ka / (sp.Ka + h);
            }
            return r;
        }

        double WeakAcidReserve()
        {
            double r = 0;
            foreach (var kv in moles)
                if (db.GetSpecies(kv.Key).Kind == SpeciesKind.WeakAcid) r += kv.Value;
            return r;
        }

        // ---------------- internals: precipitation ----------------

        void Equilibrate()
        {
            if (db.Precipitations.Count == 0) return;
            for (int pass = 0; pass < 3; pass++)
            {
                bool changed = false;
                foreach (var rule in db.Precipitations) changed |= SolvePrecipitation(rule);
                if (!changed) break;
            }
        }

        bool SolvePrecipitation(PrecipitationRule r)
        {
            bool implicitOH = r.anion == "OH-";
            double nCat = Moles(r.cation);
            double nAn = implicitOH ? 0 : Moles(r.anion);
            double nSolid = Moles(r.product);
            if (IsEmpty) return false;
            if (nSolid <= Tiny && (nCat <= Tiny || (!implicitOH && nAn <= Tiny))) return false;

            double xMin = -nSolid;
            double xMax = nCat / r.a;
            if (!implicitOH) xMax = Math.Min(xMax, nAn / r.b);
            double logKsp = Math.Log10(r.ksp);

            // f(x) = log Q - log Ksp after precipitating x mol of solid; decreasing in x.
            double F(double x)
            {
                SetRaw(r.cation, nCat - r.a * x);
                if (!implicitOH) SetRaw(r.anion, nAn - r.b * x);
                phDirty = true;
                double cCat = Math.Max(Moles(r.cation) / VolumeL, 1e-30);
                double cAn = implicitOH ? OHConcentration : Math.Max(Moles(r.anion) / VolumeL, 1e-30);
                return r.a * Math.Log10(cCat) + r.b * Math.Log10(Math.Max(cAn, 1e-30)) - logKsp;
            }

            double x;
            if (F(xMin) <= 0) x = xMin;            // everything dissolves
            else
            {
                double lo = xMin, hi = xMax;
                for (int it = 0; it < 60; it++)
                {
                    double mid = 0.5 * (lo + hi);
                    if (F(mid) > 0) lo = mid; else hi = mid;
                }
                x = lo;
            }

            SetRaw(r.cation, nCat - r.a * x);
            if (!implicitOH) SetRaw(r.anion, nAn - r.b * x);
            SetRaw(r.product, nSolid + x);
            phDirty = true;
            return Math.Abs(x) > 1e-12;
        }

        // ---------------- internals: storage ----------------

        void AddRaw(string id, double mol)
        {
            db.GetSpecies(id); // validates
            SetRaw(id, Moles(id) + mol);
        }

        void SetRaw(string id, double mol)
        {
            if (mol <= Tiny) moles.Remove(id);
            else moles[id] = mol;
            phDirty = true;
        }
    }
}
