using UnityEngine;

public class BatteryPickup : MonoBehaviour
{
    [Header("Battery Settings")]
    public float batteryAmount = 25f;
    public bool destroyOnPickup = true;

    [Header("Optional")]
    public AudioSource pickupSound;
    public GameObject pickupEffect;

    private void OnTriggerEnter(Collider other)
    {
        FirstPersonController player = other.GetComponent<FirstPersonController>();

        if (player == null)
            player = other.GetComponentInParent<FirstPersonController>();

        if (player == null)
            return;

        player.AddFlashlightBattery(batteryAmount);

        if (pickupEffect != null)
        {
            Instantiate(pickupEffect, transform.position, Quaternion.identity);
        }

        if (pickupSound != null)
        {
            AudioSource.PlayClipAtPoint(pickupSound.clip, transform.position);
        }

        if (destroyOnPickup)
        {
            Destroy(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}