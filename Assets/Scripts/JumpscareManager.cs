using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class JumpscareManager : MonoBehaviour
{
    [Header("References")]
    public Transform lookTarget; // Голова врага
    public Light faceLightPrefab; // Опционально: свет на лицо

    [Header("Settings")]
    public float rotateSpeed = 5f;
    public float zoomDistance = 0.5f; // на сколько приблизить камеру к лицу врага
    public float jumpscareDuration = 5f;
    public AudioSource screamSound;



    [Header("Scene")]
    public string deathScene;

    private bool isJumpscare = false;

    public void StartJumpscare(GameObject player, Transform enemy)
    {
        if (isJumpscare) return;
        StartCoroutine(JumpscareRoutine(player, enemy));
    }

    private IEnumerator JumpscareRoutine(GameObject player, Transform enemy)
    {
        isJumpscare = true;

        // Отключаем управление игроком и headbob
        FirstPersonController controller = player.GetComponent<FirstPersonController>();
        if (controller != null) controller.DisableController();

        if (screamSound != null) screamSound.Play();

        Camera playerCam = player.GetComponentInChildren<Camera>();
        if (playerCam == null) yield break;

        Vector3 camStartPos = playerCam.transform.position;
        Quaternion camStartRot = playerCam.transform.rotation;

        // Добавляем свет на лицо игрока, если нужно
        Light faceLight = null;
        if (faceLightPrefab != null)
        {
            faceLight = Instantiate(faceLightPrefab, playerCam.transform);
            faceLight.transform.localPosition = Vector3.forward * 0.5f;
            faceLight.transform.localRotation = Quaternion.identity;
        }

        float timer = 0f;
        float duration = 5f;
        float startFOV = playerCam.fieldOfView;
        float targetFOV = startFOV / 1.5f;

        while (timer < duration)
        {
            timer += Time.deltaTime;

            if (lookTarget != null)
            {
                // Берём только горизонтальные координаты игрока
                Vector3 fixedCamPos = new Vector3(camStartPos.x, camStartPos.y, camStartPos.z);

                // Смещаем камеру немного вперёд по направлению к голове врага (по локальной линии взгляда)
                Vector3 dir = (lookTarget.position - fixedCamPos).normalized;
                Vector3 zoomPos = fixedCamPos + dir * zoomDistance;

                // Фиксируем X/Z камеры на месте, только Y и смещение по направлению
                zoomPos.x = camStartPos.x;
                zoomPos.z = camStartPos.z;
                playerCam.transform.position = zoomPos;

                // Камера всегда смотрит на голову врага
                playerCam.transform.rotation = Quaternion.Slerp(
                    playerCam.transform.rotation,
                    Quaternion.LookRotation(lookTarget.position - playerCam.transform.position),
                    rotateSpeed * Time.deltaTime
                );

                // Плавный зум FOV
                playerCam.fieldOfView = Mathf.Lerp(playerCam.fieldOfView, targetFOV, 2f * Time.deltaTime);
            }

            // Враг остаётся на месте
            enemy.position = enemy.position;

            yield return null;
        }

        // Восстанавливаем FOV
        playerCam.fieldOfView = startFOV;

        if (faceLight != null) Destroy(faceLight.gameObject);

        isJumpscare = false;

        // Загружаем сцену смерти
        if (!string.IsNullOrEmpty(deathScene))
            SceneManager.LoadScene(deathScene);
    }
}