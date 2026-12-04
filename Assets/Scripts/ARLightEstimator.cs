
using UnityEngine;
using UnityEngine.XR.ARFoundation;

// Memastikan skrip terpasang pada objek yang memiliki Directional Light
[RequireComponent(typeof(Light))]
public class ARLightEstimator : MonoBehaviour
{
    [Header("Referensi AR Camera Manager")]
    [Tooltip("Tarik Main Camera AR di bawah XR Origin ke kolom ini")]
    public ARCameraManager arCameraManager;

    private Light _directionalLight;

    void Awake()
    {
        _directionalLight = GetComponent<Light>();
    }

    void OnEnable()
    {
        if (arCameraManager != null)
        {
            // Mendaftarkan event saat frame kamera baru diterima
            arCameraManager.frameReceived += OnCameraFrameReceived;
        }
    }

    void OnDisable()
    {
        if (arCameraManager != null)
        {
            // Melepaskan event ketika objek dinonaktifkan
            arCameraManager.frameReceived -= OnCameraFrameReceived;
        }
    }

    private void OnCameraFrameReceived(ARCameraFrameEventArgs args)
    {
        // 1. Menyesuaikan intensitas cahaya
        if (args.lightEstimation.averageBrightness.HasValue)
        {
            _directionalLight.intensity =
                args.lightEstimation.averageBrightness.Value;
        }

        // 2. Menyesuaikan suhu warna cahaya
        if (args.lightEstimation.averageColorTemperature.HasValue)
        {
            _directionalLight.colorTemperature =
                args.lightEstimation.averageColorTemperature.Value;

            _directionalLight.useColorTemperature = true;
        }

        // 3. Menyesuaikan warna cahaya lingkungan
        if (args.lightEstimation.colorCorrection.HasValue)
        {
            _directionalLight.color =
                args.lightEstimation.colorCorrection.Value;
        }
    }
}
