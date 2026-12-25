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
        if (lineRenderer != null)
        {
            lineRenderer.positionCount = 0;
            lineRenderer.enabled = false;
        }
        showTrajectory = false;
        enabled = false;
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
        Transform lp = launcher.launchPoint != null ? launcher.launchPoint : launcher.transform;
        Vector3 startPos = lp.position;
        Vector3 launchDir = launcher.GetLaunchDirection();
        Vector3 initialVelocity = launchDir * launcher.initialVelocity;

        lineRenderer.positionCount = resolution;
        lineRenderer.SetPosition(0, startPos);

        if (launcher.enableAirResistance)
        {
            // Integração física Euler com resistência do ar quadrática (Arrasto aerodinâmico real)
            // F_drag = 0.5 * rho * Cd * A * v^2 / m
            float dragFactor = (0.5f * 1.225f * 0.45f * 0.04f) / 0.5f; // ~0.02205 m^-1
            Vector3 currentPos = startPos;
            Vector3 currentVel = initialVelocity;
            float dt = timeStep;

            for (int i = 1; i < resolution; i++)
            {
                float speed = currentVel.magnitude;
                Vector3 dragAcc = -currentVel.normalized * (dragFactor * speed * speed);
                Vector3 totalAcc = Physics.gravity + dragAcc;

                currentVel += totalAcc * dt;
                currentPos += currentVel * dt;

                lineRenderer.SetPosition(i, currentPos);

                if (currentPos.y < 0f)
                {
                    lineRenderer.positionCount = i + 1;
                    break;
                }
            }
        }
        else
        {
            // Balística ideal no vácuo (somente gravidade)
            for (int i = 1; i < resolution; i++)
            {
                float t = i * timeStep;
                Vector3 pos = startPos + initialVelocity * t + 0.5f * Physics.gravity * t * t;
                lineRenderer.SetPosition(i, pos);

                if (pos.y < 0f)
                {
                    lineRenderer.positionCount = i + 1;
                    break;
                }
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
