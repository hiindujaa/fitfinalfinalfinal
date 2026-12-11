using System.Collections.Generic;
using UnityEngine;

namespace ChemBench
{
    /// <summary>
    /// Neutralisation is exothermic: add NaOH from a burette to HCl in an insulated cup and watch the temperature climb
    /// to a maximum at the neutral point, while universal indicator goes red -> green -> purple. Plotted live.
    /// </summary>
    public class NeutralisationHeatExperiment : Experiment
    {
        [Header("Equipment (children of this object)")]
        public Vessel cup;
        public Burette burette;
        public PHGraph temperatureGraph;

        [Header("Question")]
        public string[] options = { "15 mL", "20 mL", "25 mL", "30 mL", "35 mL" };
        public int correctOption = 2;

        readonly List<Vector2> curve = new List<Vector2>();
        int[] choices = { -1 };
        bool checkedAnswers, asked;
        float lastLogged;
        string resultText;

        protected override void OnBegin()
        {
            curve.Clear();
            choices = new[] { -1 };
            checkedAnswers = false;
            asked = false;
            lastLogged = -1;
            resultText = null;
            if (temperatureGraph != null) { temperatureGraph.gameObject.SetActive(true); temperatureGraph.SetData(curve, 0f, 40f); }

            if (!Guided)
            {
                Steps.Add(new ExperimentStep
                {
                    Title = "Find the neutral point",
                    Challenge = "Add the alkali in small portions. At what volume is the temperature highest? Answer at the bottom.",
                    IsDone = () => checkedAnswers,
                });
                return;
            }

            Steps.Add(new ExperimentStep
            {
                Title = "Add alkali in portions",
                Guided = "Drag the blue burette tap to add about 5 mL at a time, then close it and watch the thermometer. " +
                         "The indicator shows how far you are: red = acid, green = neutral, purple = alkali.",
                IsDone = () => burette.DeliveredMl > 35f,
                ArrowTarget = () => burette.tap.transform.position + Vector3.up * 0.02f * ChemBenchApp.S,
                Hint = () => $"Added {burette.DeliveredMl:0.0} mL. Temperature {cup.Contents.TemperatureC:0.0} °C. Keep going past 30 mL.",
            });
            Steps.Add(new ExperimentStep
            {
                Title = "Read the graph",
                Guided = "Look at the temperature graph. The temperature rises while acid is being neutralised and falls once there is no acid left. " +
                         "At what volume was it highest? Answer at the bottom.",
                IsDone = () => checkedAnswers,
                OnEnter = Ask,
            });
        }

        protected override void Update()
        {
            base.Update();
            if (burette == null || cup.Contents == null || temperatureGraph == null) return;
            // Challenge mode: ask once enough alkali has gone in.
            if (!Guided && !asked && !Finished && burette.DeliveredMl >= 20f) Ask();
            float v = burette.DeliveredMl;
            if (v - lastLogged >= 0.5f)
            {
                lastLogged = v;
                curve.Add(new Vector2(v, (float)cup.Contents.TemperatureC));
                temperatureGraph.SetData(curve, 0f, 40f);
            }
        }

        void Ask()
        {
            asked = true;
            AskAnswers("Highest temperature at:", new[] { "Volume" }, options, r => { choices = r; checkedAnswers = true; });
        }

        protected override void OnFinished()
        {
            bool right = choices[0] == correctOption;
            float peakV = 0, peakT = 0;
            foreach (var p in curve) if (p.y > peakT) { peakT = p.y; peakV = p.x; }
            resultText = (right ? "Correct! " : $"Not quite: it was {options[correctOption]}. ") +
                         $"Your data peaked at {peakT:0.0} °C after {peakV:0} mL. That is where the alkali exactly neutralises the acid; " +
                         "after that, cold alkali only dilutes and cools the mixture.";
            ShowResults(resultText, resultText);
            Debug.Log($"[ChemBench] Neutralisation heat result: guided={Guided} correct={right} peak={peakT:0.0}C at {peakV:0.0}mL");
        }
    }
}
