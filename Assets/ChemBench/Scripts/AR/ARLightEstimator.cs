using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.ARFoundation;

namespace ChemBench
{
    /// <summary>
    /// Put on the Directional Light. Drives the light and ambient lighting from ARCore light estimation,
    /// so the glassware matches the room. Drag the AR camera's ARCameraManager into Camera Manager.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class ARLightEstimator : MonoBehaviour
    {
        public ARCameraManager cameraManager;
        Light lightSource;

        void Awake()
        {
            lightSource = GetComponent<Light>();
            if (cameraManager != null)
                cameraManager.requestedLightEstimation =
                    LightEstimation.AmbientIntensity | LightEstimation.AmbientColor |
                    LightEstimation.AmbientSphericalHarmonics | LightEstimation.MainLightDirection |
                    LightEstimation.MainLightIntensity;
        }

        void OnEnable() { if (cameraManager != null) cameraManager.frameReceived += OnFrame; }
        void OnDisable() { if (cameraManager != null) cameraManager.frameReceived -= OnFrame; }

        void OnFrame(ARCameraFrameEventArgs args)
        {
            var e = args.lightEstimation;

            if (e.averageMainLightBrightness.HasValue) lightSource.intensity = e.averageMainLightBrightness.Value * 1.3f;
            else if (e.averageBrightness.HasValue) lightSource.intensity = e.averageBrightness.Value * 1.6f;

            if (e.mainLightColor.HasValue) lightSource.color = e.mainLightColor.Value;
            else if (e.colorCorrection.HasValue) lightSource.color = e.colorCorrection.Value;

            if (e.mainLightDirection.HasValue && e.mainLightDirection.Value.sqrMagnitude > 1e-4f)
                transform.rotation = Quaternion.LookRotation(e.mainLightDirection.Value);

            if (e.ambientSphericalHarmonics.HasValue)
            {
                RenderSettings.ambientMode = AmbientMode.Skybox;
                RenderSettings.ambientProbe = e.ambientSphericalHarmonics.Value;
            }
            else if (e.averageBrightness.HasValue)
            {
                RenderSettings.ambientMode = AmbientMode.Flat;
                Color tint = e.colorCorrection.HasValue ? e.colorCorrection.Value : Color.white;
                RenderSettings.ambientLight = tint * (e.averageBrightness.Value * 0.8f);
            }
        }
    }
}
