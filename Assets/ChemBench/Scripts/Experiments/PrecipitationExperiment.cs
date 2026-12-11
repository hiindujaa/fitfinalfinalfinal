using System.Collections.Generic;
using UnityEngine;

namespace ChemBench
{
    /// <summary>
    /// Mystery solutions: four test tubes hold copper(II), iron(III), silver and barium salts in a random order.
    /// Students add drops of sodium hydroxide, sodium chloride and sodium sulfate, watch the precipitates,
    /// and identify each metal ion. Every colour comes from the engine's solubility rules.
    /// </summary>
    public class PrecipitationExperiment : Experiment
    {
        [Header("Equipment (children of this object)")]
        public Vessel[] tubes = new Vessel[4];
        public Vessel naohBottle;
        public Vessel chlorideBottle;
        public Vessel sulfateBottle;

        [Header("Unknowns (shuffled into the tubes each time)")]
        public string[] salts = { "CuSO4", "FeCl3", "AgNO3", "BaCl2" };
        public string[] answerNames = { "Copper(II), Cu2+", "Iron(III), Fe3+", "Silver, Ag+", "Barium, Ba2+" };
        public float tubeMolarity = 0.1f;
        public float tubeVolumeMl = 5f;

        int[] answer;
        int[] choices;
        bool checkedAnswers;
        string resultText;

        protected override void OnBegin()
        {
            answer = ShuffledIndices(tubes.Length);
            choices = new int[tubes.Length];
            for (int i = 0; i < choices.Length; i++) choices[i] = -1;
            for (int i = 0; i < tubes.Length; i++)
            {
                string salt = salts[answer[i]];
                tubes[i].Empty();
                tubes[i].Fill(salt, tubeMolarity, tubeVolumeMl);
                // Iron(III) stock is kept slightly acidic, as in real labs, so it doesn't hydrolyse and go cloudy on its own.
                if (salt == "FeCl3") tubes[i].Fill("HCl", 1.0, 0.25f);
            }
            checkedAnswers = false;
            resultText = null;

            if (!Guided)
            {
                Steps.Add(new ExperimentStep
                {
                    Title = "Identify the ions",
                    Challenge = "Use the three reagents to identify the metal ion in each tube, then check your answers.",
                    IsDone = () => checkedAnswers,
                    OnEnter = Ask,
                });
                return;
            }

            Steps.Add(new ExperimentStep
            {
                Title = "Hydroxide test",
                Guided = "Tap the NaOH bottle, move it over a test tube until the green ring shows, and tilt to add a few drops. " +
                         "Do this for all four tubes. Watch for coloured precipitates (solids that cloud the liquid).",
                IsDone = () => AllTubesHave("Na+") && !IsHeld(naohBottle),
                ArrowTarget = () => Above(naohBottle),
                Hint = Observations,
            });
            Steps.Add(new ExperimentStep
            {
                Title = "Chloride and sulfate tests",
                Guided = "Now test the tubes with NaCl (chloride) and Na2SO4 (sulfate). " +
                         "A white precipitate with chloride means silver; a white precipitate with sulfate means barium.",
                IsDone = () => ReagentAdded("Cl-") && ReagentAdded("SO4 2-") && !IsHeld(chlorideBottle) && !IsHeld(sulfateBottle),
                ArrowTarget = () => ReagentAdded("Cl-") ? Above(sulfateBottle) : Above(chlorideBottle),
                Hint = Observations,
            });
            Steps.Add(new ExperimentStep
            {
                Title = "Identify the ions",
                Guided = "Use the panel at the bottom of the screen to say which metal ion is in each tube, then check.\n" +
                         "Pale blue precipitate with NaOH = copper(II). Rusty-brown with NaOH = iron(III). " +
                         "Dark brown with NaOH and white with chloride = silver. No change with NaOH but white with sulfate = barium.",
                IsDone = () => checkedAnswers,
                Hint = Observations,
                OnEnter = Ask,
            });
        }

        void Ask() => AskAnswers("Which metal ion is in each tube?", TubeNames(), answerNames, r => { choices = r; checkedAnswers = true; });

        bool AllTubesHave(string species)
        {
            foreach (var t in tubes) if (t.Contents.Moles(species) <= 0) return false;
            return true;
        }

        /// <summary>True once the reagent ion has been added to a tube that didn't start with it.</summary>
        bool ReagentAdded(string species)
        {
            for (int i = 0; i < tubes.Length; i++)
            {
                string salt = salts[answer[i]];
                bool startedWithIt = (species == "Cl-" && (salt == "FeCl3" || salt == "BaCl2")) || (species == "SO4 2-" && salt == "CuSO4");
                if (startedWithIt) continue;
                var c = tubes[i].Contents;
                if (c.Moles(species) > 0) return true;
                if (species == "Cl-" && c.Moles("AgCl(s)") > 0) return true;
                if (species == "SO4 2-" && c.Moles("BaSO4(s)") > 0) return true;
            }
            return false;
        }

        string Observations()
        {
            var lines = new List<string>();
            foreach (var t in tubes) lines.Add($"{t.displayName}: {t.Contents.Describe()}");
            return "What you see:\n" + string.Join("\n", lines);
        }

        string[] TubeNames()
        {
            var n = new string[tubes.Length];
            for (int i = 0; i < n.Length; i++) n[i] = "Tube " + tubes[i].displayName;
            return n;
        }

        protected override void OnFinished()
        {
            string lines = Score(choices, answer, TubeNames(), answerNames, out int right);
            resultText = $"{right}/{tubes.Length} correct   Time: {ElapsedSeconds:0}s\n" + lines;
            ShowResults($"{right} out of {tubes.Length} correct.\n" + Observations(), resultText);
            Debug.Log($"[ChemBench] Precipitation result: guided={Guided} correct={right}/{tubes.Length} time={ElapsedSeconds:0.0}s");
        }
    }
}
