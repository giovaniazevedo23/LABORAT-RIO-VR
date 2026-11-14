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
    public float initialVelocity = 12f;

    [Tooltip("Ângulo de elevação do lançamento em graus (10° a 80°)")]
    [Range(10f, 80f)]
    public float launchAngle = 45f;

    [Header("Entrada VR (Disparo)")]
    [Tooltip("Ação de disparo via gatilho do controle direito (ex: XRI Right Interaction/Activate)")]
    public InputActionProperty shootAction;

    [Header("Configuração Balística")]
    [Tooltip("Se verdadeiro, combina a direção horizontal da mira da arma com a elevação definida pelo painel")]
    public bool useElevationFromPanel = true;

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
        // 1. Disparo pelo gatilho VR (Right Hand Trigger)
        if (shootAction.action != null && shootAction.action.WasPressedThisFrame())
        {
            Launch();
            return;
        }

        // 2. Disparo de teste no Editor (Barra de Espaço ou Clique do Mouse)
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

    public void Launch()
    {
        if (projectilePrefab == null)
        {
            Debug.LogError("[ProjectileLauncher] Prefab do projétil não configurado!");
            return;
        }

        if (launchPoint == null)
        {
            Debug.LogWarning("[ProjectileLauncher] Ponto de lançamento não configurado. Usando transform local.");
            launchPoint = transform;
        }

        // 1. Determinação da direção horizontal da arma no plano XZ
        Vector3 forwardPlanar = Vector3.ProjectOnPlane(launchPoint.forward, Vector3.up).normalized;
        if (forwardPlanar.sqrMagnitude < 0.001f)
        {
            forwardPlanar = Vector3.forward;
        }

        // 2. Cálculo do vetor de lançamento com a elevação definida pelo painel
        Vector3 launchDirection;
        if (useElevationFromPanel)
        {
            float angleRad = launchAngle * Mathf.Deg2Rad;
            launchDirection = (forwardPlanar * Mathf.Cos(angleRad) + Vector3.up * Mathf.Sin(angleRad)).normalized;
        }
        else
        {
            launchDirection = launchPoint.forward;
        }

        // 3. Vetor velocidade inicial (m/s)
        Vector3 initialVelocityVector = launchDirection * initialVelocity;

        // 4. Instanciação do projétil orientado na direção do disparo
        GameObject projectile = Instantiate(
            projectilePrefab,
            launchPoint.position,
            Quaternion.LookRotation(launchDirection)
        );

        // Destruição automática após tempo de vida configurável
        Destroy(projectile, projectileLifetime);

        // 5. Aplicação da velocidade física no Rigidbody
        Rigidbody rb = projectile.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.useGravity = true;
            rb.linearVelocity = initialVelocityVector; // Unity 6 standard API
        }
        else
        {
            Debug.LogWarning("[ProjectileLauncher] Projétil instanciado não possui Rigidbody!");
        }

        // 6. Notificação para ouvintes de telemetria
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

        Debug.Log($"[ProjectileLauncher] Projétil disparado! v0={initialVelocity:F1} m/s, theta={launchAngle:F1}°, Vetor={initialVelocityVector}");
    }
}
