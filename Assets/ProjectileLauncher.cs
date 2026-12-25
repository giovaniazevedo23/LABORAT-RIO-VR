using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class ProjectileLauncher : MonoBehaviour
{
    [Header("Configuração do Projétil")]
    [Tooltip("Prefab ou objeto do projétil a ser instanciado")]
    public GameObject projectilePrefab;

    [Tooltip("Ponto de saída do projétil (ex: pontosaidaprojeti na arma)")]
    public Transform launchPoint;

    [Tooltip("Tempo de vida do projétil antes de ser destruído")]
    [Range(2f, 15f)]
    public float projectileLifetime = 6f;

    [Header("Parâmetros Físicos")]
    [Tooltip("Velocidade inicial em m/s (10 a 75 m/s)")]
    [Range(10f, 75f)]
    public float initialVelocity = 30f;

    [Tooltip("Ângulo de elevação do lançamento em graus (0° a 85°)")]
    [Range(0f, 85f)]
    public float launchAngle = 45f;

    [Header("Entrada VR (Disparo)")]
    [Tooltip("Ação de disparo via gatilho do controle direito (ex: XRI Right Interaction/Activate)")]
    public InputActionProperty shootAction;

    [Header("Modo de Mira")]
    [Tooltip("Se verdadeiro: o painel/botoes inclinam a arma fisicamente. Se falso: mira livre manual 6DoF.")]
    public bool useElevationFromPanel = true;

    [Header("Resistência do Ar / Balística Real")]
    [Tooltip("Ativa simulação física de arrasto aerodinâmico quadrático (F_drag = -0.5 * rho * Cd * A * v^2)")]
    public bool enableAirResistance = true;

    [Header("Transform da Arma (Para Rotação Física)")]
    [Tooltip("Transform da arma ou pivô que será inclinado fisicamente conforme o ângulo selecionado (ex: arma3d)")]
    public Transform weaponTransform;

    // Eventos públicos para integração de telemetria e UI
    public static event Action<float> OnVelocityChanged;
    public static event Action<float> OnAngleChanged;
    public static event Action<LaunchData> OnShotFired;
    public static int TotalShotsFired = 0;

    [System.Serializable]
    public struct LaunchData
    {
        public Vector3 launchPosition;
        public Vector3 initialVelocityVector;
        public float speed;
        public float angleDegrees;
        public float timestamp;
        public GameObject projectileInstance;
    }

    private void Awake()
    {
        var arma = GameObject.Find("arma3d");
        if (arma != null) arma.SetActive(false);
        enabled = false;
    }

    private void Start()
    {
        enabled = false;
    }

    public void ApplyWeaponElevation()
    {
        if (weaponTransform == null)
        {
            var arma = GameObject.Find("arma3d");
            if (arma != null) weaponTransform = arma.transform;
            else if (launchPoint != null) weaponTransform = launchPoint.parent;
        }

        if (weaponTransform != null)
        {
            // Inclina a arma para cima/baixo conforme o ângulo balístico
            weaponTransform.localRotation = Quaternion.Euler(-launchAngle, 0f, 0f);
        }
    }

    private void OnEnable()
    {
        if (shootAction.action != null)
        {
            shootAction.action.Enable();
        }
    }

    private void OnDisable()
    {
        if (shootAction.action != null)
        {
            shootAction.action.Disable();
        }
    }

    private float lastAxisInputTime = 0f;
    private bool wasRightTriggerPressed = false;

    private void Update()
    {
        // 1. Controles rápidos de Teclado no Editor para ajuste de Ângulo e Velocidade
        if (Keyboard.current != null)
        {
            // Ajuste de Ângulo: Setas Cima/Baixo ou W/S (+5° / -5°)
            if (Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame)
            {
                SetAngle(launchAngle + 5f);
            }
            else if (Keyboard.current.downArrowKey.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame)
            {
                SetAngle(launchAngle - 5f);
            }

            // Ajuste de Velocidade: Setas Direita/Esquerda ou D/A (+5 m/s / -5 m/s)
            if (Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame || Keyboard.current.equalsKey.wasPressedThisFrame)
            {
                SetVelocity(initialVelocity + 5f);
            }
            else if (Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame || Keyboard.current.minusKey.wasPressedThisFrame)
            {
                SetVelocity(initialVelocity - 5f);
            }
        }

        // 2. Controles de Thumbstick / Analógico (Controle VR Esquerdo ou Gamepad)
        var leftHand = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.LeftHand);
        if (leftHand.isValid && leftHand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out Vector2 axis))
        {
            if (axis.y > 0.55f && Time.time > lastAxisInputTime + 0.22f)
            {
                SetAngle(launchAngle + 5f);
                lastAxisInputTime = Time.time;
            }
            else if (axis.y < -0.55f && Time.time > lastAxisInputTime + 0.22f)
            {
                SetAngle(launchAngle - 5f);
                lastAxisInputTime = Time.time;
            }

            if (axis.x > 0.55f && Time.time > lastAxisInputTime + 0.22f)
            {
                SetVelocity(initialVelocity + 5f);
                lastAxisInputTime = Time.time;
            }
            else if (axis.x < -0.55f && Time.time > lastAxisInputTime + 0.22f)
            {
                SetVelocity(initialVelocity - 5f);
                lastAxisInputTime = Time.time;
            }
        }
        else if (Gamepad.current != null)
        {
            if (Gamepad.current.dpad.up.wasPressedThisFrame && Time.time > lastAxisInputTime + 0.15f)
            {
                SetAngle(launchAngle + 5f);
                lastAxisInputTime = Time.time;
            }
            else if (Gamepad.current.dpad.down.wasPressedThisFrame && Time.time > lastAxisInputTime + 0.15f)
            {
                SetAngle(launchAngle - 5f);
                lastAxisInputTime = Time.time;
            }

            if (Gamepad.current.dpad.right.wasPressedThisFrame && Time.time > lastAxisInputTime + 0.15f)
            {
                SetVelocity(initialVelocity + 5f);
                lastAxisInputTime = Time.time;
            }
            else if (Gamepad.current.dpad.left.wasPressedThisFrame && Time.time > lastAxisInputTime + 0.15f)
            {
                SetVelocity(initialVelocity - 5f);
                lastAxisInputTime = Time.time;
            }
        }

        // 3. Disparo pelo gatilho VR do PICO 4 (Right Hand Trigger)
        if (shootAction.action != null && shootAction.action.WasPressedThisFrame())
        {
            Launch();
            return;
        }

        var rightHand = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.RightHand);
        if (rightHand.isValid)
        {
            if ((rightHand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton, out bool tb) && tb) ||
                (rightHand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.trigger, out float tv) && tv > 0.65f))
            {
                if (!wasRightTriggerPressed)
                {
                    wasRightTriggerPressed = true;
                    Launch();
                    return;
                }
            }
            else
            {
                wasRightTriggerPressed = false;
            }
        }

        // 4. Disparo de teste no Editor (Barra de Espaço ou Clique do Mouse)
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            Launch();
        }
        else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (UnityEngine.EventSystems.EventSystem.current == null || !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            {
                Launch();
            }
        }
    }

    public void SetVelocity(float value)
    {
        initialVelocity = Mathf.Clamp(value, 10f, 75f);
        OnVelocityChanged?.Invoke(initialVelocity);
    }

    public void SetAngle(float value)
    {
        launchAngle = Mathf.Clamp(value, 0f, 85f);
        useElevationFromPanel = true;
        ApplyWeaponElevation();
        OnAngleChanged?.Invoke(launchAngle);
    }

    public Vector3 GetLaunchDirection()
    {
        Transform lp = launchPoint != null ? launchPoint : transform;
        Vector3 forwardPlanar = Vector3.ProjectOnPlane(lp.forward, Vector3.up).normalized;
        if (forwardPlanar.sqrMagnitude < 0.001f) forwardPlanar = Vector3.forward;
        float angleRad = launchAngle * Mathf.Deg2Rad;
        return (forwardPlanar * Mathf.Cos(angleRad) + Vector3.up * Mathf.Sin(angleRad)).normalized;
    }

    public void Launch()
    {
        if (projectilePrefab == null)
        {
            // Busca prefab padrão se não configurado
            projectilePrefab = Resources.Load<GameObject>("Prefabs/Projetil");
            if (projectilePrefab == null)
            {
                // Cria projétil padrão esférico se não houver prefab
                projectilePrefab = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                projectilePrefab.name = "Projetil_Balistico_Default";
                projectilePrefab.transform.localScale = Vector3.one * 0.12f;
                var rbTemp = projectilePrefab.AddComponent<Rigidbody>();
                rbTemp.mass = 0.5f;
                projectilePrefab.SetActive(false);
            }
        }

        if (launchPoint == null)
        {
            launchPoint = transform;
        }

        Vector3 launchDirection = GetLaunchDirection();

        WeaponType currentWp = TacticalArmoryManager.Instance != null 
            ? TacticalArmoryManager.Instance.currentWeapon 
            : WeaponType.RifleM4;

        if (currentWp == WeaponType.Shotgun12)
        {
            // Espingarda Calibre 12: Disparo em leque de 6 balotes de alto impacto
            LaunchShotgunSpread(launchPoint.position, launchDirection);
        }
        else if (currentWp == WeaponType.GrenadeFrag)
        {
            // Granada Fragmentária: Projétil explosivo em arco parabólico
            LaunchFragGrenade(launchPoint.position, launchDirection);
        }
        else
        {
            // Fuzil M4 ou Pistola 9mm: Disparo balístico único
            LaunchSingleBullet(launchPoint.position, launchDirection, currentWp == WeaponType.Pistol9mm ? 45f : 60f);
        }
    }

    private void LaunchSingleBullet(Vector3 pos, Vector3 dir, float baseDmg)
    {
        Vector3 initialVelocityVector = dir * initialVelocity;
        TotalShotsFired++;

        GameObject projectile = Instantiate(projectilePrefab, pos, Quaternion.LookRotation(dir));
        TacticalRifleModel.TriggerMuzzleFlash(this);
        projectile.SetActive(true);

        SphereCollider sc = projectile.GetComponent<SphereCollider>();
        if (sc == null) sc = projectile.AddComponent<SphereCollider>();
        sc.radius = 0.16f;

        BallisticBullet bullet = projectile.GetComponent<BallisticBullet>();
        if (bullet == null) bullet = projectile.AddComponent<BallisticBullet>();
        bullet.baseDamage = baseDmg;
        bullet.headshotDamage = 100f;
        bullet.legDamage = 40f;
        bullet.InitTelemetry(pos, initialVelocity, launchAngle);

        TrailRenderer trail = projectile.GetComponent<TrailRenderer>();
        if (trail == null)
        {
            trail = projectile.AddComponent<TrailRenderer>();
            trail.time = 0.35f;
            trail.startWidth = 0.07f;
            trail.endWidth = 0.005f;
            trail.material = Resources.Load<Material>("MAT_Line_NeonCyan");
        }

        Destroy(projectile, projectileLifetime);

        Rigidbody rb = projectile.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.useGravity = true;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearVelocity = initialVelocityVector;
        }

        if (enableAirResistance)
        {
            AirResistance ar = projectile.GetComponent<AirResistance>();
            if (ar == null) ar = projectile.AddComponent<AirResistance>();
            ar.enableAirResistance = true;
            ar.mass = 0.5f;
            ar.dragCoefficient = 0.45f;
            ar.airDensity = 1.225f;
        }

        LaunchData data = new LaunchData
        {
            launchPosition = pos,
            initialVelocityVector = initialVelocityVector,
            speed = initialVelocity,
            angleDegrees = launchAngle,
            timestamp = Time.time,
            projectileInstance = projectile
        };
        OnShotFired?.Invoke(data);
    }

    private void LaunchShotgunSpread(Vector3 pos, Vector3 dir)
    {
        TacticalRifleModel.TriggerMuzzleFlash(this);
        int pellets = 6;
        TotalShotsFired++;

        for (int i = 0; i < pellets; i++)
        {
            Vector3 spreadDir = dir + (UnityEngine.Random.insideUnitSphere * 0.065f);
            spreadDir.Normalize();

            GameObject pellet = Instantiate(projectilePrefab, pos, Quaternion.LookRotation(spreadDir));
            pellet.SetActive(true);
            pellet.transform.localScale = Vector3.one * 0.09f;

            SphereCollider sc = pellet.GetComponent<SphereCollider>();
            if (sc == null) sc = pellet.AddComponent<SphereCollider>();
            sc.radius = 0.12f;

            BallisticBullet bullet = pellet.GetComponent<BallisticBullet>();
            if (bullet == null) bullet = pellet.AddComponent<BallisticBullet>();
            bullet.baseDamage = 35f;
            bullet.headshotDamage = 65f;
            bullet.legDamage = 25f;
            bullet.InitTelemetry(pos, initialVelocity, launchAngle);

            Destroy(pellet, 3.5f);

            Rigidbody rb = pellet.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.useGravity = true;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                rb.linearVelocity = spreadDir * initialVelocity;
            }
        }

        LaunchData data = new LaunchData
        {
            launchPosition = pos,
            initialVelocityVector = dir * initialVelocity,
            speed = initialVelocity,
            angleDegrees = launchAngle,
            timestamp = Time.time,
            projectileInstance = null
        };
        OnShotFired?.Invoke(data);
    }

    private void LaunchFragGrenade(Vector3 pos, Vector3 dir)
    {
        TotalShotsFired++;
        TacticalRifleModel.TriggerMuzzleFlash(this);

        GameObject grenade = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        grenade.name = "Granada_Fragmentaria_Atirada";
        grenade.transform.position = pos;
        grenade.transform.localScale = Vector3.one * 0.22f;

        Material gMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        gMat.SetColor("_BaseColor", new Color(0.22f, 0.32f, 0.18f));
        grenade.GetComponent<MeshRenderer>().sharedMaterial = gMat;

        Rigidbody rb = grenade.AddComponent<Rigidbody>();
        rb.mass = 1.2f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        // Ângulo balístico mais acentuado para granada
        Vector3 grenadeDir = (dir + Vector3.up * 0.35f).normalized;
        rb.linearVelocity = grenadeDir * Mathf.Min(initialVelocity, 22f);

        grenade.AddComponent<ExplosiveGrenade>();

        LaunchData data = new LaunchData
        {
            launchPosition = pos,
            initialVelocityVector = rb.linearVelocity,
            speed = rb.linearVelocity.magnitude,
            angleDegrees = launchAngle,
            timestamp = Time.time,
            projectileInstance = grenade
        };
        OnShotFired?.Invoke(data);
    }
}
