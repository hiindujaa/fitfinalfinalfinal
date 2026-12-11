using System.Collections;
using System.Collections.Generic;
using ChemBench.Chemistry;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ChemBench
{
    /// <summary>
    /// Runs the lab. Put it on the "ChemBench App" object together with InteractionController and BenchPlacer,
    /// and fill in the fields in the Inspector. The bench, equipment, AR managers and UI are all objects in the scene;
    /// the UI buttons call the public methods below through their OnClick lists.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class ChemBenchApp : MonoBehaviour
    {
        public enum Phase { Starting, Placing, Running }

        public static ChemBenchApp Instance { get; private set; }
        public static Camera MainCamera { get; private set; }

        /// <summary>Current bench scale; multiply world-space distances by this.</summary>
        public static float S => Instance != null && Instance.bench != null ? Instance.bench.transform.localScale.x : 1f;

        [Header("AR (components on the XR Origin and its camera)")]
        public ARSession session;
        public Camera arCamera;
        public ARRaycastManager raycaster;
        public ARPlaneManager planes;
        public ARAnchorManager anchors;
        public AROcclusionManager occlusion;

        [Header("Scene objects")]
        public BenchRoot bench;
        public GuideArrow guide;
        public InstructionPanel board;
        public LabUI ui;
        public Light sun;
        [Tooltip("Experiments in menu order. Each is an object under Lab Bench > Experiments.")]
        public List<Experiment> experiments = new List<Experiment>();

        [Header("Desktop mode (Play in the editor without AR)")]
        [Tooltip("Desk, floor etc. Switched on only in desktop mode.")]
        public GameObject desktopProps;
        public Transform desktopCameraPoint;
        public Transform desktopBenchPoint;
        [Tooltip("DesktopRig on the camera, left unticked; switched on in desktop mode.")]
        public DesktopRig desktopRig;

        [Header("Settings")]
        public string chemDataResource = "ChemBench/chemdata";
        public bool startGuided = true;
        [Tooltip("Size of the bench and everything on it. 1 = real size.")]
        public float benchScale = 1.6f;
        public float[] sizeSteps = { 1f, 1.3f, 1.6f, 2f, 2.5f };

        public ChemDatabase Db { get; private set; }
        public BenchRoot Bench => bench;
        public Phase CurrentPhase { get; private set; } = Phase.Starting;
        public bool DesktopMode { get; private set; }
        public bool Guided { get; private set; }
        public bool MenuOpen { get; private set; }
        public bool HasExperiment => current != null;
        public bool PlacerHasTarget => placer != null && placer.HasTarget;

        Experiment current;
        int currentIndex = -1;
        BenchPlacer placer;
        InteractionController interaction;

        static readonly int LightDirId = Shader.PropertyToID("_ChemLightDir");
        static readonly int LightColorId = Shader.PropertyToID("_ChemLightColor");
        static readonly int AmbientId = Shader.PropertyToID("_ChemAmbient");
        static readonly Vector3[] UpDir = { Vector3.up };
        readonly Color[] shColour = new Color[1];

        // ---------------- lifecycle ----------------

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Guided = startGuided;

            var json = Resources.Load<TextAsset>(chemDataResource);
            if (json == null) { Debug.LogError($"[ChemBench] Missing Resources/{chemDataResource}.json"); enabled = false; return; }
            Db = new ChemDatabase(JsonUtility.FromJson<ChemDatabaseJson>(json.text));

            if (bench == null) { Debug.LogError("[ChemBench] ChemBench App: drag the Lab Bench into the Bench field."); enabled = false; return; }

            MainCamera = arCamera != null ? arCamera : Camera.main;
            placer = GetComponent<BenchPlacer>();
            interaction = GetComponent<InteractionController>();

            foreach (var e in experiments) if (e != null) e.gameObject.SetActive(false);
            bench.gameObject.SetActive(false);
            if (desktopProps != null) desktopProps.SetActive(false);
            if (desktopRig != null) desktopRig.enabled = false;
            if (placer != null) { placer.Placed += OnBenchPlaced; placer.enabled = false; }
        }

        IEnumerator Start()
        {
            // No XR loader running (pressing Play in the editor) -> desktop mode.
            var xr = UnityEngine.XR.Management.XRGeneralSettings.Instance;
            if (arCamera == null || raycaster == null || xr == null || xr.Manager == null || xr.Manager.activeLoader == null)
            {
                EnterDesktopMode();
                yield break;
            }

            if (ARSession.state == ARSessionState.None || ARSession.state == ARSessionState.CheckingAvailability)
                yield return ARSession.CheckAvailability();
            float timeout = Time.realtimeSinceStartup + 5f;
            while ((ARSession.state == ARSessionState.None || ARSession.state == ARSessionState.CheckingAvailability) && Time.realtimeSinceStartup < timeout)
                yield return null;

            if (ARSession.state == ARSessionState.Unsupported || ARSession.state == ARSessionState.None) EnterDesktopMode();
            else BeginPlacing();
        }

        void Update()
        {
            if (ui != null) ui.Refresh(this);
        }

        /// <summary>Our shaders take their lighting from these values, which follow the (AR light-estimated) sun.</summary>
        void LateUpdate()
        {
            Vector3 dir = new Vector3(0.3f, 0.8f, -0.4f);
            Color col = new Color(0.9f, 0.9f, 0.88f);
            if (sun != null && sun.isActiveAndEnabled)
            {
                dir = -sun.transform.forward;
                col = sun.color * Mathf.Clamp(sun.intensity, 0.2f, 2f);
            }
            Color amb;
            if (RenderSettings.ambientMode == UnityEngine.Rendering.AmbientMode.Flat) amb = RenderSettings.ambientLight;
            else { RenderSettings.ambientProbe.Evaluate(UpDir, shColour); amb = shColour[0]; }
            amb.r = Mathf.Max(amb.r, 0.25f); amb.g = Mathf.Max(amb.g, 0.25f); amb.b = Mathf.Max(amb.b, 0.25f);
            Shader.SetGlobalVector(LightDirId, dir.normalized);
            Shader.SetGlobalVector(LightColorId, col);
            Shader.SetGlobalVector(AmbientId, amb);
        }

        // ---------------- phases ----------------

        void EnterDesktopMode()
        {
            Debug.Log("[ChemBench] Desktop mode (no AR available).");
            DesktopMode = true;
            if (placer != null) placer.enabled = false;
            if (session != null) session.enabled = false;
            if (raycaster != null) raycaster.enabled = false;
            if (planes != null) planes.enabled = false;
            if (anchors != null) anchors.enabled = false;
            if (occlusion != null) occlusion.enabled = false;

            var cam = MainCamera;
            // Stop AR from driving the camera so the desktop rig can move it.
            foreach (var b in cam.GetComponents<Behaviour>())
            {
                if (b == null) continue;
                string n = b.GetType().Name;
                if (n == "TrackedPoseDriver" || n == "ARCameraBackground" || n == "ARCameraManager") b.enabled = false;
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.32f, 0.34f, 0.38f);
            if (desktopCameraPoint != null) cam.transform.SetPositionAndRotation(desktopCameraPoint.position, desktopCameraPoint.rotation);
            if (desktopRig != null) desktopRig.enabled = true;
            if (desktopProps != null) desktopProps.SetActive(true);

            var p = desktopBenchPoint != null ? new Pose(desktopBenchPoint.position, desktopBenchPoint.rotation) : new Pose(new Vector3(0, 0.72f, 0.9f), Quaternion.identity);
            OnBenchPlaced(p);
        }

        void BeginPlacing()
        {
            CurrentPhase = Phase.Placing;
            if (interaction != null) interaction.Cancel();
            bench.gameObject.SetActive(false);
            var anchor = bench.GetComponent<ARAnchor>();
            if (anchor != null) Destroy(anchor);
            if (planes != null) { planes.enabled = true; SetPlanesVisible(true); }
            if (placer != null) placer.enabled = true;
        }

        void OnBenchPlaced(Pose pose)
        {
            bench.transform.SetPositionAndRotation(pose.position, pose.rotation);
            bench.transform.localScale = Vector3.one * benchScale;
            bench.gameObject.SetActive(true);
            if (!DesktopMode)
            {
                if (anchors != null && bench.GetComponent<ARAnchor>() == null) bench.gameObject.AddComponent<ARAnchor>();
                if (placer != null) placer.enabled = false;
                SetPlanesVisible(false);
                if (planes != null) planes.enabled = false;
            }
            CurrentPhase = Phase.Running;
            if (current == null) MenuOpen = true;
        }

        void SetPlanesVisible(bool visible)
        {
            if (planes == null) return;
            foreach (var p in planes.trackables) p.gameObject.SetActive(visible);
        }

        void StopExperiment()
        {
            if (interaction != null) interaction.Cancel();
            if (current != null) current.End();
            current = null;
            if (ui != null) ui.HideExperimentPanels();
            if (bench.Spills != null) bench.Spills.ClearPuddles();
        }

        // ---------------- button methods (hook these up in each Button's OnClick) ----------------

        /// <summary>Menu button: start experiment number 'index' (0 = first in the Experiments list).</summary>
        public void StartExperiment(int index)
        {
            if (index < 0 || index >= experiments.Count || experiments[index] == null) return;
            StopExperiment();
            currentIndex = index;
            current = experiments[index];
            MenuOpen = false;
            current.Begin(this, Guided);
        }

        public void SetGuided(bool guided) => Guided = guided;

        public void ShowMenu()
        {
            if (interaction != null) interaction.Cancel();
            MenuOpen = true;
        }

        public void CloseMenu() { if (current != null) MenuOpen = false; }

        public void Restart() { if (currentIndex >= 0) StartExperiment(currentIndex); }

        public void CycleSize()
        {
            int i = System.Array.IndexOf(sizeSteps, benchScale);
            benchScale = sizeSteps[(i + 1) % sizeSteps.Length];
            if (interaction != null) interaction.Cancel();
            bench.transform.localScale = Vector3.one * benchScale;
        }

        public void MoveBench()
        {
            if (DesktopMode) return;
            StopExperiment();
            BeginPlacing();
        }

        public void ToggleOcclusion()
        {
            if (occlusion != null) occlusion.enabled = !occlusion.enabled;
        }

        // ---------------- messages ----------------

        public static void Toast(string message, Color colour)
        {
            Debug.Log("[ChemBench] " + message);
            if (Instance != null && Instance.ui != null) Instance.ui.Toast(message, colour);
        }
    }
}
