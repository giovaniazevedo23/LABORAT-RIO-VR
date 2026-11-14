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
    [Tooltip("Velocidade inicial em m/s (5 a 30 m/s)")]
    [Range(5f, 30f)]
    public float initialVelocity = 14f;

    [Tooltip("Ângulo de elevação do lançamento em graus (-30° a 80°)")]
    public float launchAngle = 15f;

    [Header("Entrada VR (Disparo)")]
    [Tooltip("Ação de disparo via gatilho do controle direito (ex: XRI Right Interaction/Activate)")]
    public InputActionProperty shootAction;

    [Header("Modo de Mira Sci-Fi")]
    [Tooltip("Se falso: MIRA LIVRE 6DoF (a arma dispara exatamente onde o controle apontar). Se verdadeiro: trava a elevação no valor do painel.")]
    public bool useElevationFromPanel = false;

    // Eventos públicos para integração de telemetria e UI
    public static event Action<float> OnVelocityChanged;
    public static event Action<float> OnAngleChanged;
    public static event Action<LaunchData> OnShotFired;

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
        if (launchPoint == null)
        {
            var pt = GameObject.Find("pontosaidaprojeti");
            if (pt != null)
            {
                launchPoint = pt.transform;
            }
            else
            {
                launchPoint = transform;
            }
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

    private void Update()
    {
        // 1. Atualização em tempo real da orientação física da arma (Mira Livre 6DoF)
        if (launchPoint != null)
        {
            Vector3 forwardPlanar = Vector3.ProjectOnPlane(launchPoint.forward, Vector3.up);
            if (forwardPlanar.sqrMagnitude > 0.001f)
            {
                float physicalAngle = Vector3.Angle(forwardPlanar, launchPoint.forward);
                if (launchPoint.forward.y < 0) physicalAngle = -physicalAngle;

                if (!useElevationFromPanel)
                {
                    launchAngle = Mathf.Round(physicalAngle * 10f) / 10f;
                    OnAngleChanged?.Invoke(launchAngle);
                }
            }
        }

        // 2. Disparo pelo gatilho VR (Right Hand Trigger)
        if (shootAction.action != null && shootAction.action.WasPressedThisFrame())
        {
            Launch();
            return;
        }

        // 3. Disparo de teste no Editor (Barra de Espaço ou Clique do Mouse)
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
        initialVelocity = Mathf.Clamp(value, 5f, 30f);
        OnVelocityChanged?.Invoke(initialVelocity);
    }

    public void SetAngle(float value)
    {
        launchAngle = Mathf.Clamp(value, 10f, 80f);
        OnAngleChanged?.Invoke(launchAngle);
    }

    public void ToggleAimMode()
    {
        useElevationFromPanel = !useElevationFromPanel;
    }

    public void Launch()
    {
        if (projectilePrefab == null)
        {
            Debug.LogError("[ProjectileLauncher] Prefab do projétil não configurado!");
            return;
        }

        if (launchPoint == null)
        {
            launchPoint = transform;
        }

        // 1. Determinação da direção de disparo
        Vector3 launchDirection;
        if (useElevationFromPanel)
        {
            Vector3 forwardPlanar = Vector3.ProjectOnPlane(launchPoint.forward, Vector3.up).normalized;
            if (forwardPlanar.sqrMagnitude < 0.001f)
            {
                forwardPlanar = Vector3.forward;
            }
            float angleRad = launchAngle * Mathf.Deg2Rad;
            launchDirection = (forwardPlanar * Mathf.Cos(angleRad) + Vector3.up * Mathf.Sin(angleRad)).normalized;
        }
        else
        {
            // MIRA LIVRE 6DoF: O projétil segue exatamente a mira da arma no espaço!
            launchDirection = launchPoint.forward;
        }

        // 2. Vetor velocidade inicial (m/s)
        Vector3 initialVelocityVector = launchDirection * initialVelocity;

        // 3. Instanciação do projétil orientado na direção do disparo
        GameObject projectile = Instantiate(
            projectilePrefab,
            launchPoint.position,
            Quaternion.LookRotation(launchDirection)
        );

        // Garante que o projétil instanciado esteja ativo
        projectile.SetActive(true);

        // Adiciona TrailRenderer para rastro de plasma futurista se ainda não existir
        TrailRenderer trail = projectile.GetComponent<TrailRenderer>();
        if (trail == null)
        {
            trail = projectile.AddComponent<TrailRenderer>();
            trail.time = 0.25f;
            trail.startWidth = 0.08f;
            trail.endWidth = 0.005f;
            trail.material = Resources.Load<Material>("MAT_SciFi_NeonCyan");
            if (trail.material == null)
            {
                var ren = projectile.GetComponent<MeshRenderer>();
                if (ren != null && ren.sharedMaterial != null)
                {
                    trail.material = ren.sharedMaterial;
                }
            }
        }

        // Destruição automática após tempo de vida
        Destroy(projectile, projectileLifetime);

        // 4. Aplicação da velocidade física no Rigidbody
        Rigidbody rb = projectile.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.useGravity = true;
            rb.linearVelocity = initialVelocityVector; // Unity 6 standard API
        }

        // 5. Notificação para telemetria e dashboard
        LaunchData data = new LaunchData
        {
            launchPosition = launchPoint.position,
            initialVelocityVector = initialVelocityVector,
            speed = initialVelocity,
            angleDegrees = launchAngle,
            timestamp = Time.time,
            projectileInstance = projectile
        };

        OnShotFired?.Invoke(data);
    }
}
