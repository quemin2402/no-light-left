using UnityEngine;

public class GameSettings : MonoBehaviour
{
    public static GameSettings Instance;

    private const string WebcamConsentKey = "WebcamConsent";
    private const string MicrophoneConsentKey = "MicrophoneConsent";

    [Header("Camera / Emotion Settings")]
    public bool allowCameraEmotionTracking = false;
    public bool allowMicrophone = false;

    [Header("Debug")]
    public bool showDebugLogs = true;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadFromPlayerPrefs();
    }

    public void LoadFromPlayerPrefs()
    {
        allowCameraEmotionTracking = PlayerPrefs.GetInt(WebcamConsentKey, 0) == 1;
        allowMicrophone = PlayerPrefs.GetInt(MicrophoneConsentKey, 0) == 1;

        if (showDebugLogs)
        {
            Debug.Log("[GameSettings] Loaded Camera consent = " + allowCameraEmotionTracking);
            Debug.Log("[GameSettings] Loaded Microphone consent = " + allowMicrophone);
        }
    }

    public void SetCameraConsent(bool value)
    {
        allowCameraEmotionTracking = value;
        PlayerPrefs.SetInt(WebcamConsentKey, value ? 1 : 0);
        PlayerPrefs.Save();

        if (showDebugLogs)
            Debug.Log("[GameSettings] Camera consent = " + value);
    }

    public void SetMicrophoneConsent(bool value)
    {
        allowMicrophone = value;
        PlayerPrefs.SetInt(MicrophoneConsentKey, value ? 1 : 0);
        PlayerPrefs.Save();

        if (showDebugLogs)
            Debug.Log("[GameSettings] Microphone consent = " + value);
    }
}