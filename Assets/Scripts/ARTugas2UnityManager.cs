
using System;
using System.Collections;
using System.Diagnostics;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;

[Serializable]
public class Tugas2CloudPayload
{
    public string device_id;
    public string mahasiswa_nama;
    public string mahasiswa_nim;
    public string status_alarm;
    public string pesan;
    public float suhu = 26.5f;
    public float kelembapan = 58f;
    public float model_scale = 0.25f;
}

public class ARTugas2UnityManager : MonoBehaviour
{
    [Header("Identitas Mahasiswa")]
    public string namaMahasiswa = "Nama Mahasiswa";
    public string nimMahasiswa = "NIM Mahasiswa";

    [Header("Konfigurasi Cloud JSON")]
    public string cloudEndpointUrl = "";

    [Header("Referensi Scene & UI")]
    public Renderer targetCubeRenderer;
    public Transform targetCubeTransform;
    public Light mainDirectionalLight;
    public TMP_Text hudInfoText;

    private string _statusAlarm = "AMAN";
    private string _statusPesan = "Unit normal - siap pantau Cloud/IoT";

    private float _simTemp = 26.5f;
    private float _simHum = 58f;

    private long _lastLatencyMs = 0;
    private int _syncCount = 0;

    private bool _offlineFallback = false;
    private bool _dimLight = false;
    private bool _scaleLocked = true;

    private float _curScale = 0.25f;
    private float _deltaAvg = 0.016f;
    private float _fpsMin = 60f;
    private float _lastFpsNow = 60f;
    private float _hudTimer = 0f;

    void Start()
    {
        if (targetCubeTransform != null)
        {
            targetCubeTransform.localScale =
                Vector3.one * _curScale;
        }

        ApplyStatusColor();
        RefreshHud(_lastFpsNow);

        StartCoroutine(FetchCloudRoutine());
    }

    void Update()
    {
        _deltaAvg +=
            (Time.deltaTime - _deltaAvg) * 0.1f;

        float fpsNow = _deltaAvg > 0.0001f
            ? Mathf.Min(60f, 1f / _deltaAvg)
            : 60f;

        _lastFpsNow = fpsNow;

        if (fpsNow > 1f && fpsNow < _fpsMin)
        {
            _fpsMin = fpsNow;
        }

        _hudTimer += Time.deltaTime;

        if (_hudTimer >= 0.2f)
        {
            _hudTimer = 0f;
            RefreshHud(fpsNow);
        }
    }

    // P4: Sinkronisasi Cloud JSON
    public void OnSyncCloudClicked()
    {
        _statusPesan = "Menyinkronkan Cloud JSON...";
        RefreshHud(_lastFpsNow);

        StartCoroutine(FetchCloudRoutine());
    }

    // P5: Simulasi perubahan status IoT
    public void OnCycleIoTStatusClicked()
    {
        if (_statusAlarm == "AMAN")
        {
            _statusAlarm = "SIAGA";
            _simTemp = 33.8f;
            _simHum = 67f;

            _statusPesan =
                "Suhu meningkat (30-37 C) - Periksa ventilasi";
        }
        else if (_statusAlarm == "SIAGA")
        {
            _statusAlarm = "DARURAT";
            _simTemp = 41.2f;
            _simHum = 74f;

            _statusPesan =
                "ALARM SUHU TINGGI (>37 C) - Tindakan segera";
        }
        else
        {
            _statusAlarm = "AMAN";
            _simTemp = 26.5f;
            _simHum = 58f;

            _statusPesan =
                "Suhu normal (<30 C) - Kondisi aman";
        }

        ApplyStatusColor();
        RefreshHud(_lastFpsNow);
    }

    // P6: Pengaturan cahaya dan FPS
    public void OnToggleLightClicked()
    {
        _dimLight = !_dimLight;

        if (mainDirectionalLight != null)
        {
            mainDirectionalLight.intensity =
                _dimLight ? 0.35f : 1.3f;
        }

        _fpsMin = 60f;

        _statusPesan = _dimLight
            ? "Mode Cahaya REDUP (Intensity 0.35) - FPS Min direset"
            : "Mode Cahaya TERANG (Intensity 1.30) - FPS Min direset";

        RefreshHud(_lastFpsNow);
    }

    // P7: Kunci skala 1:1 atau skala bebas
    public void OnToggleScaleLockClicked()
    {
        _scaleLocked = !_scaleLocked;

        if (_scaleLocked)
        {
            _curScale = 0.25f;

            _statusPesan =
                "Skala 1:1 TERKUNCI (Aturan Furnitur/Lab)";
        }
        else
        {
            _curScale = 0.36f;

            _statusPesan =
                "Skala BEBAS diubah ke 0.36 m (Aturan Edukasi)";
        }

        if (targetCubeTransform != null)
        {
            targetCubeTransform.localScale =
                Vector3.one * _curScale;
        }

        RefreshHud(_lastFpsNow);
    }

    // P7: Reset posisi kubus di depan kamera
    public void OnResetCubeFrontClicked()
    {
        Camera camRef = Camera.main != null
            ? Camera.main
            : FindObjectOfType<Camera>();

        if (targetCubeTransform == null || camRef == null)
            return;

        Transform cam = camRef.transform;

        targetCubeTransform.gameObject.SetActive(true);

        targetCubeTransform.position =
            cam.position + cam.forward * 1.2f;

        targetCubeTransform.rotation =
            Quaternion.Euler(
                0f,
                cam.eulerAngles.y + 25f,
                0f
            );

        _statusPesan =
            "Posisi kubus direset 1.2 m di depan kamera";

        RefreshHud(_lastFpsNow);
    }

    // Mengambil data dari Cloud JSON
    private IEnumerator FetchCloudRoutine()
    {
        if (string.IsNullOrEmpty(cloudEndpointUrl))
        {
            _offlineFallback = true;
            _statusPesan =
                "Offline Cache aktif - URL Cloud belum diisi";

            RefreshHud(_lastFpsNow);
            yield break;
        }

        string sep = cloudEndpointUrl.Contains("?")
            ? "&"
            : "?";

        string url = cloudEndpointUrl + sep +
            "t=" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        Stopwatch sw = Stopwatch.StartNew();

        using (UnityWebRequest req = UnityWebRequest.Get(url))
        {
            req.timeout = 5;

            yield return req.SendWebRequest();

            sw.Stop();
            _lastLatencyMs = sw.ElapsedMilliseconds;

            if (req.result == UnityWebRequest.Result.Success)
            {
                Tugas2CloudPayload data = null;

                try
                {
                    data = JsonUtility.FromJson<Tugas2CloudPayload>(
                        req.downloadHandler.text
                    );
                }
                catch (Exception)
                {
                    data = null;
                }

                if (data != null &&
                    !string.IsNullOrEmpty(data.status_alarm))
                {
                    _offlineFallback = false;
                    _syncCount++;

                    _statusAlarm =
                        data.status_alarm.ToUpperInvariant();

                    if (!string.IsNullOrEmpty(data.pesan))
                        _statusPesan = data.pesan;

                    if (data.suhu > 0f)
                        _simTemp = data.suhu;

                    if (data.kelembapan > 0f)
                        _simHum = data.kelembapan;

                    ApplyStatusColor();
                }
                else
                {
                    _offlineFallback = true;
                    _statusPesan =
                        "Offline Cache aktif - payload JSON kosong";
                }
            }
            else
            {
                _offlineFallback = true;
                _statusPesan =
                    "Offline Cache aktif - koneksi/akses ditolak";
            }
        }

        RefreshHud(_lastFpsNow);
    }

    // Mengubah warna kubus sesuai status IoT
    private void ApplyStatusColor()
    {
        if (targetCubeRenderer == null)
            return;

        Color c = new Color(0.13f, 0.77f, 0.37f);

        if (_statusAlarm == "DARURAT")
        {
            c = new Color(0.86f, 0.15f, 0.15f);
        }
        else if (_statusAlarm == "SIAGA")
        {
            c = new Color(0.92f, 0.58f, 0.05f);
        }

        targetCubeRenderer.material.color = c;
    }

    // Memperbarui informasi HUD
    private void RefreshHud(float fpsNow)
    {
        if (hudInfoText == null)
            return;

        Vector3 p = targetCubeTransform != null
            ? targetCubeTransform.position
            : Vector3.zero;

        string cloudState = _offlineFallback
            ? "OFFLINE CACHE"
            : $"SYNC #{_syncCount} ({_lastLatencyMs} ms)";

        string cahayaTag = _dimLight ? "REDUP" : "TERANG";

        string skalaTag = _scaleLocked
            ? "TERKUNCI 1:1"
            : $"BEBAS ({_curScale:F2}m)";

        hudInfoText.text =
            $"TUGAS 2 AR (P4-P7) | {namaMahasiswa} ({nimMahasiswa})\n" +
            $"FPS: {Mathf.RoundToInt(fpsNow)} (Min {Mathf.RoundToInt(_fpsMin)}) | Cahaya: {cahayaTag} | Pos: ({p.x:F2}, {p.y:F2}, {p.z:F2})m\n" +
            $"IoT: {_statusAlarm} ({_simTemp:F1}C, {_simHum:F0}%) | {cloudState} | Skala: {skalaTag}\n" +
            $"Info: {_statusPesan}";
    }
}
