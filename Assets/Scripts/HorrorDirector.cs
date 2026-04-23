using UnityEngine;

public class HorrorDirector : MonoBehaviour
{
    public enum DirectorMode
    {
        Probe,
        Pressure,
        Overload,
        Recovery
    }

    [Header("Current State")]
    [Range(0f, 1f)] public float fearLevel = 0f;
    [Range(0f, 1f)] public float tensionLevel = 0f;
    [Range(0f, 1f)] public float spikeLevel = 0f;
    [Range(0f, 1f)] public float overloadLevel = 0f;
    [Range(0f, 1f)] public float recoveryLevel = 0f;
    [Range(0f, 1f)] public float volatilityLevel = 0f;
    public string currentEmotion = "none";
    public DirectorMode currentMode = DirectorMode.Probe;

    [Header("Adaptive Outputs")]
    [Range(0.05f, 2f)] public float scareRateMultiplier = 1f;
    [Range(0f, 1f)] public float ambientTension = 0f;
    [Range(0f, 1f)] public float falseSoundChance = 0f;
    [Range(0f, 1f)] public float enemyAggression = 0f;
    [Range(0f, 1f)] public float majorScareChance = 0f;

    [Header("Scare Cooldown")]
    public float minScareCooldown = 6f;
    public float maxScareCooldown = 20f;

    [Header("Runtime")]
    public float scareTimer = 0f;
    public float nextScareTime = 10f;

    private void Start()
    {
        RecalculateOutput();
        ResetNextScareTime();
    }

    private void Update()
    {
        scareTimer += Time.deltaTime;

        if (scareTimer >= nextScareTime)
        {
            TryTriggerAdaptiveEvent();
            scareTimer = 0f;
            ResetNextScareTime();
        }
    }

    public void SetFearLevel(float value)
    {
        fearLevel = Mathf.Clamp01(value);
        UpdateDirectorMode();
        RecalculateOutput();
        ResetNextScareTime();
    }

    public void SetPlayerAffect(
        float stress,
        float tension,
        float spike,
        float overload,
        float recovery,
        float volatility,
        string emotion
    )
    {
        fearLevel = Mathf.Clamp01(stress);
        tensionLevel = Mathf.Clamp01(tension);
        spikeLevel = Mathf.Clamp01(spike);
        overloadLevel = Mathf.Clamp01(overload);
        recoveryLevel = Mathf.Clamp01(recovery);
        volatilityLevel = Mathf.Clamp01(volatility);
        currentEmotion = string.IsNullOrEmpty(emotion) ? "none" : emotion;

        UpdateDirectorMode();
        RecalculateOutput();
        ResetNextScareTime();
    }

    private void RecalculateOutput()
    {
        float baseStress = fearLevel;
        ambientTension = Mathf.Clamp01((tensionLevel * 0.65f) + (baseStress * 0.35f));
        falseSoundChance = Mathf.Clamp01(0.08f + (ambientTension * 0.45f) + (recoveryLevel * 0.15f));
        enemyAggression = Mathf.Clamp01(0.15f + (baseStress * 0.35f) + (spikeLevel * 0.20f) + (volatilityLevel * 0.20f));
        majorScareChance = Mathf.Clamp01(0.08f + (spikeLevel * 0.35f) + (baseStress * 0.25f) + (tensionLevel * 0.15f));
        scareRateMultiplier = Mathf.Clamp(Mathf.Lerp(0.6f, 1.8f, ambientTension + (spikeLevel * 0.15f)), 0.05f, 2f);

        switch (currentMode)
        {
            case DirectorMode.Probe:
                falseSoundChance = Mathf.Clamp01(falseSoundChance + 0.15f);
                majorScareChance = Mathf.Clamp01(majorScareChance - 0.10f);
                scareRateMultiplier *= 0.85f;
                break;

            case DirectorMode.Pressure:
                enemyAggression = Mathf.Clamp01(enemyAggression + 0.15f);
                majorScareChance = Mathf.Clamp01(majorScareChance + 0.12f);
                scareRateMultiplier *= 1.15f;
                break;

            case DirectorMode.Overload:
                ambientTension = Mathf.Clamp01(ambientTension + 0.10f);
                falseSoundChance = Mathf.Clamp01(falseSoundChance + 0.10f);
                majorScareChance = Mathf.Clamp01(majorScareChance - 0.20f);
                enemyAggression = Mathf.Clamp01(enemyAggression - 0.10f);
                scareRateMultiplier *= 0.90f;
                break;

            case DirectorMode.Recovery:
                ambientTension = Mathf.Clamp01(ambientTension * 0.75f);
                falseSoundChance = Mathf.Clamp01(falseSoundChance + 0.08f);
                enemyAggression = Mathf.Clamp01(enemyAggression * 0.70f);
                majorScareChance = Mathf.Clamp01(majorScareChance * 0.60f);
                scareRateMultiplier *= 0.80f;
                break;
        }
    }

    private void ResetNextScareTime()
    {
        float pacing = Mathf.Clamp01((ambientTension * 0.6f) + (spikeLevel * 0.25f) + (fearLevel * 0.15f));
        float baseCooldown = Mathf.Lerp(maxScareCooldown, minScareCooldown, pacing);
        nextScareTime = baseCooldown / scareRateMultiplier;
    }

    private void UpdateDirectorMode()
    {
        if (overloadLevel >= 0.7f || fearLevel >= 0.85f)
        {
            currentMode = DirectorMode.Overload;
            return;
        }

        if (recoveryLevel >= 0.65f && fearLevel <= 0.35f)
        {
            currentMode = DirectorMode.Recovery;
            return;
        }

        if (spikeLevel >= 0.45f || fearLevel >= 0.55f || tensionLevel >= 0.60f)
        {
            currentMode = DirectorMode.Pressure;
            return;
        }

        currentMode = DirectorMode.Probe;
    }

    private void TryTriggerAdaptiveEvent()
    {
        float rand = Random.value;

        if (rand < falseSoundChance)
        {
            TriggerFalseSound();
            return;
        }

        float majorRoll = Random.value;
        if (majorRoll < majorScareChance)
        {
            TriggerMajorScareEvent();
        }
        else
        {
            TriggerSmallTensionEvent();
        }
    }

    private void TriggerFalseSound()
    {
        Debug.Log("[HorrorDirector] Trigger FALSE SOUND");
        // Пример:
        // soundManager.PlayRandomFalseSound();
    }

    private void TriggerSmallTensionEvent()
    {
        Debug.Log("[HorrorDirector] Trigger SMALL TENSION EVENT");
        // Пример:
        // lightFlicker.Trigger();
        // soundManager.PlayCreak();
        // environmentController.PlayWhisper();
    }

    private void TriggerMajorScareEvent()
    {
        Debug.Log("[HorrorDirector] Trigger JUMPSCARE / MAJOR EVENT");
        // Пример:
        // jumpscareController.TriggerJumpscare();
        // enemyController.RevealEnemy();
        // lightsController.HardFlicker();
    }
}
