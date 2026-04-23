using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class FearMeterUI : MonoBehaviour
{
    public EmotionAdaptationManager adaptationManager;
    public Slider fearSlider;
    public Slider tensionSlider;
    public Slider spikeSlider;
    public Slider overloadSlider;
    public Slider recoverySlider;
    public Slider volatilitySlider;

    public TMP_Text emotionText;
    public TMP_Text bandText;
    public TMP_Text modeText;
    public TMP_Text directorModeText;
    public TMP_Text metricsText;

    private void Update()
    {
        if (adaptationManager == null)
            return;

        if (fearSlider != null)
            fearSlider.value = adaptationManager.fearMeter / 100f;

        if (tensionSlider != null)
            tensionSlider.value = adaptationManager.tensionMeter / 100f;

        if (spikeSlider != null)
            spikeSlider.value = adaptationManager.spikeMeter / 100f;

        if (overloadSlider != null)
            overloadSlider.value = adaptationManager.overloadMeter / 100f;

        if (recoverySlider != null)
            recoverySlider.value = adaptationManager.recoveryMeter / 100f;

        if (volatilitySlider != null)
            volatilitySlider.value = adaptationManager.volatilityMeter / 100f;

        if (emotionText != null)
            emotionText.text = "Emotion: " + adaptationManager.dominantEmotion;

        if (bandText != null)
            bandText.text = "State: " + adaptationManager.GetFearBand() + " / " + adaptationManager.affectState;

        if (modeText != null)
            modeText.text = adaptationManager.usingCameraInput ? "Mode: Camera" : "Mode: Fallback";

        if (directorModeText != null && adaptationManager.horrorDirector != null)
            directorModeText.text = "Director: " + adaptationManager.horrorDirector.currentMode;

        if (metricsText != null)
        {
            metricsText.text =
                "Fear " + adaptationManager.fearMeter.ToString("F0") +
                " | Tension " + adaptationManager.tensionMeter.ToString("F0") +
                " | Spike " + adaptationManager.spikeMeter.ToString("F0") +
                " | Overload " + adaptationManager.overloadMeter.ToString("F0") +
                " | Recovery " + adaptationManager.recoveryMeter.ToString("F0") +
                " | Volatility " + adaptationManager.volatilityMeter.ToString("F0");
        }
    }
}
