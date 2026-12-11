using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChemBench
{
    /// <summary>
    /// Shows and hides the screen panels (built by hand in the Canvas). Buttons call ChemBenchApp methods through
    /// their OnClick lists in the Inspector; this script only switches panels and sets texts.
    /// </summary>
    public class LabUI : MonoBehaviour
    {
        [Header("Panels")]
        public GameObject startingPanel;
        public GameObject placingPanel;
        public TMP_Text placingText;
        public GameObject menuPanel;
        public TMP_Text modeText;
        public GameObject backButton;
        public GameObject topBar;
        public GameObject desktopHelp;
        public AnswerPanel answers;
        public GameObject resultPanel;
        public TMP_Text resultText;

        [Header("Top bar")]
        public TMP_Text sizeText;
        public GameObject moveBenchButton;
        public GameObject occlusionButton;
        public TMP_Text occlusionText;

        [Header("Messages")]
        public GameObject toastPanel;
        public TMP_Text toastText;
        public Image toastBackground;
        public float toastSeconds = 4.5f;

        float toastUntil;

        void Update()
        {
            if (toastPanel != null && toastPanel.activeSelf && Time.time > toastUntil) toastPanel.SetActive(false);
        }

        /// <summary>Called by ChemBenchApp every frame to show the right panels.</summary>
        public void Refresh(ChemBenchApp app)
        {
            var phase = app.CurrentPhase;
            bool running = phase == ChemBenchApp.Phase.Running;
            bool menu = running && app.MenuOpen;

            SetActive(startingPanel, phase == ChemBenchApp.Phase.Starting);
            SetActive(placingPanel, phase == ChemBenchApp.Phase.Placing);
            SetActive(menuPanel, menu);
            SetActive(topBar, running && !menu);
            SetActive(desktopHelp, running && !menu && app.DesktopMode);
            SetActive(moveBenchButton, !app.DesktopMode);
            SetActive(occlusionButton, !app.DesktopMode && app.occlusion != null);
            SetActive(backButton, app.HasExperiment);

            if (placingText != null)
                placingText.text = app.PlacerHasTarget
                    ? "Tap to place the lab bench here."
                    : "Point your phone at a table and move it slowly from side to side to find the surface.";
            if (modeText != null) modeText.text = app.Guided ? "Mode: Guided (arrows and hints)" : "Mode: Challenge (goal and timer only)";
            if (sizeText != null) sizeText.text = $"Size {app.benchScale:0.#}x";
            if (occlusionText != null && app.occlusion != null) occlusionText.text = app.occlusion.enabled ? "Occlusion: on" : "Occlusion: off";
        }

        public void Toast(string message, Color colour)
        {
            if (toastPanel == null) return;
            toastText.text = message;
            if (toastBackground != null) toastBackground.color = new Color(colour.r, colour.g, colour.b, 0.9f);
            toastPanel.SetActive(true);
            toastUntil = Time.time + toastSeconds;
        }

        public void ShowResult(string text)
        {
            if (resultPanel == null) return;
            resultText.text = text;
            resultPanel.SetActive(true);
        }

        public void HideResult() => SetActive(resultPanel, false);

        public void HideExperimentPanels()
        {
            HideResult();
            if (answers != null) answers.Hide();
        }

        static void SetActive(GameObject go, bool on)
        {
            if (go != null && go.activeSelf != on) go.SetActive(on);
        }
    }
}
