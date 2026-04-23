using UnityEngine;
using TMPro;

public class FlashlightBatteryTextUI : MonoBehaviour
{
    public FirstPersonController playerController;
    public TMP_Text batteryText;

    void Update()
    {
        if (playerController == null || batteryText == null)
            return;

        int percent = Mathf.RoundToInt(playerController.GetFlashlightBatteryPercent() * 100f);
        batteryText.text = "Battery: " + percent + "%";
    }
}