using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChemBench
{
    /// <summary>
    /// "Which is which?" panel. Each row is a label and a button; tapping the button cycles through the options.
    /// Wire each row's Button OnClick to CycleRow(row number) and the Check button to Check() in the Inspector.
    /// </summary>
    public class AnswerPanel : MonoBehaviour
    {
        [Serializable]
        public class Row
        {
            public GameObject root;
            public TMP_Text label;
            public TMP_Text value;
        }

        public TMP_Text heading;
        public Row[] rows;
        public Button checkButton;
        public TMP_Text checkText;

        string[] options;
        int[] choices;
        Action<int[]> onCheck;

        public void Show(string title, string[] unknowns, string[] answerOptions, Action<int[]> onChecked)
        {
            options = answerOptions;
            onCheck = onChecked;
            choices = new int[unknowns.Length];
            for (int i = 0; i < choices.Length; i++) choices[i] = -1;
            if (heading != null) heading.text = title;
            for (int i = 0; i < rows.Length; i++)
            {
                bool used = i < unknowns.Length;
                rows[i].root.SetActive(used);
                if (used) rows[i].label.text = unknowns[i];
            }
            gameObject.SetActive(true);
            Refresh();
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>Button OnClick: next option for this row (0 = first row).</summary>
        public void CycleRow(int row)
        {
            if (choices == null || row >= choices.Length) return;
            choices[row] = (choices[row] + 1) % options.Length;
            Refresh();
        }

        /// <summary>Button OnClick: check the answers.</summary>
        public void Check()
        {
            if (choices == null || !AllAnswered()) return;
            var result = (int[])choices.Clone();
            Hide();
            onCheck?.Invoke(result);
        }

        bool AllAnswered()
        {
            foreach (var c in choices) if (c < 0) return false;
            return true;
        }

        void Refresh()
        {
            for (int i = 0; i < choices.Length && i < rows.Length; i++)
                rows[i].value.text = choices[i] < 0 ? "tap to choose" : options[choices[i]];
            bool all = AllAnswered();
            if (checkButton != null) checkButton.interactable = all;
            if (checkText != null) checkText.text = all ? "Check my answers" : "Answer all to check";
        }
    }
}
