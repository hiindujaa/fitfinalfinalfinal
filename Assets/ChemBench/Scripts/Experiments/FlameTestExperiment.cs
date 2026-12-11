using System.Collections.Generic;
using UnityEngine;

namespace ChemBench
{
    /// <summary>
    /// Flame tests: four unknown samples. Light the burner, pick up sample with the wire loop, hold it in the flame,
    /// and identify the metal from the flame colour (colours come from chemdata.json).
    /// </summary>
    public class FlameTestExperiment : Experiment
    {
        [Header("Equipment (children of this object)")]
        public BunsenBurner burner;
        public WireLoop loop;
        [Tooltip("Sample dishes; their display names are used in the answers.")]
        public Vessel[] dishes = new Vessel[4];

        [Header("Samples (shuffled into the dishes each time)")]
        public string[] salts = { "NaCl", "KCl", "LiCl", "CuSO4" };
        public string[] answerNames = { "Sodium, Na+", "Potassium, K+", "Lithium, Li+", "Copper(II), Cu2+" };
        public float sampleMolarity = 1f;
        public float sampleVolumeMl = 3f;

        int[] answer;
        int[] choices;
        readonly HashSet<string> tested = new HashSet<string>();
        bool checkedAnswers;
        string resultText;

        protected override void OnBegin()
        {
            answer = ShuffledIndices(dishes.Length);
            choices = new int[dishes.Length];
            for (int i = 0; i < choices.Length; i++) choices[i] = -1;
            for (int i = 0; i < dishes.Length; i++)
            {
                dishes[i].Empty();
                dishes[i].Fill(salts[answer[i]], sampleMolarity, sampleVolumeMl);
            }
            tested.Clear();
            checkedAnswers = false;
            resultText = null;
            loop.FlameTested -= OnTested;
            loop.FlameTested += OnTested;

            if (!Guided)
            {
                Steps.Add(new ExperimentStep
                {
                    Title = "Identify the samples",
                    Challenge = "Use the burner and wire loop to identify the metal in each sample, then check your answers.",
                    IsDone = () => checkedAnswers,
                    OnEnter = Ask,
                });
                return;
            }

            Steps.Add(new ExperimentStep
            {
                Title = "Light the burner",
                Guided = "Tap the Bunsen burner to light it. A roaring blue flame is the hottest and best for flame tests.",
                IsDone = () => burner.Lit,
                ArrowTarget = () => burner.FlamePoint + Vector3.up * 0.05f * ChemBenchApp.S,
            });
            Steps.Add(new ExperimentStep
            {
                Title = "Load the wire loop",
                Guided = "Tap the wire loop to pick it up, then move it over a sample dish until the green ring appears. " +
                         "Hold it there for a moment to pick up some of the sample.",
                IsDone = () => loop.LoadedFrom != null,
                ArrowTarget = () => Above(loop, 0.05f),
            });
            Steps.Add(new ExperimentStep
            {
                Title = "Hold it in the flame",
                Guided = "Move the loop into the flame and watch the colour. Then test the other samples the same way.",
                IsDone = () => tested.Count >= dishes.Length,
                ArrowTarget = () => burner.FlamePoint + Vector3.up * 0.06f * ChemBenchApp.S,
                Hint = () => $"Tested {tested.Count}/{dishes.Length}: {string.Join(", ", tested)}\n" +
                             "Yellow-orange = sodium. Lilac = potassium. Crimson red = lithium. Blue-green = copper.",
            });
            Steps.Add(new ExperimentStep
            {
                Title = "Identify the samples",
                Guided = "Use the panel at the bottom to choose the metal for each sample, then check.\n" +
                         "Yellow-orange = sodium. Lilac = potassium. Crimson red = lithium. Blue-green = copper.",
                IsDone = () => checkedAnswers,
                OnEnter = Ask,
            });
        }

        void OnTested(string sample) => tested.Add(sample);

        void Ask() => AskAnswers("Which metal is in each sample?", DishNames(), answerNames, r => { choices = r; checkedAnswers = true; });

        string[] DishNames()
        {
            var n = new string[dishes.Length];
            for (int i = 0; i < n.Length; i++) n[i] = dishes[i].displayName;
            return n;
        }

        protected override void OnFinished()
        {
            string lines = Score(choices, answer, DishNames(), answerNames, out int right);
            resultText = $"{right}/{dishes.Length} correct   Time: {ElapsedSeconds:0}s\n" + lines;
            ShowResults($"{right} out of {dishes.Length} correct. Remember to turn the burner off (tap it).", resultText);
            Debug.Log($"[ChemBench] Flame test result: guided={Guided} correct={right}/{dishes.Length} time={ElapsedSeconds:0.0}s");
        }
    }
}
