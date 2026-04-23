// CHANGE LOG
//
// CHANGES || version VERSION
//
// "Enable/Disable Headbob, Changed look rotations - should result in reduced camera jitters" || version 1.0.1
// "Migrated from legacy Input to Input System package" || version 1.0.2

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

#if UNITY_EDITOR
using UnityEditor;
using System.Net;
#endif




public class FirstPersonController : MonoBehaviour
{
    private Rigidbody rb;

    #region Camera Movement Variables

    public Camera playerCamera;

    public float fov = 60f;
    public bool invertCamera = false;
    public bool cameraCanMove = true;
    public float mouseSensitivity = 2f;
    public float maxLookAngle = 50f;

    // Crosshair
    public bool lockCursor = true;
    public bool crosshair = true;
    public Sprite crosshairImage;
    public Color crosshairColor = Color.white;

    // Internal Variables
    private float yaw = 0.0f;
    private float pitch = 0.0f;
    private Image crosshairObject;

    [Header("Flashlight")]
    public Light flashlight;               // Привяжи объект Light в инспекторе
    public KeyCode flashlightKey = KeyCode.F;  // Клавиша по умолчанию
    private bool flashlightOn = false;     // Состояние фонарика      // Состояние фонарика

    [Header("Flashlight Battery")]
public float flashlightBatteryMax = 100f;
public float flashlightBattery = 100f;
public float flashlightDrainPerSecond = 8f;
public bool flashlightCanRecharge = true;



    #region Camera Zoom Variables

    public bool enableZoom = true;
    public bool holdToZoom = false;
    public KeyCode zoomKey = KeyCode.Mouse1;
    public float zoomFOV = 30f;
    public float zoomStepTime = 5f;

    // Internal Variables
    private bool isZoomed = false;

    #endregion
    #endregion

    #region Movement Variables

    public bool playerCanMove = true;
    public float walkSpeed = 5f;
    public float maxVelocityChange = 10f;

    // Internal Variables
    private bool isWalking = false;

    #region Sprint

    public bool enableSprint = true;
    public bool unlimitedSprint = false;
    public KeyCode sprintKey = KeyCode.LeftShift;
    public float sprintSpeed = 7f;
    public float sprintDuration = 5f;
    public float sprintCooldown = .5f;
    public float sprintFOV = 80f;
    public float sprintFOVStepTime = 10f;

    // Sprint Bar
    public bool useSprintBar = true;
    public bool hideBarWhenFull = true;
    public Image sprintBarBG;
    public Image sprintBar;
    public float sprintBarWidthPercent = .3f;
    public float sprintBarHeightPercent = .015f;

    // Internal Variables
    private CanvasGroup sprintBarCG;
    private bool isSprinting = false;
    private float sprintRemaining;
    private float sprintBarWidth;
    private float sprintBarHeight;
    private bool isSprintCooldown = false;
    private float sprintCooldownReset;

    #endregion

    public bool IsFlashlightOn()
{
    return flashlight != null && flashlight.enabled;
}

    #region Jump

    public bool enableJump = true;
    public KeyCode jumpKey = KeyCode.Space;
    public float jumpPower = 5f;

    // Internal Variables
    private bool isGrounded = false;

    #endregion

    #region Crouch

    public bool enableCrouch = true;
    public bool holdToCrouch = true;
    public KeyCode crouchKey = KeyCode.LeftControl;
    public float crouchHeight = .75f;
    public float speedReduction = .5f;

    // Internal Variables
    private bool isCrouched = false;
    private Vector3 originalScale;

    #endregion
    #endregion

    #region Head Bob

    public bool enableHeadBob = true;
    public Transform joint;
    public float bobSpeed = 10f;
    public Vector3 bobAmount = new Vector3(.15f, .05f, 0f);

    // Internal Variables
    private Vector3 jointOriginalPos;
    private float timer = 0;

    #endregion

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        crosshairObject = GetComponentInChildren<Image>();

        if (playerCamera != null)
            playerCamera.fieldOfView = fov;

        originalScale = transform.localScale;

        if (joint != null)
            jointOriginalPos = joint.localPosition;

        if (!unlimitedSprint)
        {
            sprintRemaining = sprintDuration;
            sprintCooldownReset = sprintCooldown;
        }
        else
        {
            sprintRemaining = sprintDuration;
            sprintCooldownReset = sprintCooldown;
        }
        flashlightBattery = Mathf.Clamp(flashlightBattery, 0f, flashlightBatteryMax);

if (flashlight != null)
{
    flashlight.enabled = flashlightOn && flashlightBattery > 0f;
}
    }

    void Start()
    {
        if (lockCursor)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        if (crosshairObject != null)
        {
            if (crosshair)
            {
                crosshairObject.sprite = crosshairImage;
                crosshairObject.color = crosshairColor;
            }
            else
            {
                crosshairObject.gameObject.SetActive(false);
            }
        }

        #region Sprint Bar

        sprintBarCG = GetComponentInChildren<CanvasGroup>();

        if (useSprintBar && sprintBarBG != null && sprintBar != null)
        {
            sprintBarBG.gameObject.SetActive(true);
            sprintBar.gameObject.SetActive(true);

            float screenWidth = Screen.width;
            float screenHeight = Screen.height;

            sprintBarWidth = screenWidth * sprintBarWidthPercent;
            sprintBarHeight = screenHeight * sprintBarHeightPercent;

            sprintBarBG.rectTransform.sizeDelta = new Vector3(sprintBarWidth, sprintBarHeight, 0f);
            sprintBar.rectTransform.sizeDelta = new Vector3(sprintBarWidth - 2, sprintBarHeight - 2, 0f);

            if (hideBarWhenFull && sprintBarCG != null)
            {
                sprintBarCG.alpha = 0;
            }
        }
        else
        {
            if (sprintBarBG != null) sprintBarBG.gameObject.SetActive(false);
            if (sprintBar != null) sprintBar.gameObject.SetActive(false);
        }

        #endregion
    }

    private void Update()
    {
        #region Camera

        if (cameraCanMove && playerCamera != null)
        {
            float mouseX = GetMouseDeltaX();
            float mouseY = GetMouseDeltaY();

            yaw = transform.localEulerAngles.y + mouseX * mouseSensitivity;

            if (!invertCamera)
            {
                pitch -= mouseSensitivity * mouseY;
            }
            else
            {
                pitch += mouseSensitivity * mouseY;
            }

            pitch = Mathf.Clamp(pitch, -maxLookAngle, maxLookAngle);

            transform.localEulerAngles = new Vector3(0, yaw, 0);
            playerCamera.transform.localEulerAngles = new Vector3(pitch, 0, 0);




        }


        #region Camera Zoom

        if (enableZoom && playerCamera != null)
        {
            if (GetKeyDownThisFrame(zoomKey) && !holdToZoom && !isSprinting)
            {
                isZoomed = !isZoomed;
            }

            if (holdToZoom && !isSprinting)
            {
                if (GetKeyDownThisFrame(zoomKey))
                {
                    isZoomed = true;
                }
                else if (GetKeyUpThisFrame(zoomKey))
                {
                    isZoomed = false;
                }
            }

            if (isZoomed)
            {
                playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, zoomFOV, zoomStepTime * Time.deltaTime);
            }
            else if (!isZoomed && !isSprinting)
            {
                playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, fov, zoomStepTime * Time.deltaTime);
            }
        }

        #endregion
        #endregion
        if (enableHeadBob)
        {
            isWalking = GetMoveInput().magnitude > 0 && playerCanMove;
            HeadBob();
        }

        #region Sprint

        if (enableSprint)
        {
            if (isSprinting)
            {
                isZoomed = false;

                if (playerCamera != null)
                    playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, sprintFOV, sprintFOVStepTime * Time.deltaTime);

                if (!unlimitedSprint)
                {
                    sprintRemaining -= 1f * Time.deltaTime;
                    if (sprintRemaining <= 0f)
                    {
                        sprintRemaining = 0f;
                        isSprinting = false;
                        isSprintCooldown = true;
                    }
                }
            }
            else
            {
                sprintRemaining = Mathf.Clamp(sprintRemaining + 1f * Time.deltaTime, 0f, sprintDuration);
            }

            if (isSprintCooldown)
            {
                sprintCooldown -= 1f * Time.deltaTime;
                if (sprintCooldown <= 0f)
                {
                    isSprintCooldown = false;
                }
            }
            else
            {
                sprintCooldown = sprintCooldownReset;
            }

            if (useSprintBar && !unlimitedSprint && sprintBar != null)
            {
                float sprintRemainingPercent = sprintDuration > 0f ? sprintRemaining / sprintDuration : 0f;
                sprintBar.transform.localScale = new Vector3(sprintRemainingPercent, 1f, 1f);
            }
        }

        #endregion

        #region Jump

        if (enableJump && GetKeyDownThisFrame(jumpKey) && isGrounded)
        {
            Jump();
        }

        #endregion

        #region Crouch

        if (enableCrouch)
        {
            if (GetKeyDownThisFrame(crouchKey) && !holdToCrouch)
            {
                Crouch();
            }

            if (GetKeyDownThisFrame(crouchKey) && holdToCrouch)
            {
                isCrouched = false;
                Crouch();
            }
            else if (GetKeyUpThisFrame(crouchKey) && holdToCrouch)
            {
                isCrouched = true;
                Crouch();
            }
        }
        HandleFlashlight();

    }



    #endregion

    private void HandleFlashlight()
{
    if (flashlight == null) return;

    // Включение / выключение
    if (GetKeyDownThisFrame(flashlightKey))
    {
        if (!flashlightOn)
        {
            // Включаем только если есть заряд
            if (flashlightBattery > 0f)
                flashlightOn = true;
        }
        else
        {
            flashlightOn = false;
        }
    }

    // Разрядка
    if (flashlightOn)
    {
        flashlightBattery -= flashlightDrainPerSecond * Time.deltaTime;

        if (flashlightBattery <= 0f)
        {
            flashlightBattery = 0f;
            flashlightOn = false;
        }
    }

    flashlight.enabled = flashlightOn && flashlightBattery > 0f;
}









    private void CheckGround()
    {
        Vector3 origin = new Vector3(
            transform.position.x,
            transform.position.y - (transform.localScale.y * .5f),
            transform.position.z
        );

        Vector3 direction = transform.TransformDirection(Vector3.down);
        float distance = .75f;

        if (Physics.Raycast(origin, direction, out RaycastHit hit, distance))
        {
            Debug.DrawRay(origin, direction * distance, Color.red);
            isGrounded = true;
        }
        else
        {
            isGrounded = false;
        }
    }

    private void Jump()
    {
        if (isGrounded)
        {
            rb.AddForce(0f, jumpPower, 0f, ForceMode.Impulse);
            isGrounded = false;
        }

        if (isCrouched && !holdToCrouch)
        {
            Crouch();
        }
    }

   

    private void Crouch()
    {
        if (isCrouched)
        {
            transform.localScale = originalScale;
            walkSpeed = walkSpeed / speedReduction; // лучше сохранять базовую скорость
            isCrouched = false;
        }
        else
        {
            transform.localScale = new Vector3(originalScale.x, crouchHeight, originalScale.z);
            walkSpeed = walkSpeed * speedReduction;
            isCrouched = true;
        }
    }
    public void DisableController()
    {
        playerCanMove = false;
        cameraCanMove = false;

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }
    public void EnableController()
    {
        playerCanMove = true;
        cameraCanMove = true;
    }
    private void HeadBob()
    {
        if (joint == null) return;

        if (isWalking)
        {
            if (isSprinting)
            {
                timer += Time.deltaTime * (bobSpeed + sprintSpeed);
            }
            else if (isCrouched)
            {
                timer += Time.deltaTime * (bobSpeed * speedReduction);
            }
            else
            {
                timer += Time.deltaTime * bobSpeed;
            }

            joint.localPosition = new Vector3(
                jointOriginalPos.x + Mathf.Sin(timer) * bobAmount.x,
                jointOriginalPos.y + Mathf.Sin(timer) * bobAmount.y,
                jointOriginalPos.z + Mathf.Sin(timer) * bobAmount.z
            );
        }
        else
        {
            timer = 0f;
            joint.localPosition = new Vector3(
                Mathf.Lerp(joint.localPosition.x, jointOriginalPos.x, Time.deltaTime * bobSpeed),
                Mathf.Lerp(joint.localPosition.y, jointOriginalPos.y, Time.deltaTime * bobSpeed),
                Mathf.Lerp(joint.localPosition.z, jointOriginalPos.z, Time.deltaTime * bobSpeed)
            );
        }
    }

    private void FixedUpdate()
    {
        if (!playerCanMove) return;

        Vector2 input = GetMoveInput();
        Vector3 moveDirection = (transform.forward * input.y + transform.right * input.x).normalized;
        Vector3 targetVelocity = moveDirection * walkSpeed;

        // Сохраняем вертикальную скорость (гравитацию, прыжки)
        targetVelocity.y = rb.linearVelocity.y;

        // Плавное изменение скорости
        Vector3 velocityChange = targetVelocity - rb.linearVelocity;
        velocityChange.x = Mathf.Clamp(velocityChange.x, -maxVelocityChange, maxVelocityChange);
        velocityChange.z = Mathf.Clamp(velocityChange.z, -maxVelocityChange, maxVelocityChange);
        velocityChange.y = 0;

        rb.AddForce(velocityChange, ForceMode.VelocityChange);

        // Проверка, на земле ли мы
        CheckGround();
    }
    

public float GetFlashlightBatteryPercent()
{
    if (flashlightBatteryMax <= 0f) return 0f;
    return flashlightBattery / flashlightBatteryMax;
}

public void AddFlashlightBattery(float amount)
{
    flashlightBattery = Mathf.Clamp(flashlightBattery + amount, 0f, flashlightBatteryMax);

    if (flashlight != null && flashlightBattery > 0f && flashlightOn)
    {
        flashlight.enabled = true;
    }
}

    #region Input System Helpers

    private float GetMouseDeltaX()
    {
        return Mouse.current != null ? Mouse.current.delta.ReadValue().x * 0.02f : 0f;
    }

    private float GetMouseDeltaY()
    {
        return Mouse.current != null ? Mouse.current.delta.ReadValue().y * 0.02f : 0f;
    }

    private Vector2 GetMoveInput()
    {
        Vector2 move = Vector2.zero;

        if (Keyboard.current == null)
            return move;

        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) move.y += 1f;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) move.y -= 1f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) move.x -= 1f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) move.x += 1f;

        return move.normalized;
    }


    private bool GetKeyPressed(KeyCode key)
    {
        switch (key)
        {
            // Keyboard
            case KeyCode.Space: return Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
            case KeyCode.LeftShift: return Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
            case KeyCode.RightShift: return Keyboard.current != null && Keyboard.current.rightShiftKey.isPressed;
            case KeyCode.LeftControl: return Keyboard.current != null && Keyboard.current.leftCtrlKey.isPressed;
            case KeyCode.RightControl: return Keyboard.current != null && Keyboard.current.rightCtrlKey.isPressed;
            case KeyCode.LeftAlt: return Keyboard.current != null && Keyboard.current.leftAltKey.isPressed;
            case KeyCode.RightAlt: return Keyboard.current != null && Keyboard.current.rightAltKey.isPressed;
            case KeyCode.Tab: return Keyboard.current != null && Keyboard.current.tabKey.isPressed;
            case KeyCode.Escape: return Keyboard.current != null && Keyboard.current.escapeKey.isPressed;
            case KeyCode.Return: return Keyboard.current != null && Keyboard.current.enterKey.isPressed;

            case KeyCode.W: return Keyboard.current != null && Keyboard.current.wKey.isPressed;
            case KeyCode.A: return Keyboard.current != null && Keyboard.current.aKey.isPressed;
            case KeyCode.S: return Keyboard.current != null && Keyboard.current.sKey.isPressed;
            case KeyCode.D: return Keyboard.current != null && Keyboard.current.dKey.isPressed;
            case KeyCode.Q: return Keyboard.current != null && Keyboard.current.qKey.isPressed;
            case KeyCode.E: return Keyboard.current != null && Keyboard.current.eKey.isPressed;
            case KeyCode.R: return Keyboard.current != null && Keyboard.current.rKey.isPressed;
            case KeyCode.F: return Keyboard.current != null && Keyboard.current.fKey.isPressed;
            case KeyCode.C: return Keyboard.current != null && Keyboard.current.cKey.isPressed;
            case KeyCode.V: return Keyboard.current != null && Keyboard.current.vKey.isPressed;
            case KeyCode.X: return Keyboard.current != null && Keyboard.current.xKey.isPressed;
            case KeyCode.Z: return Keyboard.current != null && Keyboard.current.zKey.isPressed;

            // Mouse
            case KeyCode.Mouse0: return Mouse.current != null && Mouse.current.leftButton.isPressed;
            case KeyCode.Mouse1: return Mouse.current != null && Mouse.current.rightButton.isPressed;
            case KeyCode.Mouse2: return Mouse.current != null && Mouse.current.middleButton.isPressed;

            default: return false;
        }
    }

    private bool GetKeyDownThisFrame(KeyCode key)
    {
        switch (key)
        {
            // Keyboard
            case KeyCode.Space: return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
            case KeyCode.LeftShift: return Keyboard.current != null && Keyboard.current.leftShiftKey.wasPressedThisFrame;
            case KeyCode.RightShift: return Keyboard.current != null && Keyboard.current.rightShiftKey.wasPressedThisFrame;
            case KeyCode.LeftControl: return Keyboard.current != null && Keyboard.current.leftCtrlKey.wasPressedThisFrame;
            case KeyCode.RightControl: return Keyboard.current != null && Keyboard.current.rightCtrlKey.wasPressedThisFrame;
            case KeyCode.LeftAlt: return Keyboard.current != null && Keyboard.current.leftAltKey.wasPressedThisFrame;
            case KeyCode.RightAlt: return Keyboard.current != null && Keyboard.current.rightAltKey.wasPressedThisFrame;
            case KeyCode.Tab: return Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame;
            case KeyCode.Escape: return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            case KeyCode.Return: return Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame;

            case KeyCode.W: return Keyboard.current != null && Keyboard.current.wKey.wasPressedThisFrame;
            case KeyCode.A: return Keyboard.current != null && Keyboard.current.aKey.wasPressedThisFrame;
            case KeyCode.S: return Keyboard.current != null && Keyboard.current.sKey.wasPressedThisFrame;
            case KeyCode.D: return Keyboard.current != null && Keyboard.current.dKey.wasPressedThisFrame;
            case KeyCode.Q: return Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame;
            case KeyCode.E: return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
            case KeyCode.R: return Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
            case KeyCode.F: return Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
            case KeyCode.C: return Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame;
            case KeyCode.V: return Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame;
            case KeyCode.X: return Keyboard.current != null && Keyboard.current.xKey.wasPressedThisFrame;
            case KeyCode.Z: return Keyboard.current != null && Keyboard.current.zKey.wasPressedThisFrame;

            // Mouse
            case KeyCode.Mouse0: return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            case KeyCode.Mouse1: return Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
            case KeyCode.Mouse2: return Mouse.current != null && Mouse.current.middleButton.wasPressedThisFrame;

            default: return false;
        }
    }

    private bool GetKeyUpThisFrame(KeyCode key)
    {
        switch (key)
        {
            // Keyboard
            case KeyCode.Space: return Keyboard.current != null && Keyboard.current.spaceKey.wasReleasedThisFrame;
            case KeyCode.LeftShift: return Keyboard.current != null && Keyboard.current.leftShiftKey.wasReleasedThisFrame;
            case KeyCode.RightShift: return Keyboard.current != null && Keyboard.current.rightShiftKey.wasReleasedThisFrame;
            case KeyCode.LeftControl: return Keyboard.current != null && Keyboard.current.leftCtrlKey.wasReleasedThisFrame;
            case KeyCode.RightControl: return Keyboard.current != null && Keyboard.current.rightCtrlKey.wasReleasedThisFrame;
            case KeyCode.LeftAlt: return Keyboard.current != null && Keyboard.current.leftAltKey.wasReleasedThisFrame;
            case KeyCode.RightAlt: return Keyboard.current != null && Keyboard.current.rightAltKey.wasReleasedThisFrame;
            case KeyCode.Tab: return Keyboard.current != null && Keyboard.current.tabKey.wasReleasedThisFrame;
            case KeyCode.Escape: return Keyboard.current != null && Keyboard.current.escapeKey.wasReleasedThisFrame;
            case KeyCode.Return: return Keyboard.current != null && Keyboard.current.enterKey.wasReleasedThisFrame;

            case KeyCode.W: return Keyboard.current != null && Keyboard.current.wKey.wasReleasedThisFrame;
            case KeyCode.A: return Keyboard.current != null && Keyboard.current.aKey.wasReleasedThisFrame;
            case KeyCode.S: return Keyboard.current != null && Keyboard.current.sKey.wasReleasedThisFrame;
            case KeyCode.D: return Keyboard.current != null && Keyboard.current.dKey.wasReleasedThisFrame;
            case KeyCode.Q: return Keyboard.current != null && Keyboard.current.qKey.wasReleasedThisFrame;
            case KeyCode.E: return Keyboard.current != null && Keyboard.current.eKey.wasReleasedThisFrame;
            case KeyCode.R: return Keyboard.current != null && Keyboard.current.rKey.wasReleasedThisFrame;
            case KeyCode.F: return Keyboard.current != null && Keyboard.current.fKey.wasReleasedThisFrame;
            case KeyCode.C: return Keyboard.current != null && Keyboard.current.cKey.wasReleasedThisFrame;
            case KeyCode.V: return Keyboard.current != null && Keyboard.current.vKey.wasReleasedThisFrame;
            case KeyCode.X: return Keyboard.current != null && Keyboard.current.xKey.wasReleasedThisFrame;
            case KeyCode.Z: return Keyboard.current != null && Keyboard.current.zKey.wasReleasedThisFrame;

            // Mouse
            case KeyCode.Mouse0: return Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame;
            case KeyCode.Mouse1: return Mouse.current != null && Mouse.current.rightButton.wasReleasedThisFrame;
            case KeyCode.Mouse2: return Mouse.current != null && Mouse.current.middleButton.wasReleasedThisFrame;

            default: return false;
        }
    }

    #endregion
}

#if UNITY_EDITOR
[CustomEditor(typeof(FirstPersonController)), InitializeOnLoadAttribute]
public class FirstPersonControllerEditor : Editor
{
    FirstPersonController fpc;
    SerializedObject SerFPC;

    private void OnEnable()
    {
        fpc = (FirstPersonController)target;
        SerFPC = new SerializedObject(fpc);
    }

    public override void OnInspectorGUI()
    {
        SerFPC.Update();

        EditorGUILayout.Space();
        GUILayout.Label("Modular First Person Controller", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 16 });
        GUILayout.Label("By Jess Case", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Normal, fontSize = 12 });
        GUILayout.Label("version 1.0.2", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Normal, fontSize = 12 });
        EditorGUILayout.Space();

        #region Camera Setup

        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        GUILayout.Label("Camera Setup", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 13 }, GUILayout.ExpandWidth(true));
        EditorGUILayout.Space();

        fpc.playerCamera = (Camera)EditorGUILayout.ObjectField(new GUIContent("Camera", "Camera attached to the controller."), fpc.playerCamera, typeof(Camera), true);
        fpc.fov = EditorGUILayout.Slider(new GUIContent("Field of View", "The camera’s view angle. Changes the player camera directly."), fpc.fov, fpc.zoomFOV, 179f);
        fpc.cameraCanMove = EditorGUILayout.ToggleLeft(new GUIContent("Enable Camera Rotation", "Determines if the camera is allowed to move."), fpc.cameraCanMove);

        GUI.enabled = fpc.cameraCanMove;
        fpc.invertCamera = EditorGUILayout.ToggleLeft(new GUIContent("Invert Camera Rotation", "Inverts the up and down movement of the camera."), fpc.invertCamera);
        fpc.mouseSensitivity = EditorGUILayout.Slider(new GUIContent("Look Sensitivity", "Determines how sensitive the mouse movement is."), fpc.mouseSensitivity, .1f, 10f);
        fpc.maxLookAngle = EditorGUILayout.Slider(new GUIContent("Max Look Angle", "Determines the max and min angle the player camera is able to look."), fpc.maxLookAngle, 40, 90);
        GUI.enabled = true;

        fpc.lockCursor = EditorGUILayout.ToggleLeft(new GUIContent("Lock and Hide Cursor", "Turns off the cursor visibility and locks it to the middle of the screen."), fpc.lockCursor);

        fpc.crosshair = EditorGUILayout.ToggleLeft(new GUIContent("Auto Crosshair", "Determines if the basic crosshair will be turned on, and sets is to the center of the screen."), fpc.crosshair);

        if (fpc.crosshair)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(new GUIContent("Crosshair Image", "Sprite to use as the crosshair."));
            fpc.crosshairImage = (Sprite)EditorGUILayout.ObjectField(fpc.crosshairImage, typeof(Sprite), false);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            fpc.crosshairColor = EditorGUILayout.ColorField(new GUIContent("Crosshair Color", "Determines the color of the crosshair."), fpc.crosshairColor);
            EditorGUILayout.EndHorizontal();
            EditorGUI.indentLevel--;
        }

        EditorGUILayout.Space();

        #region Camera Zoom Setup

        GUILayout.Label("Zoom", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold, fontSize = 13 }, GUILayout.ExpandWidth(true));

        fpc.enableZoom = EditorGUILayout.ToggleLeft(new GUIContent("Enable Zoom", "Determines if the player is able to zoom in while playing."), fpc.enableZoom);

        GUI.enabled = fpc.enableZoom;
        fpc.holdToZoom = EditorGUILayout.ToggleLeft(new GUIContent("Hold to Zoom", "Requires the player to hold the zoom key instead if pressing to zoom and unzoom."), fpc.holdToZoom);
        fpc.zoomKey = (KeyCode)EditorGUILayout.EnumPopup(new GUIContent("Zoom Key", "Determines what key is used to zoom."), fpc.zoomKey);
        fpc.zoomFOV = EditorGUILayout.Slider(new GUIContent("Zoom FOV", "Determines the field of view the camera zooms to."), fpc.zoomFOV, .1f, fpc.fov);
        fpc.zoomStepTime = EditorGUILayout.Slider(new GUIContent("Step Time", "Determines how fast the FOV transitions while zooming in."), fpc.zoomStepTime, .1f, 10f);
        GUI.enabled = true;

        #endregion

        #endregion

        #region Movement Setup

        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        GUILayout.Label("Movement Setup", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 13 }, GUILayout.ExpandWidth(true));
        EditorGUILayout.Space();

        fpc.playerCanMove = EditorGUILayout.ToggleLeft(new GUIContent("Enable Player Movement", "Determines if the player is allowed to move."), fpc.playerCanMove);

        GUI.enabled = fpc.playerCanMove;
        fpc.walkSpeed = EditorGUILayout.Slider(new GUIContent("Walk Speed", "Determines how fast the player will move while walking."), fpc.walkSpeed, .1f, fpc.sprintSpeed);
        GUI.enabled = true;

        EditorGUILayout.Space();

        #region Sprint

        GUILayout.Label("Sprint", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold, fontSize = 13 }, GUILayout.ExpandWidth(true));

        fpc.enableSprint = EditorGUILayout.ToggleLeft(new GUIContent("Enable Sprint", "Determines if the player is allowed to sprint."), fpc.enableSprint);

        GUI.enabled = fpc.enableSprint;
        fpc.unlimitedSprint = EditorGUILayout.ToggleLeft(new GUIContent("Unlimited Sprint", "Determines if 'Sprint Duration' is enabled. Turning this on will allow for unlimited sprint."), fpc.unlimitedSprint);
        fpc.sprintKey = (KeyCode)EditorGUILayout.EnumPopup(new GUIContent("Sprint Key", "Determines what key is used to sprint."), fpc.sprintKey);
        fpc.sprintSpeed = EditorGUILayout.Slider(new GUIContent("Sprint Speed", "Determines how fast the player will move while sprinting."), fpc.sprintSpeed, fpc.walkSpeed, 20f);

        fpc.sprintDuration = EditorGUILayout.Slider(new GUIContent("Sprint Duration", "Determines how long the player can sprint while unlimited sprint is disabled."), fpc.sprintDuration, 1f, 20f);
        fpc.sprintCooldown = EditorGUILayout.Slider(new GUIContent("Sprint Cooldown", "Determines how long the recovery time is when the player runs out of sprint."), fpc.sprintCooldown, .1f, fpc.sprintDuration);

        fpc.sprintFOV = EditorGUILayout.Slider(new GUIContent("Sprint FOV", "Determines the field of view the camera changes to while sprinting."), fpc.sprintFOV, fpc.fov, 179f);
        fpc.sprintFOVStepTime = EditorGUILayout.Slider(new GUIContent("Step Time", "Determines how fast the FOV transitions while sprinting."), fpc.sprintFOVStepTime, .1f, 20f);

        fpc.useSprintBar = EditorGUILayout.ToggleLeft(new GUIContent("Use Sprint Bar", "Determines if the default sprint bar will appear on screen."), fpc.useSprintBar);

        if (fpc.useSprintBar)
        {
            EditorGUI.indentLevel++;

            EditorGUILayout.BeginHorizontal();
            fpc.hideBarWhenFull = EditorGUILayout.ToggleLeft(new GUIContent("Hide Full Bar", "Hides the sprint bar when sprint duration is full, and fades the bar in when sprinting. Disabling this will leave the bar on screen at all times when the sprint bar is enabled."), fpc.hideBarWhenFull);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(new GUIContent("Bar BG", "Object to be used as sprint bar background."));
            fpc.sprintBarBG = (Image)EditorGUILayout.ObjectField(fpc.sprintBarBG, typeof(Image), true);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(new GUIContent("Bar", "Object to be used as sprint bar foreground."));
            fpc.sprintBar = (Image)EditorGUILayout.ObjectField(fpc.sprintBar, typeof(Image), true);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            fpc.sprintBarWidthPercent = EditorGUILayout.Slider(new GUIContent("Bar Width", "Determines the width of the sprint bar."), fpc.sprintBarWidthPercent, .1f, .5f);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            fpc.sprintBarHeightPercent = EditorGUILayout.Slider(new GUIContent("Bar Height", "Determines the height of the sprint bar."), fpc.sprintBarHeightPercent, .001f, .025f);
            EditorGUILayout.EndHorizontal();

            EditorGUI.indentLevel--;
        }
        GUI.enabled = true;

        EditorGUILayout.Space();

        #endregion

        #region Jump

        GUILayout.Label("Jump", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold, fontSize = 13 }, GUILayout.ExpandWidth(true));

        fpc.enableJump = EditorGUILayout.ToggleLeft(new GUIContent("Enable Jump", "Determines if the player is allowed to jump."), fpc.enableJump);

        GUI.enabled = fpc.enableJump;
        fpc.jumpKey = (KeyCode)EditorGUILayout.EnumPopup(new GUIContent("Jump Key", "Determines what key is used to jump."), fpc.jumpKey);
        fpc.jumpPower = EditorGUILayout.Slider(new GUIContent("Jump Power", "Determines how high the player will jump."), fpc.jumpPower, .1f, 20f);
        GUI.enabled = true;

        EditorGUILayout.Space();

        #endregion

        #region Crouch

        GUILayout.Label("Crouch", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold, fontSize = 13 }, GUILayout.ExpandWidth(true));

        fpc.enableCrouch = EditorGUILayout.ToggleLeft(new GUIContent("Enable Crouch", "Determines if the player is allowed to crouch."), fpc.enableCrouch);

        GUI.enabled = fpc.enableCrouch;
        fpc.holdToCrouch = EditorGUILayout.ToggleLeft(new GUIContent("Hold To Crouch", "Requires the player to hold the crouch key instead if pressing to crouch and uncrouch."), fpc.holdToCrouch);
        fpc.crouchKey = (KeyCode)EditorGUILayout.EnumPopup(new GUIContent("Crouch Key", "Determines what key is used to crouch."), fpc.crouchKey);
        fpc.crouchHeight = EditorGUILayout.Slider(new GUIContent("Crouch Height", "Determines the y scale of the player object when crouched."), fpc.crouchHeight, .1f, 1);
        fpc.speedReduction = EditorGUILayout.Slider(new GUIContent("Speed Reduction", "Determines the percent 'Walk Speed' is reduced by. 1 being no reduction, and .5 being half."), fpc.speedReduction, .1f, 1);
        GUI.enabled = true;

        #endregion

        #endregion

        #region Head Bob

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        GUILayout.Label("Head Bob Setup", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 13 }, GUILayout.ExpandWidth(true));
        EditorGUILayout.Space();

        fpc.enableHeadBob = EditorGUILayout.ToggleLeft(new GUIContent("Enable Head Bob", "Determines if the camera will bob while the player is walking."), fpc.enableHeadBob);

        GUI.enabled = fpc.enableHeadBob;
        fpc.joint = (Transform)EditorGUILayout.ObjectField(new GUIContent("Camera Joint", "Joint object position is moved while head bob is active."), fpc.joint, typeof(Transform), true);
        fpc.bobSpeed = EditorGUILayout.Slider(new GUIContent("Speed", "Determines how often a bob rotation is completed."), fpc.bobSpeed, 1, 20);
        fpc.bobAmount = EditorGUILayout.Vector3Field(new GUIContent("Bob Amount", "Determines the amount the joint moves in both directions on every axes."), fpc.bobAmount);
        GUI.enabled = true;

        #endregion
        EditorGUILayout.Space();
        GUILayout.Label("Flashlight", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold, fontSize = 13 });

        fpc.flashlight = (Light)EditorGUILayout.ObjectField(new GUIContent("Flashlight", "Light object to toggle"), fpc.flashlight, typeof(Light), true);
        fpc.flashlightKey = (KeyCode)EditorGUILayout.EnumPopup(new GUIContent("Flashlight Key", "Key used to toggle flashlight"), fpc.flashlightKey);

        if (GUI.changed)
        {
            EditorUtility.SetDirty(fpc);
            Undo.RecordObject(fpc, "FPC Change");
            SerFPC.ApplyModifiedProperties();
        }
    }

} 

#endif