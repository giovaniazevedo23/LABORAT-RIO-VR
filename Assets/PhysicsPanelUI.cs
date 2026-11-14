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
    }

    private void OnDisable()
    {
        Target.OnTargetHit -= HandleTargetHit;
        ProjectileLauncher.OnShotFired -= HandleShotFired;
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

    public void UpdateCalculations()
    {
        float v0 = launcher != null ? launcher.initialVelocity : (velocitySlider != null ? velocitySlider.value : 12f);
        float thetaDeg = launcher != null ? launcher.launchAngle : (angleSlider != null ? angleSlider.value : 45f);
        float thetaRad = thetaDeg * Mathf.Deg2Rad;

        // Modelagem Física Analítica de Lançamento Oblíquo
        float range = (v0 * v0 * Mathf.Sin(2f * thetaRad)) / GRAVITY;
        float maxHeight = (v0 * v0 * Mathf.Sin(thetaRad) * Mathf.Sin(thetaRad)) / (2f * GRAVITY);
        float flightTime = (2f * v0 * Mathf.Sin(thetaRad)) / GRAVITY;

        if (velocityText != null)
            velocityText.text = $"Velocidade (v0): {v0:F1} m/s";

        if (angleText != null)
            angleText.text = $"Ângulo (θ): {thetaDeg:F1}°";

        if (theoreticalRangeText != null)
            theoreticalRangeText.text = $"Alcance Teórico (R): {range:F2} m";

        if (maxHeightText != null)
            maxHeightText.text = $"Altura Máx (H): {maxHeight:F2} m";

        if (flightTimeText != null)
            flightTimeText.text = $"Tempo de Voo (T): {flightTime:F2} s";
    }

    private void HandleShotFired(ProjectileLauncher.LaunchData data)
    {
        totalShots++;
        if (lastShotStatusText != null)
        {
            lastShotStatusText.text = $"Disparo #{totalShots}: v0={data.speed:F1} m/s | θ={data.angleDegrees:F1}°";
        }
        if (scoreText != null)
        {
            scoreText.text = $"Pontos: {totalScore} | Acertos: {totalHits}/{totalShots}";
        }
    }

    private void HandleTargetHit(Target.TargetHitData hit)
    {
        totalHits++;
        totalScore += hit.points;

        if (lastShotStatusText != null)
        {
            lastShotStatusText.text = $"ALVO ATINGIDO: {hit.targetName}!\nDesvio: {hit.distanceFromCenter:F2}m (+{hit.points} pts)";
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

        // Remove projéteis remanescentes na arena
        foreach (var rb in FindObjectsByType<Rigidbody>(FindObjectsInactive.Exclude))
        {
            if (rb.gameObject.name.Contains("Projetil(Clone)"))
            {
                Destroy(rb.gameObject);
            }
        }

        // Restaura materiais dos alvos
        foreach (var t in FindObjectsByType<Target>(FindObjectsInactive.Exclude))
        {
            t.ResetColor();
        }

        if (lastShotStatusText != null)
            lastShotStatusText.text = "Experimento reiniciado. Pronto para disparar.";

        if (scoreText != null)
            scoreText.text = "Pontos: 0 | Acertos: 0/0";

        UpdateCalculations();
        Debug.Log("[PhysicsPanelUI] Experimento reiniciado.");
    }
}
