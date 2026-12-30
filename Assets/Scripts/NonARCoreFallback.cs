
using UnityEngine;
using UnityEngine.XR.ARFoundation;

public class NonARCoreFallback : MonoBehaviour
{
    [Header("AR Configuration")]
    public ARSession arSession;
    public GameObject arSessionOrigin;

    [Header("Fallback Configuration")]
    public Camera fallbackCamera;
    public GameObject virtualCube;

    private bool fallbackActivated = false;

    private void OnEnable()
    {
        ARSession.stateChanged += OnARSessionStateChanged;
    }

    private void Start()
    {
        CheckARSupport(ARSession.state);
    }

    private void OnDisable()
    {
        ARSession.stateChanged -= OnARSessionStateChanged;
    }

    private void OnARSessionStateChanged(
        ARSessionStateChangedEventArgs args)
    {
        CheckARSupport(args.state);
    }

    private void CheckARSupport(ARSessionState state)
    {
        Debug.Log("AR Session State: " + state);

        if (state == ARSessionState.Unsupported)
        {
            ActivateFallback();
        }
        else if (
            state == ARSessionState.Ready ||
            state == ARSessionState.SessionInitializing ||
            state == ARSessionState.SessionTracking)
        {
            ActivateAR();
        }
    }

    private void ActivateFallback()
    {
        if (fallbackActivated)
            return;

        fallbackActivated = true;

        Debug.Log("ARCore tidak didukung. Mengaktifkan Non-ARCore Fallback.");

        if (arSession != null)
            arSession.enabled = false;

        if (arSessionOrigin != null)
            arSessionOrigin.SetActive(false);

        if (fallbackCamera != null)
            fallbackCamera.gameObject.SetActive(true);

        if (virtualCube != null)
            virtualCube.SetActive(true);
    }

    private void ActivateAR()
    {
        if (fallbackActivated)
        {
            fallbackActivated = false;
        }

        Debug.Log("ARCore tersedia. Mengaktifkan mode AR.");

        if (fallbackCamera != null)
            fallbackCamera.gameObject.SetActive(false);

        if (arSessionOrigin != null)
            arSessionOrigin.SetActive(true);

        if (arSession != null)
            arSession.enabled = true;
    }
}
