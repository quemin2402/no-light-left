using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MainMenuUI : MonoBehaviour
{
    [Header("Scene Name")]
    public string gameSceneName = "GameScene";

    [Header("Panels")]
    public GameObject optionsPanel;

    [Header("Main Menu Text")]
    public TMP_Text startText;
    public TMP_Text optionsText;
    public TMP_Text quitText;

    [Header("Camera Choice UI")]
    public Image webcamAllowImage;
    public Image webcamDenyImage;

    [Header("Microphone Choice UI")]
    public Image micAllowImage;
    public Image micDenyImage;

    [Header("Colors")]
    public Color defaultColor = Color.white;
    public Color selectedColor = Color.red;

    private void Start()
    {
        if (optionsPanel != null)
            optionsPanel.SetActive(false);

        if (GameSettings.Instance != null)
            GameSettings.Instance.LoadFromPlayerPrefs();

        RefreshConsentVisuals();
    }

    public void StartGame()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    public void QuitGame()
    {
        Debug.Log("Quit Game");

        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #else
        Application.Quit();
        #endif
    }

    public void OpenOptions()
    {
        if (optionsPanel != null)
            optionsPanel.SetActive(true);

        RefreshConsentVisuals();
    }

    public void CloseOptions()
    {
        if (optionsPanel != null)
            optionsPanel.SetActive(false);
    }

    public void AllowWebcam()
    {
        if (GameSettings.Instance != null)
            GameSettings.Instance.SetCameraConsent(true);

        RefreshConsentVisuals();
    }

    public void DenyWebcam()
    {
        if (GameSettings.Instance != null)
            GameSettings.Instance.SetCameraConsent(false);

        RefreshConsentVisuals();
    }

    public void AllowMicrophone()
    {
        if (GameSettings.Instance != null)
            GameSettings.Instance.SetMicrophoneConsent(true);

        RefreshConsentVisuals();
    }

    public void DenyMicrophone()
    {
        if (GameSettings.Instance != null)
            GameSettings.Instance.SetMicrophoneConsent(false);

        RefreshConsentVisuals();
    }

    public void RefreshConsentVisuals()
    {
        bool webcamAllowed = GameSettings.Instance != null && GameSettings.Instance.allowCameraEmotionTracking;
        bool micAllowed = GameSettings.Instance != null && GameSettings.Instance.allowMicrophone;

        if (webcamAllowImage != null)
            webcamAllowImage.color = webcamAllowed ? selectedColor : defaultColor;

        if (webcamDenyImage != null)
            webcamDenyImage.color = webcamAllowed ? defaultColor : selectedColor;

        if (micAllowImage != null)
            micAllowImage.color = micAllowed ? selectedColor : defaultColor;

        if (micDenyImage != null)
            micDenyImage.color = micAllowed ? defaultColor : selectedColor;
    }
}