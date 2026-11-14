using UnityEngine;
using UnityEngine.UI;

public class PhysicsPanelUI : MonoBehaviour
{
    [Header("Referências")]
    public ProjectileLauncher launcher;

    [Header("Sliders")]
    public Slider velocitySlider;
    public Slider angleSlider;

    [Header("Textos de Exibição dos Parâmetros")]
    public Text velocityText;
    public Text angleText;

    [Header("Textos de Modelagem Física Analítica")]
    public Text theoreticalRangeText;
    public Text maxHeightText;
    public Text flightTimeText;

    [Header("Gráfico 2D")]
    public TrajectoryGraphUI trajectoryGraph;

    [Header("Feedback e Pontuação")]
    public Text lastShotStatusText;
    public Text scoreText;

    [Header("Botões")]
    public Button fireButton;
    public Button resetButton;

    private const float GRAVITY = 9.81f;
    private int totalScore = 0;
    private int totalShots = 0;
    private int totalHits = 0;

    private void Start()
    {
        if (launcher == null)
        {
            launcher = FindAnyObjectByType<ProjectileLauncher>();
        }

        if (trajectoryGraph == null)
        {
            trajectoryGraph = FindAnyObjectByType<TrajectoryGraphUI>();
        }

        // Configuração do Slider de Velocidade (5 a 30 m/s)
        if (velocitySlider != null)
        {
            velocitySlider.minValue = 5f;
            velocitySlider.maxValue = 30f;
            if (launcher != null)
            {
                velocitySlider.value = launcher.initialVelocity;
            }
            velocitySlider.onValueChanged.AddListener(OnVelocitySliderChanged);
        }

        // Configuração do Slider de Ângulo (10° a 80°)
        if (angleSlider != null)
        {
            angleSlider.minValue = 10f;
            angleSlider.maxValue = 80f;
            if (launcher != null)
            {
                angleSlider.value = launcher.launchAngle;
            }
            angleSlider.onValueChanged.AddListener(OnAngleSliderChanged);
        }

        // Configuração dos Botões
        if (fireButton != null && launcher != null)
        {
            fireButton.onClick.RemoveAllListeners();
            fireButton.onClick.AddListener(launcher.Launch);
        }

        if (resetButton != null)
        {
            resetButton.onClick.RemoveAllListeners();
            resetButton.onClick.AddListener(ResetExperiment);
        }

        UpdateCalculations();
    }

    private void OnEnable()
    {
        Target.OnTargetHit += HandleTargetHit;
        ProjectileLauncher.OnShotFired += HandleShotFired;
        ProjectileLauncher.OnAngleChanged += HandleAngleChanged;
        ProjectileLauncher.OnVelocityChanged += HandleVelocityChanged;
    }

    private void OnDisable()
    {
        Target.OnTargetHit -= HandleTargetHit;
        ProjectileLauncher.OnShotFired -= HandleShotFired;
        ProjectileLauncher.OnAngleChanged -= HandleAngleChanged;
        ProjectileLauncher.OnVelocityChanged -= HandleVelocityChanged;
    }

    private void HandleAngleChanged(float newAngle)
    {
        if (angleSlider != null && !launcher.useElevationFromPanel)
        {
            angleSlider.SetValueWithoutNotify(Mathf.Clamp(newAngle, angleSlider.minValue, angleSlider.maxValue));
        }
        UpdateCalculations();
    }

    private void HandleVelocityChanged(float newVelocity)
    {
        if (velocitySlider != null)
        {
            velocitySlider.SetValueWithoutNotify(newVelocity);
        }
        UpdateCalculations();
    }

    private void OnVelocitySliderChanged(float val)
    {
        if (launcher != null)
        {
            launcher.SetVelocity(val);
        }
        UpdateCalculations();
    }

    private void OnAngleSliderChanged(float val)
    {
        if (launcher != null)
        {
            launcher.SetAngle(val);
        }
        UpdateCalculations();
    }

    public void IncrementVelocity(float delta)
    {
        if (velocitySlider != null)
        {
            velocitySlider.value = Mathf.Clamp(velocitySlider.value + delta, velocitySlider.minValue, velocitySlider.maxValue);
        }
        else if (launcher != null)
        {
            launcher.SetVelocity(launcher.initialVelocity + delta);
        }
    }

    public void IncrementAngle(float delta)
    {
        if (angleSlider != null)
        {
            angleSlider.value = Mathf.Clamp(angleSlider.value + delta, angleSlider.minValue, angleSlider.maxValue);
        }
        else if (launcher != null)
        {
            launcher.SetAngle(launcher.launchAngle + delta);
        }
    }

    public void UpdateCalculations()
    {
        float v0 = launcher != null ? launcher.initialVelocity : (velocitySlider != null ? velocitySlider.value : 20f);
        float angle = launcher != null ? launcher.launchAngle : (angleSlider != null ? angleSlider.value : 45f);

        if (velocityText != null)
        {
            velocityText.text = $"{v0:F0} m/s";
        }

        if (angleText != null)
        {
            angleText.text = $"{angle:F0}°";
        }

        float angleRad = angle * Mathf.Deg2Rad;
        float sin2A = Mathf.Sin(2f * angleRad);
        float sinA = Mathf.Sin(angleRad);

        float range = (v0 * v0 * sin2A) / GRAVITY;
        float peakH = (v0 * v0 * sinA * sinA) / (2f * GRAVITY);
        float flightTime = (2f * v0 * sinA) / GRAVITY;

        if (theoreticalRangeText != null)
            theoreticalRangeText.text = $"{range:F1} m";

        if (maxHeightText != null)
            maxHeightText.text = $"{peakH:F1} m";

        if (flightTimeText != null)
            flightTimeText.text = $"{flightTime:F1} s";

        if (trajectoryGraph != null)
            trajectoryGraph.UpdateGraph(v0, angle);
    }

    private void HandleShotFired(ProjectileLauncher.LaunchData data)
    {
        totalShots++;
        if (lastShotStatusText != null)
        {
            lastShotStatusText.text = $"Disparo #{totalShots}: v0 = {data.speed:F1} m/s, θ = {data.angleDegrees:F1}°";
        }
        if (scoreText != null)
        {
            scoreText.text = $"Pontos: {totalScore} | Acertos: {totalHits}/{totalShots}";
        }
    }

    private void HandleTargetHit(Target.TargetHitData hitData)
    {
        totalHits++;
        totalScore += hitData.points;

        if (lastShotStatusText != null)
        {
            lastShotStatusText.text = $"🎯 ACERTOU! {hitData.targetName} | Distância do centro: {hitData.distanceFromCenter:F2} m (+{hitData.points} pts)";
        }

        if (scoreText != null)
        {
            scoreText.text = $"Pontos: {totalScore} | Acertos: {totalHits}/{totalShots}";
        }
    }

    public void ResetExperiment()
    {
        totalScore = 0;
        totalShots = 0;
        totalHits = 0;

        foreach (var rb in FindObjectsByType<Rigidbody>(FindObjectsInactive.Exclude))
        {
            if (rb.gameObject.name.Contains("Projetil(Clone)"))
            {
                Destroy(rb.gameObject);
            }
        }

        foreach (var t in FindObjectsByType<Target>(FindObjectsInactive.Exclude))
        {
            t.ResetColor();
        }

        if (lastShotStatusText != null)
            lastShotStatusText.text = "Experimento reiniciado. Pronto para disparar.";

        if (scoreText != null)
            scoreText.text = "Pontos: 0 | Acertos: 0/0";

        UpdateCalculations();
    }
}
