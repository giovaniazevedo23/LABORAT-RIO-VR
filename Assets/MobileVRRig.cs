using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Sistema do Viajante Espacial & Câmera de Observação estilo Universe Sandbox para o COSMOS VR:
/// - Modo Órbita 360° ao redor de qualquer astro selecionado (zoom suave + giro livre ao redor do planeta!).
/// - Clique/toque direto em qualquer astro 3D para selecioná-lo imediatamente (duplo toque foca a câmera!).
/// - Voo Espacial 3D livre pelo Analógico Esquerdo / WASD + Giroscópio 360° em VR.
/// </summary>
public class MobileVRRig : MonoBehaviour
{
    public static MobileVRRig Instance { get; private set; }

    [Header("Modo de Exibição (Tela Dividida Estereoscópica VR — 2 Olhos)")]
    public bool isSplitScreenVR = true;

    [Range(0.050f, 0.075f)]
    public float interpupillaryDistance = 0.064f;

    [Range(60f, 95f)]
    public float fieldOfView = 68f;

    [Header("Rastreamento de Cabeça 360° & Observação Orbital")]
    public bool useGyroscope = true;
    public float mouseSensitivity = 2.4f;
    public float gamepadLookSensitivity = 80f;

    [Header("Voo Espacial 3D")]
    public float flightSpeed = 30.0f;
    public float turnSpeed = 68f;

    [Header("Referências")]
    public Transform headPivot;
    public Camera leftEyeCamera;
    public Camera rightEyeCamera;
    public Transform weaponMountPoint;
    public GameObject gazeReticleObj;

    private bool firstGyroCalibrated = false;
    private float recenterYawOffset = 0f;
    private float manualYaw = 0f;
    private float manualPitch = 22f;

    // Câmera Orbital estilo Universe Sandbox (ao redor do astro focado!)
    private float orbitYaw = 25f;
    private float orbitPitch = 20f;
    private float orbitZoomMult = 1.0f;
    private float lastBodyClickTime = -10f;
    private CelestialBody lastClickedBody;

    private Texture2D dividerTexture;
    private float nextDpadInputTime = 0f;
    private float nextHoldRepeatTime = 0f;
    private bool prevLeftTriggerDown = false;
    private bool prevRightTriggerDown = false;
    private float lastComboResetTime = -10f;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        isSplitScreenVR = true;

        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        ConfigureOrientation();
        PurgeNonCosmosObjectsAtRuntime();

        SetupRigHierarchy();
        CreateDividerTexture();
    }

    private void Start()
    {
        InitializeSensors();
        DisableLegacyWeapons();
        PurgeNonCosmosObjectsAtRuntime();
        ApplyStereoMode(true);
        ResetTravelerVantagePoint();
    }

    public void ResetOrbitInspectAngles()
    {
        orbitYaw = 28f;
        orbitPitch = 18f;
        orbitZoomMult = 1.0f;
    }

    public void ResetTravelerVantagePoint()
    {
        ApplyVantagePointForMode(CosmicScenarioPreset.Scenario1_SunEarthMoon, CosmicCameraMode.Overview);
    }

    public void ResetTravelerVantagePointForScenario(CosmicScenarioPreset preset)
    {
        ApplyVantagePointForMode(preset, CosmicCameraMode.Overview);
    }

    public void ApplyVantagePointForMode(CosmicScenarioPreset preset, CosmicCameraMode mode)
    {
        transform.rotation = Quaternion.identity;
        manualYaw = 0f;

        if (preset == CosmicScenarioPreset.Scenario1_SunEarthMoon)
        {
            transform.position = new Vector3(0f, 15.0f, -38.0f);
            manualPitch = 22f;
        }
        else if (mode == CosmicCameraMode.InnerSystem)
        {
            transform.position = new Vector3(0f, 19.0f, -42.0f);
            manualPitch = 24f;
        }
        else
        {
            // Enquadra os 8 Planetas do Sistema Solar (Mercúrio a Netuno, com Júpiter, Saturno, Urano e Netuno em destaque!)
            transform.position = new Vector3(0f, 42.0f, -94.0f);
            manualPitch = 25f;
        }
    }

    private void PurgeNonCosmosObjectsAtRuntime()
    {
        LabVR_HUDBuilder.PurgeAllLegacyStructures();

        var allRenderers = FindObjectsByType<LineRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var lr in allRenderers)
        {
            if (lr == null) continue;
            if (lr.GetComponent<TrajectoryPredictor>() != null || lr.gameObject.name.Contains("arma") || lr.gameObject.name.Contains("Controlador"))
            {
                lr.positionCount = 0;
                lr.enabled = false;
            }
        }

        var allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var c in allCanvases)
        {
            if (c == null) continue;
            if (c.gameObject.name != "Visor_Cosmico_Astronomia") Destroy(c.gameObject);
        }
    }

    private void DisableLegacyWeapons()
    {
        var arma = GameObject.Find("arma3d");
        if (arma != null) arma.SetActive(false);
        if (weaponMountPoint != null) weaponMountPoint.gameObject.SetActive(false);
    }

    private void ConfigureOrientation()
    {
        Screen.orientation = ScreenOrientation.AutoRotation;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
    }

    private void InitializeSensors()
    {
        if (AttitudeSensor.current != null) InputSystem.EnableDevice(AttitudeSensor.current);
        if (SystemInfo.supportsGyroscope && Input.gyro != null)
        {
            Input.gyro.enabled = true;
            Input.gyro.updateInterval = 0.0167f;
        }
    }

    public void SetupRigHierarchy()
    {
        if (headPivot == null)
        {
            Transform existingHead = transform.Find("MobileVR_Head");
            if (existingHead != null) headPivot = existingHead;
            else
            {
                GameObject headObj = new GameObject("MobileVR_Head");
                headObj.transform.SetParent(transform, false);
                headObj.transform.localPosition = new Vector3(0f, 1.60f, 0f);
                headPivot = headObj.transform;
            }
        }

        if (leftEyeCamera == null)
        {
            Transform existingLeft = headPivot.Find("Camera_LeftEye");
            if (existingLeft != null) leftEyeCamera = existingLeft.GetComponent<Camera>();
            else
            {
                Camera main = Camera.main;
                if (main != null && main.transform.parent != headPivot)
                {
                    main.gameObject.name = "Camera_LeftEye";
                    main.transform.SetParent(headPivot, false);
                    leftEyeCamera = main;
                }
                else
                {
                    GameObject leftObj = new GameObject("Camera_LeftEye");
                    leftObj.transform.SetParent(headPivot, false);
                    leftEyeCamera = leftObj.AddComponent<Camera>();
                }
            }
        }

        if (rightEyeCamera == null)
        {
            Transform existingRight = headPivot.Find("Camera_RightEye");
            if (existingRight != null) rightEyeCamera = existingRight.GetComponent<Camera>();
            else
            {
                GameObject rightObj = new GameObject("Camera_RightEye");
                rightObj.transform.SetParent(headPivot, false);
                rightEyeCamera = rightObj.AddComponent<Camera>();
            }
        }

        ConfigureCameras();

        if (gazeReticleObj == null)
        {
            Transform existingReticle = headPivot.Find("GazeReticle_3D");
            if (existingReticle != null) gazeReticleObj = existingReticle.gameObject;
            else Build3DGazeReticle();
        }
    }

    private void ConfigureCameras()
    {
        float halfIPD = interpupillaryDistance * 0.5f;
        Color deepSpaceBg = new Color(0.008f, 0.012f, 0.032f, 1f);

        if (leftEyeCamera != null)
        {
            leftEyeCamera.transform.localPosition = isSplitScreenVR ? new Vector3(-halfIPD, 0f, 0f) : Vector3.zero;
            leftEyeCamera.transform.localRotation = Quaternion.identity;
            leftEyeCamera.fieldOfView = fieldOfView;
            leftEyeCamera.nearClipPlane = 0.05f;
            leftEyeCamera.farClipPlane = 1100f;
            leftEyeCamera.tag = "MainCamera";
            leftEyeCamera.clearFlags = CameraClearFlags.SolidColor;
            leftEyeCamera.backgroundColor = deepSpaceBg;
            leftEyeCamera.depth = 0;

            var trackedPose = leftEyeCamera.GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
            if (trackedPose != null) { if (Application.isPlaying) Destroy(trackedPose); else DestroyImmediate(trackedPose); }
            if (leftEyeCamera.GetComponent<AudioListener>() == null) leftEyeCamera.gameObject.AddComponent<AudioListener>();
            var urpLeft = leftEyeCamera.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (urpLeft == null) urpLeft = leftEyeCamera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            urpLeft.allowXRRendering = false;
        }

        if (rightEyeCamera != null)
        {
            rightEyeCamera.transform.localPosition = new Vector3(halfIPD, 0f, 0f);
            rightEyeCamera.transform.localRotation = Quaternion.identity;
            rightEyeCamera.fieldOfView = fieldOfView;
            rightEyeCamera.nearClipPlane = 0.05f;
            rightEyeCamera.farClipPlane = 1100f;
            rightEyeCamera.clearFlags = CameraClearFlags.SolidColor;
            rightEyeCamera.backgroundColor = deepSpaceBg;
            rightEyeCamera.depth = 0;

            var trackedPose = rightEyeCamera.GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
            if (trackedPose != null) { if (Application.isPlaying) Destroy(trackedPose); else DestroyImmediate(trackedPose); }
            var audio = rightEyeCamera.GetComponent<AudioListener>();
            if (audio != null) { if (Application.isPlaying) Destroy(audio); else DestroyImmediate(audio); }
            var urpRight = rightEyeCamera.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (urpRight == null) urpRight = rightEyeCamera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            urpRight.allowXRRendering = false;
        }
    }

    public void ApplyStereoMode(bool enableSplitScreen)
    {
        isSplitScreenVR = enableSplitScreen;
        if (isSplitScreenVR)
        {
            if (leftEyeCamera != null) { leftEyeCamera.enabled = true; leftEyeCamera.transform.localPosition = new Vector3(-interpupillaryDistance * 0.5f, 0f, 0f); leftEyeCamera.rect = new Rect(0f, 0f, 0.5f, 1f); }
            if (rightEyeCamera != null) { rightEyeCamera.enabled = true; rightEyeCamera.transform.localPosition = new Vector3(interpupillaryDistance * 0.5f, 0f, 0f); rightEyeCamera.rect = new Rect(0.5f, 0f, 0.5f, 1f); }
        }
        else
        {
            if (leftEyeCamera != null) { leftEyeCamera.enabled = true; leftEyeCamera.transform.localPosition = Vector3.zero; leftEyeCamera.rect = new Rect(0f, 0f, 1f, 1f); }
            if (rightEyeCamera != null) rightEyeCamera.enabled = false;
        }

        if (CosmicSandboxHUD.Instance != null)
            CosmicSandboxHUD.Instance.ApplyStereoHUDMode(isSplitScreenVR);
    }

    public void ToggleStereoMode() => ApplyStereoMode(!isSplitScreenVR);

    private void Update()
    {
        bool isSimActive = CosmicSandboxHUD.Instance == null || CosmicSandboxHUD.Instance.appState == CosmicAppState.ActiveSimulation;
        if (gazeReticleObj != null && gazeReticleObj.activeSelf != isSimActive)
            gazeReticleObj.SetActive(isSimActive);

        if (!isSimActive)
        {
            HandleHeadTracking();
            return;
        }

        CosmicNBodySimulator sim = CosmicNBodySimulator.Instance;
        bool isOrbitingPlanet = sim != null && sim.cameraMode == CosmicCameraMode.FollowSelected && sim.selectedBody != null;

        if (isOrbitingPlanet)
        {
            HandleUniverseSandboxOrbitCamera(sim.selectedBody);
        }
        else
        {
            HandleHeadTracking();
            HandleSpaceFlightLocomotion();
        }

        HandleDirectPlanetClickSelection();
        HandleGazeAstroInspection();
        HandleScenarioControls();
    }

    /// <summary>
    /// Câmera Orbital 360° estilo Universe Sandbox: orbita suavemente ao redor do astro selecionado,
    /// permitindo girar em torno dele (Mouse direito / Stick direito / Q-E) e dar Zoom (Scroll / Stick esq. Y / W-S)!
    /// </summary>
    private void HandleUniverseSandboxOrbitCamera(CelestialBody target)
    {
        if (headPivot == null || target == null) return;

        // Giro ao redor do astro
        if (Mouse.current != null && Mouse.current.rightButton.isPressed)
        {
            Vector2 delta = Mouse.current.delta.ReadValue();
            orbitYaw += delta.x * mouseSensitivity * 0.14f;
            orbitPitch = Mathf.Clamp(orbitPitch - delta.y * mouseSensitivity * 0.12f, -72f, 75f);
        }
        if (Gamepad.current != null)
        {
            Vector2 rs = Gamepad.current.rightStick.ReadValue();
            if (rs.sqrMagnitude > 0.04f)
            {
                orbitYaw += rs.x * 85f * Time.deltaTime;
                orbitPitch = Mathf.Clamp(orbitPitch - rs.y * 65f * Time.deltaTime, -72f, 75f);
            }
            Vector2 ls = Gamepad.current.leftStick.ReadValue();
            if (Mathf.Abs(ls.y) > 0.15f)
            {
                orbitZoomMult = Mathf.Clamp(orbitZoomMult - ls.y * 0.9f * Time.deltaTime, 0.45f, 3.8f);
            }
        }
        if (Keyboard.current != null)
        {
            if (Keyboard.current.qKey.isPressed) orbitYaw -= 65f * Time.deltaTime;
            if (Keyboard.current.eKey.isPressed) orbitYaw += 65f * Time.deltaTime;
            if (Keyboard.current.wKey.isPressed) orbitZoomMult = Mathf.Clamp(orbitZoomMult - 0.85f * Time.deltaTime, 0.45f, 3.8f);
            if (Keyboard.current.sKey.isPressed) orbitZoomMult = Mathf.Clamp(orbitZoomMult + 0.85f * Time.deltaTime, 0.45f, 3.8f);
        }
        if (Mouse.current != null)
        {
            float scrollY = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scrollY) > 0.01f)
                orbitZoomMult = Mathf.Clamp(orbitZoomMult - scrollY * 0.0015f, 0.45f, 3.8f);
        }

        // Posiciona suavemente em órbita ao redor do astro selecionado
        float baseDist = Mathf.Max(target.radius * 4.4f + 2.4f, 3.6f) * orbitZoomMult;
        Quaternion rot = Quaternion.Euler(orbitPitch, orbitYaw, 0f);
        Vector3 desiredCamPos = target.transform.position + rot * new Vector3(0f, 0f, -baseDist);
        Vector3 desiredRigPos = desiredCamPos - new Vector3(0f, 1.60f, 0f);

        transform.position = Vector3.Lerp(transform.position, desiredRigPos, Time.deltaTime * 8.5f);
        Vector3 lookDir = target.transform.position - headPivot.position;
        if (lookDir.sqrMagnitude > 0.001f)
        {
            Quaternion lookRot = Quaternion.LookRotation(lookDir.normalized);
            headPivot.rotation = Quaternion.Slerp(headPivot.rotation, lookRot, Time.deltaTime * 10f);
        }
    }

    /// <summary>
    /// Clique ou toque direto em qualquer astro 3D seleciona-o no Inspetor (e duplo toque foca a Câmera Orbital 360°!).
    /// </summary>
    private void HandleDirectPlanetClickSelection()
    {
        if (leftEyeCamera == null || CosmicNBodySimulator.Instance == null) return;

        bool clicked = false;
        Vector2 screenPos = Vector2.zero;

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            clicked = true;
            screenPos = Mouse.current.position.ReadValue();
        }
        else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(Touchscreen.current.primaryTouch.touchId.ReadValue())) return;
            clicked = true;
            screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
        }

        if (!clicked) return;

        Camera pickCam = (isSplitScreenVR && rightEyeCamera != null && rightEyeCamera.enabled && screenPos.x > Screen.width * 0.5f)
            ? rightEyeCamera
            : leftEyeCamera;
        Ray ray = pickCam.ScreenPointToRay(screenPos);
        if (Physics.SphereCast(ray, 1.15f, out RaycastHit hit, 500f))
        {
            CelestialBody body = hit.collider.GetComponentInParent<CelestialBody>();
            if (body != null && body.bodyType != CelestialBodyType.Debris && body.bodyType != CelestialBodyType.SupernovaNebula)
            {
                bool isDoubleClick = (body == lastClickedBody && Time.unscaledTime - lastBodyClickTime < 0.45f);
                lastClickedBody = body;
                lastBodyClickTime = Time.unscaledTime;
                CosmicNBodySimulator.Instance.SelectBodyExplicit(body, focusCamera: isDoubleClick);
            }
        }
    }

    private void HandleSpaceFlightLocomotion()
    {
        Vector2 moveInput = Vector2.zero;
        float verticalMove = 0f;

        if (Gamepad.current != null) moveInput = Gamepad.current.leftStick.ReadValue();
        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed) moveInput.y += 1f;
            if (Keyboard.current.sKey.isPressed) moveInput.y -= 1f;
            if (Keyboard.current.dKey.isPressed) moveInput.x += 1f;
            if (Keyboard.current.aKey.isPressed) moveInput.x -= 1f;
            if (Keyboard.current.pageUpKey.isPressed) verticalMove += 1f;
            if (Keyboard.current.pageDownKey.isPressed) verticalMove -= 1f;
        }
        if (Mouse.current != null)
        {
            float scrollY = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scrollY) > 0.01f) moveInput.y += Mathf.Sign(scrollY) * 1.4f;
        }

        if (moveInput.sqrMagnitude > 0.04f || Mathf.Abs(verticalMove) > 0.04f)
        {
            Transform refTrans = headPivot != null ? headPivot : transform;
            Vector3 flyDir = (refTrans.forward.normalized * moveInput.y + refTrans.right.normalized * moveInput.x + Vector3.up * verticalMove);
            if (flyDir.sqrMagnitude > 1f) flyDir.Normalize();

            Vector3 newPos = transform.position + (flyDir * (flightSpeed * Time.deltaTime));
            newPos.x = Mathf.Clamp(newPos.x, -280f, 280f);
            newPos.y = Mathf.Clamp(newPos.y, -160f, 160f);
            newPos.z = Mathf.Clamp(newPos.z, -280f, 280f);
            transform.position = newPos;
        }

        if (Gamepad.current != null)
        {
            Vector2 rightStick = Gamepad.current.rightStick.ReadValue();
            if (Mathf.Abs(rightStick.x) > 0.20f)
                transform.Rotate(Vector3.up, rightStick.x * turnSpeed * Time.deltaTime, Space.World);
        }
    }

    private void HandleHeadTracking()
    {
        if (headPivot == null) return;

        bool isRightClick = Mouse.current != null && Mouse.current.rightButton.isPressed;
        if (isRightClick)
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();
            manualYaw += mouseDelta.x * mouseSensitivity * 0.1f;
            manualPitch -= mouseDelta.y * mouseSensitivity * 0.1f;
        }

        if (Gamepad.current != null)
        {
            Vector2 rStick = Gamepad.current.rightStick.ReadValue();
            if (rStick.sqrMagnitude > 0.04f)
            {
                manualYaw += rStick.x * gamepadLookSensitivity * Time.deltaTime;
                manualPitch -= rStick.y * gamepadLookSensitivity * Time.deltaTime;
            }
        }

        if (Keyboard.current != null)
        {
            if (Keyboard.current.qKey.isPressed) manualYaw -= 50f * Time.deltaTime;
            if (Keyboard.current.eKey.isPressed) manualYaw += 50f * Time.deltaTime;
        }

        manualPitch = Mathf.Clamp(manualPitch, -85f, 85f);

        Quaternion attitude = Quaternion.identity;
        bool hasAttitude = false;

        if (AttitudeSensor.current != null)
        {
            if (!AttitudeSensor.current.enabled) InputSystem.EnableDevice(AttitudeSensor.current);
            Quaternion val = AttitudeSensor.current.attitude.ReadValue();
            if (val.x != 0f || val.y != 0f || val.z != 0f || val.w != 0f) { attitude = val; hasAttitude = true; }
        }
        if (!hasAttitude && SystemInfo.supportsGyroscope && Input.gyro != null)
        {
            if (!Input.gyro.enabled) { Input.gyro.enabled = true; Input.gyro.updateInterval = 0.0167f; }
            Quaternion val = Input.gyro.attitude;
            if (val.x != 0f || val.y != 0f || val.z != 0f || val.w != 0f) { attitude = val; hasAttitude = true; }
        }

        if (hasAttitude && useGyroscope)
        {
            Quaternion converted = new Quaternion(attitude.x, attitude.y, -attitude.z, -attitude.w);
            bool isLandscapeRight = (Screen.orientation == ScreenOrientation.LandscapeRight) || (Input.deviceOrientation == DeviceOrientation.LandscapeRight);
            Quaternion deviceRot = (isLandscapeRight ? Quaternion.Euler(90f, 0f, 180f) : Quaternion.Euler(90f, 0f, 0f)) * converted;
            if (!firstGyroCalibrated) { recenterYawOffset = -deviceRot.eulerAngles.y; firstGyroCalibrated = true; }
            headPivot.localRotation = Quaternion.Euler(0f, recenterYawOffset, 0f) * deviceRot * Quaternion.Euler(manualPitch, manualYaw, 0f);
        }
        else
        {
            headPivot.localRotation = Quaternion.Euler(manualPitch, manualYaw + recenterYawOffset, 0f);
        }
    }

    private void HandleGazeAstroInspection()
    {
        if (headPivot == null || CosmicNBodySimulator.Instance == null) return;
        Ray gazeRay = new Ray(headPivot.position, headPivot.forward);
        if (Physics.SphereCast(gazeRay, 1.35f, out RaycastHit hit, 340f))
        {
            CelestialBody body = hit.collider.GetComponentInParent<CelestialBody>();
            if (body != null && body.bodyType != CelestialBodyType.Debris && body.bodyType != CelestialBodyType.SupernovaNebula)
            {
                string mStr = CosmicNBodySimulator.FormatMassEarth(body.mass);
                CosmicSandboxHUD.Instance?.SetGazeTargetLabel(
                    $"Inspeção: <b>{body.bodyName}</b>  ·  Massa: <color=#60A5FA><b>{mStr}</b></color>  ·  Raio: <b>{body.nssdcRadiusEarth:F3} R_Terra</b>  ·  Achat.: {body.nssdcFlattening:F4}"
                );
                return;
            }
        }
        CosmicSandboxHUD.Instance?.SetGazeTargetLabel("");
    }

    private void HandleScenarioControls()
    {
        CosmicNBodySimulator sim = CosmicNBodySimulator.Instance;
        if (sim == null) return;

        bool hasGamepad = Gamepad.current != null;
        bool hasKeyboard = Keyboard.current != null;
        Transform viewT = headPivot != null ? headPivot : transform;

        // Leitura unificada de D-Pad (funciona em todos os controles Bluetooth/VR/Xbox/PS)
        bool dpadRight = false, dpadLeft = false, dpadUp = false, dpadDown = false;
        if (hasGamepad && Time.time > nextDpadInputTime)
        {
            Vector2 dpad = Gamepad.current.dpad.ReadValue();
            if (dpad.x > 0.5f || Gamepad.current.dpad.right.wasPressedThisFrame) { dpadRight = true; nextDpadInputTime = Time.time + 0.22f; }
            else if (dpad.x < -0.5f || Gamepad.current.dpad.left.wasPressedThisFrame) { dpadLeft = true; nextDpadInputTime = Time.time + 0.22f; }
            else if (dpad.y > 0.5f || Gamepad.current.dpad.up.wasPressedThisFrame) { dpadUp = true; nextDpadInputTime = Time.time + 0.24f; }
            else if (dpad.y < -0.5f || Gamepad.current.dpad.down.wasPressedThisFrame) { dpadDown = true; nextDpadInputTime = Time.time + 0.24f; }
        }
        if (hasKeyboard)
        {
            if (Keyboard.current.rightArrowKey.wasPressedThisFrame) dpadRight = true;
            if (Keyboard.current.leftArrowKey.wasPressedThisFrame) dpadLeft = true;
            if (Keyboard.current.upArrowKey.wasPressedThisFrame) dpadUp = true;
            if (Keyboard.current.downArrowKey.wasPressedThisFrame) dpadDown = true;
        }

        // [D-Pad ▼] / [Select/Back] / [Tecla T]: Abre ou Fecha o Painel de Teoria & Limites!
        bool toggleTheory = dpadDown ||
                            (hasGamepad && Gamepad.current.selectButton.wasPressedThisFrame) ||
                            Input.GetKeyDown(KeyCode.JoystickButton8) || Input.GetKeyDown(KeyCode.JoystickButton9) ||
                            (hasKeyboard && Keyboard.current.tKey.wasPressedThisFrame);
        if (toggleTheory)
        {
            CosmicSandboxHUD.Instance?.ToggleTheoryModal();
            return;
        }

        // [L3 (Clicar Analógico Esquerdo)] / [Tecla Z]: Zoom de Leitura nos Textos Informativos!
        if ((hasGamepad && Gamepad.current.leftStickButton.wasPressedThisFrame) || (hasKeyboard && Keyboard.current.zKey.wasPressedThisFrame))
        {
            CosmicSandboxHUD.Instance?.CycleReadingZoom();
            return;
        }

        // [Botão B] / [Esc]: Fecha o Painel de Teoria se aberto, ou volta aos Cenários
        bool btnB = (hasGamepad && Gamepad.current.buttonEast.wasPressedThisFrame) || Input.GetKeyDown(KeyCode.JoystickButton1) ||
                    (hasKeyboard && (Keyboard.current.cKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame));
        if (btnB)
        {
            if (CosmicSandboxHUD.Instance != null && CosmicSandboxHUD.Instance.IsTheoryModalOpen)
            {
                CosmicSandboxHUD.Instance.SetTheoryModalOpen(false);
                return;
            }
            CosmicSandboxHUD.Instance?.FlashButtonCard(5);
            CosmicSandboxHUD.Instance?.SetAppState(CosmicAppState.PhaseSelectScreen);
            return;
        }

        // Enquanto o Painel de Teoria estiver aberto: [A/RB] Zoom +, [X/LB] Zoom -, [◄/►] Focar Coluna, [Analógico] Rolar!
        if (CosmicSandboxHUD.Instance != null && CosmicSandboxHUD.Instance.IsTheoryModalOpen)
        {
            bool zIn = (hasGamepad && (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.rightShoulder.wasPressedThisFrame)) ||
                       Input.GetKeyDown(KeyCode.JoystickButton0) || (hasKeyboard && (Keyboard.current.equalsKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame));
            bool zOut = (hasGamepad && (Gamepad.current.buttonWest.wasPressedThisFrame || Gamepad.current.leftShoulder.wasPressedThisFrame)) ||
                        Input.GetKeyDown(KeyCode.JoystickButton2) || (hasKeyboard && (Keyboard.current.minusKey.wasPressedThisFrame || Keyboard.current.xKey.wasPressedThisFrame));
            if (zIn) CosmicSandboxHUD.Instance.AdjustTheoryModalZoom(+0.25f);
            if (zOut) CosmicSandboxHUD.Instance.AdjustTheoryModalZoom(-0.25f);
            if (dpadLeft) CosmicSandboxHUD.Instance.StepTheoryFocusColumn(-1);
            if (dpadRight) CosmicSandboxHUD.Instance.StepTheoryFocusColumn(1);

            Vector2 pan = Vector2.zero;
            if (hasGamepad)
            {
                Vector2 ls = Gamepad.current.leftStick.ReadValue();
                Vector2 rs = Gamepad.current.rightStick.ReadValue();
                pan = ls.sqrMagnitude >= rs.sqrMagnitude ? ls : rs;
            }
            if (hasKeyboard)
            {
                if (Keyboard.current.wKey.isPressed) pan.y += 1f;
                if (Keyboard.current.sKey.isPressed) pan.y -= 1f;
                if (Keyboard.current.dKey.isPressed) pan.x += 1f;
                if (Keyboard.current.aKey.isPressed) pan.x -= 1f;
            }
            if (pan.sqrMagnitude > 0.04f) CosmicSandboxHUD.Instance.PanTheoryModal(pan * Time.deltaTime);
            return;
        }

        // Gatilhos LT (L2) e RT (R2) com detecção de borda de subida universal para controles Android
        bool ltNow = (hasGamepad && Gamepad.current.leftTrigger.ReadValue() > 0.55f) || Input.GetKey(KeyCode.JoystickButton6);
        bool rtNow = (hasGamepad && Gamepad.current.rightTrigger.ReadValue() > 0.55f) || Input.GetKey(KeyCode.JoystickButton7);
        bool ltPressed = (ltNow && !prevLeftTriggerDown) || (hasGamepad && Gamepad.current.leftTrigger.wasPressedThisFrame) || Input.GetKeyDown(KeyCode.JoystickButton6);
        bool rtPressed = (rtNow && !prevRightTriggerDown) || (hasGamepad && Gamepad.current.rightTrigger.wasPressedThisFrame) || Input.GetKeyDown(KeyCode.JoystickButton7);
        prevLeftTriggerDown = ltNow;
        prevRightTriggerDown = rtNow;

        bool lbHeld = (hasGamepad && Gamepad.current.leftShoulder.isPressed) || Input.GetKey(KeyCode.JoystickButton4);
        bool rbHeld = (hasGamepad && Gamepad.current.rightShoulder.isPressed) || Input.GetKey(KeyCode.JoystickButton5);
        bool comboReset = lbHeld && rbHeld && (Time.unscaledTime - lastComboResetTime > 0.65f);

        // [LT (L2)] / [Start] / [LB + RB juntos] / [Tecla R]: VOLTAR TUDO (Reiniciar Cenário Completo!)
        bool resetAll = ltPressed || comboReset ||
                        (hasGamepad && Gamepad.current.startButton.wasPressedThisFrame) ||
                        Input.GetKeyDown(KeyCode.JoystickButton10) || Input.GetKeyDown(KeyCode.JoystickButton11) ||
                        Input.GetKeyDown(KeyCode.Menu) ||
                        (hasKeyboard && Keyboard.current.rKey.wasPressedThisFrame);
        if (resetAll)
        {
            lastComboResetTime = Time.unscaledTime;
            CosmicSandboxHUD.Instance?.FlashButtonCard(4);
            sim.HandleScenarioButtonY_Reset();
            RecenterHeading();
            return;
        }

        // [RT (R2)] / [Tecla P]: Pausar / Continuar Simulação
        if (rtPressed || (hasKeyboard && Keyboard.current.pKey.wasPressedThisFrame))
            sim.TogglePause();

        // [D-Pad ▲] / [R3] / [Tecla V]: Alternar Visão / Câmera (Visão Geral / Sist. Interno / Foco 360°)
        if (dpadUp || (hasGamepad && Gamepad.current.rightStickButton.wasPressedThisFrame) || (hasKeyboard && Keyboard.current.vKey.wasPressedThisFrame))
            sim.CycleCameraMode();

        // [D-Pad ◄ / ►] / [Tab]: Trocar Planeta / Astro selecionado diretamente!
        if (dpadRight || (hasKeyboard && Keyboard.current.tabKey.wasPressedThisFrame)) sim.SelectNextBody(1);
        if (dpadLeft) sim.SelectNextBody(-1);

        // [A] (+) e [X] (-) — Suportam aumento/diminuição CONTÍNUOS SEM LIMITE ao segurar!
        bool btnADown = (hasGamepad && Gamepad.current.buttonSouth.wasPressedThisFrame) || Input.GetKeyDown(KeyCode.JoystickButton0) || (hasKeyboard && Keyboard.current.spaceKey.wasPressedThisFrame);
        bool btnAHeld = (hasGamepad && Gamepad.current.buttonSouth.isPressed) || Input.GetKey(KeyCode.JoystickButton0) || (hasKeyboard && Keyboard.current.spaceKey.isPressed);
        bool allowHold = !(sim.currentScenario == CosmicScenarioPreset.Scenario3_ExternalPerturbations && sim.activeParamIndex <= 1);

        if (btnADown)
        {
            sim.HandleScenarioButtonA(viewT.position, viewT.forward);
            CosmicSandboxHUD.Instance?.FlashButtonCard(1);
            nextHoldRepeatTime = Time.time + 0.30f;
        }
        else if (btnAHeld && allowHold && Time.time >= nextHoldRepeatTime)
        {
            sim.HandleScenarioButtonA(viewT.position, viewT.forward);
            CosmicSandboxHUD.Instance?.FlashButtonCard(1);
            nextHoldRepeatTime = Time.time + 0.14f;
        }

        bool btnXDown = (hasGamepad && Gamepad.current.buttonWest.wasPressedThisFrame) || Input.GetKeyDown(KeyCode.JoystickButton2) || (hasKeyboard && Keyboard.current.xKey.wasPressedThisFrame);
        bool btnXHeld = (hasGamepad && Gamepad.current.buttonWest.isPressed) || Input.GetKey(KeyCode.JoystickButton2) || (hasKeyboard && Keyboard.current.xKey.isPressed);

        if (btnXDown)
        {
            sim.HandleScenarioButtonX(viewT.position, viewT.forward);
            CosmicSandboxHUD.Instance?.FlashButtonCard(2);
            nextHoldRepeatTime = Time.time + 0.30f;
        }
        else if (btnXHeld && allowHold && Time.time >= nextHoldRepeatTime)
        {
            sim.HandleScenarioButtonX(viewT.position, viewT.forward);
            CosmicSandboxHUD.Instance?.FlashButtonCard(2);
            nextHoldRepeatTime = Time.time + 0.14f;
        }

        // [Y]: Trocar Variável Experimental
        bool btnY = (hasGamepad && Gamepad.current.buttonNorth.wasPressedThisFrame) || Input.GetKeyDown(KeyCode.JoystickButton3) || (hasKeyboard && Keyboard.current.yKey.wasPressedThisFrame);
        if (btnY) { sim.HandleScenarioButtonY_CycleMode(1); CosmicSandboxHUD.Instance?.FlashButtonCard(0); }

        // [LB (L1)] / [RB (R1)]: Diminuir / Aumentar Velocidade do Tempo
        bool slowTime = (hasGamepad && Gamepad.current.leftShoulder.wasPressedThisFrame) || Input.GetKeyDown(KeyCode.JoystickButton4) || (hasKeyboard && Keyboard.current.digit1Key.wasPressedThisFrame);
        bool fastTime = (hasGamepad && Gamepad.current.rightShoulder.wasPressedThisFrame) || Input.GetKeyDown(KeyCode.JoystickButton5) || (hasKeyboard && Keyboard.current.digit2Key.wasPressedThisFrame);
        if (slowTime && !rbHeld) { sim.HandleScenarioShoulders(-1); CosmicSandboxHUD.Instance?.FlashButtonCard(3); }
        if (fastTime && !lbHeld) { sim.HandleScenarioShoulders(1); CosmicSandboxHUD.Instance?.FlashButtonCard(3); }

        // Atalhos de Teclado complementares
        if (hasKeyboard && Keyboard.current.hKey.wasPressedThisFrame) sim.ToggleHabitableZone();
        if (hasKeyboard && Keyboard.current.fKey.wasPressedThisFrame) sim.ToggleVectorsVisibility();
        if (hasKeyboard && Keyboard.current.gKey.wasPressedThisFrame) sim.CycleGravityConstant(1);
        if (hasKeyboard && Keyboard.current.mKey.wasPressedThisFrame) sim.ToggleMomentumConservationMode();
        if (hasKeyboard && Keyboard.current.oKey.wasPressedThisFrame) ToggleStereoMode();
    }

    public void RecenterHeading()
    {
        manualYaw = 0f;
        manualPitch = 22f;
        recenterYawOffset = 0f;
        ResetOrbitInspectAngles();
    }

    private void Build3DGazeReticle()
    {
        GameObject reticle = new GameObject("GazeReticle_3D");
        reticle.transform.SetParent(headPivot, false);
        reticle.transform.localPosition = new Vector3(0f, 0f, 1.30f);
        reticle.transform.localRotation = Quaternion.identity;
        reticle.transform.localScale = Vector3.one * 0.018f;

        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "Ring";
        ring.transform.SetParent(reticle.transform, false);
        ring.transform.localScale = new Vector3(1.0f, 0.015f, 1.0f);
        ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        DestroyImmediate(ring.GetComponent<Collider>());

        GameObject dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dot.name = "CenterDot";
        dot.transform.SetParent(reticle.transform, false);
        dot.transform.localScale = new Vector3(0.22f, 0.22f, 0.22f);
        DestroyImmediate(dot.GetComponent<Collider>());

        Material reticleMat = Resources.Load<Material>("MAT_Line_NeonCyan");
        if (reticleMat != null)
        {
            var mr1 = ring.GetComponent<MeshRenderer>(); if (mr1 != null) mr1.sharedMaterial = reticleMat;
            var mr2 = dot.GetComponent<MeshRenderer>(); if (mr2 != null) mr2.sharedMaterial = reticleMat;
        }
        gazeReticleObj = reticle;
    }

    private void CreateDividerTexture()
    {
        dividerTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        for (int y = 0; y < 2; y++) for (int x = 0; x < 2; x++) dividerTexture.SetPixel(x, y, Color.black);
        dividerTexture.Apply();
    }

    private void OnGUI()
    {
        if (!Application.isPlaying) return;
        if (isSplitScreenVR && dividerTexture != null)
            GUI.DrawTexture(new Rect(Screen.width * 0.5f - 2f, 0f, 4f, Screen.height), dividerTexture);
    }
}
