using System;
using System.Collections.Generic;
using ChemBench.Chemistry;
using UnityEngine;

namespace ChemBench
{
    /// <summary>One step of an experiment flow.</summary>
    public class ExperimentStep
    {
        public string Title;
        public string Guided;                 // full instruction (guided mode)
        public string Challenge;              // goal only (challenge mode); falls back to Title
        public Func<bool> IsDone;
        public Func<Vector3?> ArrowTarget;    // world point the arrow hovers over (guided mode)
        public Func<Vector3?> SpotTarget;     // bench spot to highlight (guided mode)
        public Func<string> Hint;             // extra live hint (guided mode), may return null
        public Action OnEnter;
    }

    /// <summary>
    /// Base for an experiment. The experiment is a GameObject under the bench whose children are its equipment.
    /// Starting it shows that object, puts every child back where it started (ResetToStart) and refills it
    /// (IResettable), then runs the steps. Guided mode adds arrows and hints; challenge mode shows only the goal.
    /// </summary>
    public abstract class Experiment : MonoBehaviour
    {
        [Header("Menu")]
        public string title = "Experiment";
        [TextArea(2, 4)] public string description = "";
        public string difficulty = "Easy";

        protected ChemBenchApp App;
        protected BenchRoot Bench;
        protected ChemDatabase Db;
        protected GuideArrow Guide;
        protected InstructionPanel Board;
        protected LabUI UI;
        protected readonly List<ExperimentStep> Steps = new List<ExperimentStep>();

        public bool Guided { get; private set; }
        public int StepIndex { get; private set; } = -1;
        public bool Finished => StepIndex >= Steps.Count;
        public float ElapsedSeconds { get; private set; }

        bool running;

        public void Begin(ChemBenchApp app, bool guided)
        {
            App = app;
            Bench = app.Bench;
            Db = app.Db;
            Guide = app.guide;
            Board = app.board;
            UI = app.ui;
            Guided = guided;

            gameObject.SetActive(true);
            ResetAll();
            Steps.Clear();
            StepIndex = -1;
            ElapsedSeconds = 0;
            running = true;
            OnBegin();
            Advance();
        }

        public void End()
        {
            running = false;
            if (Guide != null) Guide.Hide();
            if (UI != null) UI.HideExperimentPanels();
            gameObject.SetActive(false);
        }

        /// <summary>Put all equipment back and refill it.</summary>
        protected void ResetAll()
        {
            foreach (var r in GetComponentsInChildren<ResetToStart>(true)) r.Restore();
            foreach (var r in GetComponentsInChildren<IResettable>(true)) r.ResetForExperiment();
        }

        /// <summary>Randomise unknowns, subscribe to events and fill Steps.</summary>
        protected abstract void OnBegin();

        /// <summary>Called once the last step is complete.</summary>
        protected abstract void OnFinished();

        protected void Advance()
        {
            StepIndex++;
            if (Finished)
            {
                Guide.Hide();
                OnFinished();
                return;
            }
            Steps[StepIndex].OnEnter?.Invoke();
            RefreshBoard(null);
        }

        void RefreshBoard(string hint)
        {
            var s = Steps[StepIndex];
            string heading = $"{title}  -  step {StepIndex + 1}/{Steps.Count}";
            string text = Guided ? s.Guided : (s.Challenge ?? s.Title);
            if (!Guided) heading += $"   {ElapsedSeconds:0}s";
            if (!string.IsNullOrEmpty(hint)) text += "\n\n" + hint;
            Board.Set(heading, text);
        }

        protected virtual void Update()
        {
            if (!running || Steps.Count == 0 || Finished) return;
            ElapsedSeconds += Time.deltaTime;
            var s = Steps[StepIndex];
            if (s.IsDone != null && s.IsDone()) { Advance(); return; }

            if (Guided)
            {
                Guide.PointAt(s.ArrowTarget?.Invoke());
                Guide.MarkSpot(s.SpotTarget?.Invoke());
            }
            else Guide.Hide();

            if (Time.frameCount % 15 == 0) RefreshBoard(Guided ? s.Hint?.Invoke() : null);
        }


        protected static bool IsHeld(Component c)
        {
            var g = c != null ? c.GetComponent<Grabbable>() : null;
            return g != null && g.IsHeld;
        }

        /// <summary>A point just above a vessel, for the guide arrow.</summary>
        protected static Vector3 Above(Vessel v) => v.MouthWorld + Vector3.up * 0.04f * ChemBenchApp.S;

        protected static Vector3 Above(Component c, float height) => c.transform.position + Vector3.up * height * ChemBenchApp.S;

        /// <summary>Show the on-screen answer panel; onCheck receives the chosen option for each unknown.</summary>
        protected void AskAnswers(string heading, string[] unknowns, string[] options, Action<int[]> onCheck)
        {
            if (UI != null && UI.answers != null) UI.answers.Show(heading, unknowns, options, onCheck);
        }

        /// <summary>Results on the board in the scene and in the on-screen result panel.</summary>
        protected void ShowResults(string boardText, string screenText)
        {
            Board.Set("Results", boardText);
            if (UI != null) UI.ShowResult(screenText);
        }

        protected static void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        protected static int[] ShuffledIndices(int n)
        {
            var l = new List<int>();
            for (int i = 0; i < n; i++) l.Add(i);
            Shuffle(l);
            return l.ToArray();
        }

        protected static string Score(int[] choices, int[] answers, string[] names, string[] options, out int right)
        {
            right = 0;
            var lines = new List<string>();
            for (int i = 0; i < choices.Length; i++)
            {
                bool ok = choices[i] == answers[i];
                if (ok) right++;
                lines.Add($"{names[i]}: {(ok ? "correct" : "wrong")} - it was {options[answers[i]]}");
            }
            return string.Join("\n", lines);
        }
    }
}
