using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class MenuBackgroundFlicker : MonoBehaviour
{
    [Header("Target")]
    public Image backgroundImage;

    [Header("Sprites")]
    public Sprite mainSprite;
    public Sprite flashSprite2;
    public Sprite flashSprite3;

    [Header("Timing")]
    public float minDelay = 4f;
    public float maxDelay = 8f;
    public float flashDuration = 0.08f;

    void Start()
    {
        if (backgroundImage != null && mainSprite != null)
            backgroundImage.sprite = mainSprite;

        StartCoroutine(FlickerLoop());
    }

    IEnumerator FlickerLoop()
    {
        while (true)
        {
            if (backgroundImage == null || mainSprite == null)
                yield break;

            backgroundImage.sprite = mainSprite;

            float delay = Random.Range(minDelay, maxDelay);
            yield return new WaitForSeconds(delay);

            if (flashSprite2 != null)
            {
                backgroundImage.sprite = flashSprite2;
                yield return new WaitForSeconds(flashDuration);
            }

            if (flashSprite3 != null)
            {
                backgroundImage.sprite = flashSprite3;
                yield return new WaitForSeconds(flashDuration);
            }

            backgroundImage.sprite = mainSprite;
        }
    }
}