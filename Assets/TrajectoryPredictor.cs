using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class TrajectoryPredictor : MonoBehaviour
{
    [Header("Referências")]
    public ProjectileLauncher launcher;

    [Header("Configurações do Traçado")]
    [Range(10, 100)]
    public int resolution = 40;

    [Range(0.5f, 5f)]
    public float timeStep = 0.05f;

    public bool showTrajectory = true;

    private LineRenderer lineRenderer;
    private const float GRAVITY = 9.81f;

    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.useWorldSpace = true;
        lineRenderer.startWidth = 0.03f;
        lineRenderer.endWidth = 0.01f;
    }

    private void Start()
    {
        if (launcher == null)
        {
            launcher = FindAnyObjectByType<ProjectileLauncher>();
        }
    }

    private void LateUpdate()
    {
        if (!showTrajectory || launcher == null || launcher.launchPoint == null)
        {
            lineRenderer.positionCount = 0;
            return;
        }

        DrawTrajectory();
    }

    public void DrawTrajectory()
    {
        Transform lp = launcher.launchPoint;
        Vector3 startPos = lp.position;

        Vector3 launchDir;
        if (launcher.useElevationFromPanel)
        {
            Vector3 forwardPlanar = Vector3.ProjectOnPlane(lp.forward, Vector3.up).normalized;
            if (forwardPlanar.sqrMagnitude < 0.001f) forwardPlanar = Vector3.forward;
            float angleRad = launcher.launchAngle * Mathf.Deg2Rad;
            launchDir = (forwardPlanar * Mathf.Cos(angleRad) + Vector3.up * Mathf.Sin(angleRad)).normalized;
        }
        else
        {
            launchDir = lp.forward;
        }
        Vector3 initialVelocity = launchDir * launcher.initialVelocity;

        lineRenderer.positionCount = resolution;
        Vector3 currentPos = startPos;
        lineRenderer.SetPosition(0, currentPos);

        for (int i = 1; i < resolution; i++)
        {
            float t = i * timeStep;
            // Equação paramétrica da trajetória sob gravidade:
            // p(t) = p0 + v0*t + 0.5*g*t^2
            Vector3 pos = startPos + initialVelocity * t + 0.5f * Physics.gravity * t * t;
            lineRenderer.SetPosition(i, pos);

            // Interrompe o traçado se atingir o solo ou obstáculo
            if (pos.y < 0f)
            {
                lineRenderer.positionCount = i + 1;
                break;
            }
        }
    }

    public void ToggleTrajectory(bool enable)
    {
        showTrajectory = enable;
        if (!showTrajectory && lineRenderer != null)
        {
            lineRenderer.positionCount = 0;
        }
    }
}
