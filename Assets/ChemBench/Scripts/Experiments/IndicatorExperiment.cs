using UnityEngine;

namespace ChemBench
{
    /// <summary>
    /// Acid or alkali? Five unknown solutions; add universal indicator, compare with the colour chart on the bench
    /// and classify each from strong acid to strong alkali. pH values come from the engine.
    /// </summary>
    public class IndicatorExperiment : Experiment
    {
        [Header("Equipment (children of this object)")]
        public Vessel[] tubes = new Vessel[5];
        public Vessel indicatorBottle;

        [Header("Unknowns (shuffled into the tubes each time)")]
        public string[] substances = { "HCl", "CH3COOH", "NaCl", "NH3", "NaOH" };
        public string[] answerNames = { "Strong acid (pH 1)", "Weak acid (pH 3)", "Neutral (pH 7)", "Weak alkali (pH 11)", "Strong alkali (pH 13)" };
        public float molarity = 0.1f;
        public float volumeMl = 5f;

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
                tubes[i].Empty();
                tubes[i].Fill(substances[answer[i]], molarity, volumeMl);
            }
            checkedAnswers = false;
            resultText = null;

            if (!Guided)
            {
                Steps.Add(new ExperimentStep
                {
                    Title = "Classify the solutions",
                    Challenge = "Use universal indicator to classify each solution from strong acid to strong alkali, then check.",
                    IsDone = () => checkedAnswers,
                    OnEnter = Ask,
                });
                return;
            }

            Steps.Add(new ExperimentStep
            {
                Title = "Add the indicator",
                Guided = "Tap the universal indicator bottle, move it over each test tube until the green ring shows, and tilt to add 2-3 drops. " +
                         "Do all five tubes.",
                IsDone = () => IndicatorCount() == tubes.Length && !IsHeld(indicatorBottle),
                ArrowTarget = () => Above(indicatorBottle),
                Hint = () => $"Indicator added to {IndicatorCount()}/{tubes.Length} tubes.",
            });
            Steps.Add(new ExperimentStep
            {
                Title = "Compare with the chart",
                Guided = "Compare each tube with the colour chart on the bench (red = pH 1, green = pH 7, purple = pH 13). " +
                         "Choose a category for each tube in the panel at the bottom, then check.",
                IsDone = () => checkedAnswers,
                OnEnter = Ask,
            });
        }

        void Ask() => AskAnswers("Classify each solution", TubeNames(), answerNames, r => { choices = r; checkedAnswers = true; });

        int IndicatorCount()
        {
            int n = 0;
            foreach (var t in tubes) if (t.Contents.Moles("universal") > 0) n++;
            return n;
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
            ShowResults($"{right} out of {tubes.Length} correct. Weak acids and alkalis only partly ionise, so their pH is closer to 7 at the same concentration.", resultText);
            Debug.Log($"[ChemBench] Indicator result: guided={Guided} correct={right}/{tubes.Length} time={ElapsedSeconds:0.0}s");
        }
    }
}
