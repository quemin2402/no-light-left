using UnityEngine;

public class EmotionAdaptationManager : MonoBehaviour
{
    [Header("Dependencies")]
    public EmotionReceiver emotionReceiver;
    public HorrorDirector horrorDirector;

    [Header("Fear Meter")]
    [Range(0f, 100f)] public float fearMeter = 0f;
    public float fearGain = 20f;
    public float decayPerSecond = 4f;
    public float inputSmoothing = 5f;

    [Header("Fallback Mode")]
    public bool useFallbackIfNoCamera = true;
    public float fallbackBaseTension = 20f;

    [Header("Affect Metrics")]
    [Range(0f, 100f)] public float tensionMeter = 0f;
    [Range(0f, 100f)] public float spikeMeter = 0f;
    [Range(0f, 100f)] public float overloadMeter = 0f;
    [Range(0f, 100f)] public float recoveryMeter = 100f;
    [Range(0f, 100f)] public float volatilityMeter = 0f;

    [Header("Debug Info")]
    public string dominantEmotion = "none";
    public float latestFearScore = 0f;
    public bool usingCameraInput = false;
    public float latestStressDelta = 0f;
    public string affectState = "Probe";

    private float smoothedFearInput = 0f;
    private float previousSmoothedFearInput = 0f;

    private void Update()
    {
        UpdateFearMeter();
        ApplyFearToDirector();
    }

    private void UpdateFearMeter()
    {
        bool allowCamera = GameSettings.Instance != null && GameSettings.Instance.allowCameraEmotionTracking;

        if (allowCamera && emotionReceiver != null && emotionReceiver.HasPacket)
        {
            EmotionPacket packet = emotionReceiver.GetLatestPacket();

            if (packet != null)
            {
                usingCameraInput = true;
                dominantEmotion = string.IsNullOrEmpty(packet.dominantEmotion) ? "unknown" : packet.dominantEmotion;
                latestFearScore = packet.fearScore;

                float normalizedFearInput = Mathf.InverseLerp(-0.35f, 1.0f, packet.fearScore);
                previousSmoothedFearInput = smoothedFearInput;
                smoothedFearInput = Mathf.Lerp(smoothedFearInput, normalizedFearInput, Time.deltaTime * inputSmoothing);
                latestStressDelta = smoothedFearInput - previousSmoothedFearInput;

                fearMeter += smoothedFearInput * fearGain * Time.deltaTime;

                float spikeSource = Mathf.Max(
                    Mathf.Max(0f, latestStressDelta) * 220f,
                    packet.surprise * 100f,
                    packet.fear * 100f
                );
                spikeMeter = Mathf.MoveTowards(spikeMeter, spikeSource, Time.deltaTime * 80f);
                spikeMeter = Mathf.MoveTowards(spikeMeter, 0f, Time.deltaTime * 18f);

                float targetTension = Mathf.Clamp01(
                    (smoothedFearInput * 0.55f) +
                    (packet.angry * 0.15f) +
                    (packet.sad * 0.18f) +
                    (packet.neutral * 0.12f)
                ) * 100f;
                tensionMeter = Mathf.Lerp(tensionMeter, targetTension, Time.deltaTime * 1.8f);

                float overloadTarget = Mathf.Clamp01(
                    (fearMeter / 100f * 0.55f) +
                    (spikeMeter / 100f * 0.25f) +
                    (smoothedFearInput * 0.20f)
                ) * 100f;
                overloadMeter = Mathf.Lerp(overloadMeter, overloadTarget, Time.deltaTime * 1.4f);

                float volatilityTarget = Mathf.Clamp01(
                    Mathf.Abs(latestStressDelta) * 8f +
                    packet.surprise * 0.35f +
                    packet.fear * 0.20f
                ) * 100f;
                volatilityMeter = Mathf.Lerp(volatilityMeter, volatilityTarget, Time.deltaTime * 3f);

                float calmness = 1f - Mathf.Clamp01(
                    (fearMeter / 100f * 0.6f) +
                    (spikeMeter / 100f * 0.25f) +
                    (volatilityMeter / 100f * 0.15f)
                );
                recoveryMeter = Mathf.Lerp(recoveryMeter, calmness * 100f, Time.deltaTime * 2.2f);
            }
        }
        else
        {
            usingCameraInput = false;

            if (useFallbackIfNoCamera)
            {
                float fallbackTarget = fallbackBaseTension;
                fearMeter = Mathf.Lerp(fearMeter, fallbackTarget, Time.deltaTime * 0.5f);
            }

            tensionMeter = Mathf.Lerp(tensionMeter, fallbackBaseTension, Time.deltaTime * 0.5f);
            spikeMeter = Mathf.MoveTowards(spikeMeter, 0f, Time.deltaTime * 20f);
            overloadMeter = Mathf.Lerp(overloadMeter, fearMeter * 0.6f, Time.deltaTime * 0.8f);
            volatilityMeter = Mathf.MoveTowards(volatilityMeter, 0f, Time.deltaTime * 15f);
            recoveryMeter = Mathf.Lerp(recoveryMeter, 70f, Time.deltaTime * 0.6f);
            latestStressDelta = Mathf.Lerp(latestStressDelta, 0f, Time.deltaTime * 5f);
        }

        fearMeter -= decayPerSecond * Time.deltaTime;
        fearMeter = Mathf.Clamp(fearMeter, 0f, 100f);
        tensionMeter = Mathf.Clamp(tensionMeter, 0f, 100f);
        spikeMeter = Mathf.Clamp(spikeMeter, 0f, 100f);
        overloadMeter = Mathf.Clamp(overloadMeter, 0f, 100f);
        recoveryMeter = Mathf.Clamp(recoveryMeter, 0f, 100f);
        volatilityMeter = Mathf.Clamp(volatilityMeter, 0f, 100f);

        affectState = GetAffectState();
    }

    private void ApplyFearToDirector()
    {
        if (horrorDirector == null)
            return;

        horrorDirector.SetPlayerAffect(
            fearMeter / 100f,
            tensionMeter / 100f,
            spikeMeter / 100f,
            overloadMeter / 100f,
            recoveryMeter / 100f,
            volatilityMeter / 100f,
            dominantEmotion
        );
    }

    public void AddGameplayFear(float amount)
    {
        fearMeter += amount;
        fearMeter = Mathf.Clamp(fearMeter, 0f, 100f);
    }

    public string GetFearBand()
    {
        if (fearMeter < 25f) return "Calm";
        if (fearMeter < 50f) return "Tense";
        if (fearMeter < 75f) return "Fear";
        return "Overloaded";
    }

    public string GetAffectState()
    {
        if (overloadMeter >= 70f || fearMeter >= 85f) return "Overload";
        if (recoveryMeter >= 65f && fearMeter <= 35f) return "Recovery";
        if (spikeMeter >= 45f || tensionMeter >= 60f || fearMeter >= 55f) return "Pressure";
        return "Probe";
    }
} 
