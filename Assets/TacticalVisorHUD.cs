using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class TacticalVisorHUD : MonoBehaviour
{
    public static TacticalVisorHUD Instance { get; private set; }

    [Header("Faixa Superior (Informações da Partida)")]
    public Text waveText;
    public Text timerText;
    public Text enemiesRemainingText;
    public Text scoreText;
    public Text silverEarnedText;

    [Header("Painel Esquerdo (Controle do Disparo)")]
    public Text weaponVelocityText;
    public Slider velocitySlider;
    public Text weaponAngleText;
    public Slider angleSlider;
    public Text weaponNameText;
    public Text ammoText;
    public Text healthValueText;
    public Text shieldValueText;
    public RectTransform healthBarFill;
    public RectTransform shieldBarFill;

    [Header("Painel Direito (Laboratório de Física)")]
    public RectTransform vectorV0RT;
    public RectTransform vectorVxRT;
    public RectTransform vectorVyRT;
    public RectTransform vectorApexMarkerRT;
    public RectTransform vectorRangeMarkerRT;
    public Text vectorLabelsText;
    public Text livePhysicsEquationsText;
    public RectTransform[] parabolaArcDots;

    [Header("Painel Central Inferior (Análise do Disparo)")]
    public GameObject shotAnalysisCard;
    public Text shotAnalysisHeaderText;
    public Text shotAnalysisTableText;

    [Header("Banner de Transição de Onda")]
    public GameObject combatBannerBadge;
    public Text combatBannerTitle;
    public Text combatBannerSub;

    [Header("Painel Holográfico de Fim de Jogo")]
    public GameObject endGamePanelObj;
    public Text endGameTitleText;
    public Text endGameStatsText;
    public Text endGamePhysicsText;

    [Header("Notificações Rápidas")]
    public GameObject killNotificationBadge;
    public Text killNotificationText;

    private int totalKills = 0;
    private int totalSilver = 0;
    private int totalScore = 0;
    private int currentWave = 1;
    private float battleTimeSeconds = 75f;
    private bool isGameOver = false;
    private int currentAmmo = 18;
    private int totalAmmo = 120;
    private ProjectileLauncher launcher;

    // Paleta de Cores Padronizada (Recomendada pelo Usuário)
    private readonly Color colBg = new Color(0.04f, 0.07f, 0.16f, 0.94f);      // Azul Escuro
    private readonly Color colBorder = new Color(0f, 0.85f, 1f, 0.85f);        // Ciano
    private readonly Color colCyan = new Color(0f, 0.94f, 1f, 1f);              // Ciano Destaque
    private readonly Color colYellow = new Color(1.0f, 0.82f, 0.40f, 1f);       // Amarelo Alertas
    private readonly Color colRed = new Color(0.94f, 0.28f, 0.35f, 1f);         // Vermelho Dano / Gravidade
    private readonly Color colGreen = new Color(0f, 1f, 0.55f, 1f);             // Verde Neon
    private readonly Color colOrange = new Color(1f, 0.60f, 0.20f, 1f);         // Laranja Neon

    private void Awake()
    {
        Destroy(gameObject);
    }

    private void OnEnable()
    {
        PlayerHealth.OnHealthChanged += HandleHealthChanged;
        PlayerHealth.OnPlayerDied += HandlePlayerDied;
        TacticalSoldier.OnSoldierKilled += HandleSoldierKilled;
        ProjectileLauncher.OnShotFired += HandleShotFired;
        ProjectileLauncher.OnAngleChanged += HandleAngleChanged;
        ProjectileLauncher.OnVelocityChanged += HandleVelocityChanged;
    }

    private void OnDisable()
    {
        PlayerHealth.OnHealthChanged -= HandleHealthChanged;
        PlayerHealth.OnPlayerDied -= HandlePlayerDied;
        TacticalSoldier.OnSoldierKilled -= HandleSoldierKilled;
        ProjectileLauncher.OnShotFired -= HandleShotFired;
        ProjectileLauncher.OnAngleChanged -= HandleAngleChanged;
        ProjectileLauncher.OnVelocityChanged -= HandleVelocityChanged;
    }

    private void HandleHealthChanged(float hp, float shield)
    {
        if (healthValueText != null) healthValueText.text = $"{Mathf.CeilToInt(hp)}";
        if (shieldValueText != null) shieldValueText.text = $"{Mathf.CeilToInt(shield)}";

        if (healthBarFill != null)
        {
            healthBarFill.anchorMax = new Vector2(Mathf.Clamp01(hp / 100f), 1f);
        }
        if (shieldBarFill != null)
        {
            shieldBarFill.anchorMax = new Vector2(Mathf.Clamp01(shield / 50f), 1f);
        }
    }

    private void HandlePlayerDied()
    {
        if (!isGameOver && TacticalCombatManager.Instance != null)
        {
            TacticalCombatManager.Instance.TriggerEndGame(false);
        }
    }

    private void Start()
    {
        if (launcher == null) launcher = FindAnyObjectByType<ProjectileLauncher>();
        if (launcher != null)
        {
            if (weaponAngleText != null) weaponAngleText.text = $"Ângulo de Elevação: {launcher.launchAngle:F0}°";
            if (weaponVelocityText != null) weaponVelocityText.text = $"Velocidade Inicial: {launcher.initialVelocity:F0} m/s";
            if (velocitySlider != null) velocitySlider.SetValueWithoutNotify(launcher.initialVelocity);
            if (angleSlider != null) angleSlider.SetValueWithoutNotify(launcher.launchAngle);
        }

        UpdateSimCalculations();
        UpdateScoreDisplay();
    }

    private void Update()
    {
        if (isGameOver) return;

        float remaining = (TacticalCombatManager.Instance != null)
            ? TacticalCombatManager.Instance.currentWaveTimeRemaining
            : battleTimeSeconds;

        int mins = Mathf.Max(0, Mathf.FloorToInt(remaining / 60f));
        int secs = Mathf.Max(0, Mathf.FloorToInt(remaining % 60f));
        if (timerText != null) timerText.text = $"⏱ {mins:00}:{secs:00}";
    }

    public void NotifyWaveStarted(int wave, int totalEnemies, float duration)
    {
        currentWave = wave;
        battleTimeSeconds = duration;
        isGameOver = false;

        if (waveText != null) waveText.text = $"⚔ ONDA {wave} / 3";
        if (enemiesRemainingText != null) enemiesRemainingText.text = $"🎯 INIMIGOS: {totalEnemies}";

        if (endGamePanelObj != null) endGamePanelObj.SetActive(false);
    }

    public void UpdateWaveProgress(int aliveInWave, int totalInWave)
    {
        if (enemiesRemainingText != null)
        {
            enemiesRemainingText.text = $"🎯 INIMIGOS: {aliveInWave}";
        }
    }

    private void HandleShotFired(ProjectileLauncher.LaunchData data)
    {
        if (currentAmmo > 0)
        {
            currentAmmo--;
            if (ammoText != null) ammoText.text = $"Munição: {currentAmmo} / {totalAmmo}";
        }
        else
        {
            currentAmmo = 18;
            if (ammoText != null) ammoText.text = $"Munição: {currentAmmo} / {totalAmmo}";
        }
    }

    private void HandleAngleChanged(float angle)
    {
        if (weaponAngleText != null) weaponAngleText.text = $"Ângulo de Elevação: {angle:F0}°";
        if (angleSlider != null) angleSlider.SetValueWithoutNotify(angle);
        UpdateSimCalculations();
    }

    private void HandleVelocityChanged(float vel)
    {
        if (weaponVelocityText != null) weaponVelocityText.text = $"Velocidade Inicial: {vel:F0} m/s";
        if (velocitySlider != null) velocitySlider.SetValueWithoutNotify(vel);
        UpdateSimCalculations();
    }

    public void UpdateWeaponDisplay(string name, float vel, float ang)
    {
        if (weaponNameText != null) weaponNameText.text = name;
        if (weaponVelocityText != null) weaponVelocityText.text = $"Velocidade Inicial: {vel:F0} m/s";
        if (weaponAngleText != null) weaponAngleText.text = $"Ângulo de Elevação: {ang:F0}°";
        if (velocitySlider != null) velocitySlider.SetValueWithoutNotify(vel);
        if (angleSlider != null) angleSlider.SetValueWithoutNotify(ang);
        UpdateSimCalculations();
    }

    private void HandleSoldierKilled(string soldierName, int score, bool isHeadshot)
    {
        totalKills++;
        int silverGain = isHeadshot ? 100 : 50;
        totalSilver += silverGain;
        totalScore += score;

        UpdateScoreDisplay();

        string msg = isHeadshot
            ? $"🎯 HEADSHOT! +{score} pts (+{silverGain} $P)"
            : $"💥 INIMIGO ELIMINADO! +{score} pts (+{silverGain} $P)";

        ShowKillNotification(msg);
    }

    public void AddScore(int points, int silver = 0)
    {
        totalScore += points;
        totalSilver += silver;
        UpdateScoreDisplay();
    }

    private void UpdateScoreDisplay()
    {
        if (silverEarnedText != null) silverEarnedText.text = $"🪙 PRATA: {totalSilver} $P";
        if (scoreText != null) scoreText.text = $"🏆 PONTOS: {totalScore} pts";
        if (waveText != null) waveText.text = $"⚔ ONDA: {currentWave} / 3";
    }

    public void ShowKillNotification(string msg)
    {
        if (killNotificationBadge == null || killNotificationText == null) return;
        killNotificationText.text = msg;
        killNotificationBadge.SetActive(true);
        CancelInvoke(nameof(HideKillNotification));
        Invoke(nameof(HideKillNotification), 2.5f);
    }

    private void HideKillNotification()
    {
        if (killNotificationBadge != null) killNotificationBadge.SetActive(false);
    }

    public void ShowCombatBanner(string title, string subtitle, float duration)
    {
        if (combatBannerBadge == null || combatBannerTitle == null) return;
        combatBannerTitle.text = title;
        if (combatBannerSub != null) combatBannerSub.text = subtitle;
        combatBannerBadge.SetActive(true);
        CancelInvoke(nameof(HideCombatBanner));
        Invoke(nameof(HideCombatBanner), duration);
    }

    private void HideCombatBanner()
    {
        if (combatBannerBadge != null) combatBannerBadge.SetActive(false);
    }

    public void ShowShotAnalysis(float v0, float theta, float tObs, float hObs, float rObs, string hitDesc)
    {
        if (shotAnalysisCard == null) return;
        shotAnalysisCard.SetActive(true);

        float rad = theta * Mathf.Deg2Rad;
        float g = 9.8f;
        float vy0 = v0 * Mathf.Sin(rad);
        float tTheor = (2f * vy0) / g;
        float hTheor = (vy0 * vy0) / (2f * g);
        float rTheor = (v0 * v0 * Mathf.Sin(2f * rad)) / g;

        float deltaT = tObs - tTheor;
        float deltaH = hObs - hTheor;
        float dragLossPct = rTheor > 0.1f ? Mathf.Clamp(((rTheor - rObs) / rTheor) * 100f, 0f, 95f) : 0f;

        if (shotAnalysisHeaderText != null)
        {
            shotAnalysisHeaderText.text = $"📊 <b>ANÁLISE DO DISPARO</b> — <color=#FFD166>{hitDesc}</color>";
        }

        if (shotAnalysisTableText != null)
        {
            shotAnalysisTableText.text =
                $"<b>Parâmetro</b>\t\t<b>Previsto (Vácuo)</b>\t<b>Observado (Simulação)</b>\t<b>Desvio Balístico</b>\n" +
                $"Velocidade Inicial:\t{v0:F0} m/s\t\t{v0:F0} m/s\t\tNominal\n" +
                $"Ângulo de Disparo:\t{theta:F0}°\t\t\t{theta:F0}°\t\t\tNominal\n" +
                $"Tempo de Voo (t):\t{tTheor:F2} s\t\t{tObs:F2} s\t\tΔt = {deltaT:+0.00;-0.00} s\n" +
                $"Altura Máxima (H):\t{hTheor:F1} m\t\t{hObs:F1} m\t\tΔH = {deltaH:+0.0;-0.0} m\n" +
                $"Alcance Horizontal:\t{rTheor:F1} m\t\t{rObs:F1} m\t\tPerda por Arrasto: <b>-{dragLossPct:F1}%</b>";
        }

        CancelInvoke(nameof(HideShotAnalysis));
        Invoke(nameof(HideShotAnalysis), 7.0f);
    }

    public void HideShotAnalysis()
    {
        if (shotAnalysisCard != null) shotAnalysisCard.SetActive(false);
    }

    public void ShowEndGamePanel(bool victory, int kills, int headshots, int silver, int score)
    {
        isGameOver = true;

        if (endGamePanelObj != null)
        {
            endGamePanelObj.SetActive(true);

            if (endGameTitleText != null)
            {
                endGameTitleText.text = victory ? "🏆 OPERAÇÃO BALÍSTICA CONCLUÍDA!" : "⚠️ SIMULAÇÃO FINALIZADA";
                endGameTitleText.color = victory ? colYellow : colOrange;
            }

            int shots = Mathf.Max(1, ProjectileLauncher.TotalShotsFired);
            float accuracy = Mathf.Clamp((float)kills / shots * 100f, 0f, 100f);

            if (endGameStatsText != null)
            {
                endGameStatsText.text =
                    $"<b>RESUMO DO DESEMPENHO:</b>\n" +
                    $"• <b>Soldados Eliminados:</b> {kills} / 30\n" +
                    $"• <b>Tiros na Cabeça (Headshots):</b> {headshots}\n" +
                    $"• <b>Prata Tática Ganha:</b> {silver} $P\n" +
                    $"• <b>Pontuação Final:</b> {score} pts\n" +
                    $"• <b>Disparos Efetuados:</b> {shots}\n" +
                    $"• <b>Precisão Balística:</b> {accuracy:F1}%";
            }

            if (endGamePhysicsText != null)
            {
                endGamePhysicsText.text =
                    "<b>FEEDBACK DE FÍSICA APLICADA:</b>\n\n" +
                    "• <b>Lançamento Oblíquo & Ângulo Ótimo (45°):</b>\n" +
                    "  No vácuo, o alcance máximo é dado por <i>R = (v₀² · sen(2θ)) / g</i>. O ângulo de 45° maximiza o alcance!\n\n" +
                    "• <b>Aceleração da Gravidade (g = 9.8 m/s²):</b>\n" +
                    "  A gravidade atua somente no eixo vertical (MRUV), puxando o projétil para baixo de forma quadrática.\n\n" +
                    "• <b>Resistência do Ar / Força de Arrasto (F_d):</b>\n" +
                    "  A força <i>F_d = ½·ρ·Cd·A·v²</i> atua contra a velocidade, encurtando o alcance real comparado ao teórico no vácuo.\n\n" +
                    "• <b>Energia Cinética (Ec = ½·m·v₀²):</b>\n" +
                    "  A energia do impacto cresce com o quadrado da velocidade inicial!";
            }
        }
    }

    public void RestartGameFromEndGame()
    {
        if (endGamePanelObj != null) endGamePanelObj.SetActive(false);

        totalKills = 0;
        totalSilver = 0;
        totalScore = 0;
        currentWave = 1;
        isGameOver = false;
        currentAmmo = 18;
        if (ammoText != null) ammoText.text = $"Munição: {currentAmmo} / {totalAmmo}";

        UpdateScoreDisplay();

        if (PlayerHealth.Instance != null)
        {
            PlayerHealth.Instance.ResetHealth();
        }

        if (TacticalCombatManager.Instance != null)
        {
            TacticalCombatManager.Instance.StartNewGame();
        }
    }

    public void AdjustVelocity(float delta)
    {
        if (launcher == null) launcher = FindAnyObjectByType<ProjectileLauncher>();
        if (launcher != null)
        {
            float newV = Mathf.Clamp(launcher.initialVelocity + delta, 10f, 60f);
            launcher.SetVelocity(newV);
            if (weaponVelocityText != null) weaponVelocityText.text = $"Velocidade Inicial: {newV:F0} m/s";
            if (velocitySlider != null) velocitySlider.SetValueWithoutNotify(newV);
            UpdateSimCalculations();
        }
    }

    public void AdjustAngle(float delta)
    {
        if (launcher == null) launcher = FindAnyObjectByType<ProjectileLauncher>();
        if (launcher != null)
        {
            float newA = Mathf.Clamp(launcher.launchAngle + delta, 0f, 85f);
            launcher.SetAngle(newA);
            if (weaponAngleText != null) weaponAngleText.text = $"Ângulo de Elevação: {newA:F0}°";
            if (angleSlider != null) angleSlider.SetValueWithoutNotify(newA);
            UpdateSimCalculations();
        }
    }

    public void FireCurrentWeapon()
    {
        if (launcher == null) launcher = FindAnyObjectByType<ProjectileLauncher>();
        if (launcher != null)
        {
            launcher.Launch();
        }
    }

    public void UpdateSimCalculations()
    {
        float v0 = launcher != null ? launcher.initialVelocity : 30f;
        float theta = launcher != null ? launcher.launchAngle : 45f;
        float rad = theta * Mathf.Deg2Rad;
        float g = 9.8f;

        float cosTheta = Mathf.Cos(rad);
        float sinTheta = Mathf.Sin(rad);
        float vx = v0 * cosTheta;
        float vy0 = v0 * sinTheta;

        float flightTime = (2f * vy0) / g;
        float maxHeight = (vy0 * vy0) / (2f * g);
        float expectedRange = (v0 * v0 * Mathf.Sin(2f * rad)) / g;
        float airDragFactor = 0.945f;
        float realRange = expectedRange * airDragFactor;

        float bulletMass = 0.05f; // 50g
        float kineticEnergy = 0.5f * bulletMass * v0 * v0;
        float dragForce = 0.5f * 1.225f * 0.47f * 0.004f * v0 * v0;

        // Atualização Dinâmica das Equações e Valores Físicos
        if (livePhysicsEquationsText != null)
        {
            livePhysicsEquationsText.text =
                $"<b>• Decomposição Vetorial:</b>\n" +
                $"  <color=#00FFAA>v_x</color> = v₀·cos(θ) = <b>{vx:F1} m/s</b> <i>(MRU const.)</i>\n" +
                $"  <color=#FF9933>v_0y</color> = v₀·sen(θ) = <b>{vy0:F1} m/s</b> <i>(MRUV com g)</i>\n" +
                $"<b>• Cinemática do Projétil:</b>\n" +
                $"  Tempo de Voo: <i>t = 2v_0y/g</i> = <b>{flightTime:F2} s</b>\n" +
                $"  Altura Máxima: <i>H = v_0y²/2g</i> = <b>{maxHeight:F1} m</b>\n" +
                $"  Alcance Teórico (Vácuo): <b>{expectedRange:F1} m</b>\n" +
                $"<b>• Dinâmica & Impacto:</b>\n" +
                $"  Energia Cinética: <i>Ec = ½mv₀²</i> = <b>{kineticEnergy:F0} J</b>\n" +
                $"  Força de Arrasto: <i>F_d ≈</i> <b>{dragForce:F1} N</b>";
        }

        // Atualização dos Vetores Visuais (Comprimento e Rotação)
        float maxDisplayLen = 90f;
        float scaleFactor = Mathf.Clamp(v0 / 60f, 0.35f, 1.0f);
        float v0Len = maxDisplayLen * scaleFactor;
        float vxLen = v0Len * cosTheta;
        float vyLen = v0Len * sinTheta;

        if (vectorV0RT != null)
        {
            vectorV0RT.sizeDelta = new Vector2(v0Len, 3.5f);
            vectorV0RT.localRotation = Quaternion.Euler(0f, 0f, theta);
        }
        if (vectorVxRT != null)
        {
            vectorVxRT.sizeDelta = new Vector2(vxLen, 3f);
        }
        if (vectorVyRT != null)
        {
            vectorVyRT.sizeDelta = new Vector2(3f, vyLen);
        }
        if (vectorLabelsText != null)
        {
            vectorLabelsText.text = $"<color=#00F0FF>|v₀|={v0:F0}m/s</color>  θ={theta:F0}°\n<color=#00FFAA>v_x={vx:F1}m/s</color>  <color=#FF9933>v_y={vy0:F1}m/s</color>";
        }

        // Posicionamento Dinâmico do Ápice e Alcance no Gráfico
        float originX = -50f;
        float originY = -55f;
        float graphScale = 1.15f * scaleFactor;

        if (vectorApexMarkerRT != null)
        {
            float apexX = originX + (vxLen * 0.5f);
            float apexY = originY + (vyLen * 0.55f);
            vectorApexMarkerRT.anchoredPosition = new Vector2(apexX, apexY);
        }

        if (vectorRangeMarkerRT != null)
        {
            float rangeX = originX + vxLen;
            vectorRangeMarkerRT.anchoredPosition = new Vector2(rangeX, originY);
        }

        // Atualiza os pontos dinâmicos da parábola no gráfico
        if (parabolaArcDots != null)
        {
            int dotCount = parabolaArcDots.Length;
            for (int i = 0; i < dotCount; i++)
            {
                float tNorm = (float)i / (dotCount - 1); // 0 a 1
                float dotX = originX + (vxLen * tNorm);
                // Equação parabólica normalizada: 4 * H * t * (1 - t)
                float dotY = originY + (vyLen * 0.55f * 4f * tNorm * (1f - tNorm));
                parabolaArcDots[i].anchoredPosition = new Vector2(dotX, dotY);
            }
        }
    }

    [ContextMenu("Construir Visor Tático Completo")]
    public void BuildVisorMenu()
    {
        BuildTacticalVisor(Camera.main != null ? Camera.main.transform : null);
    }

    public static GameObject BuildTacticalVisor(Transform cameraTransform)
    {
        GameObject visorRoot = GameObject.Find("Visor_Tatico_Militar");
        if (visorRoot != null)
        {
            if (Application.isPlaying) Destroy(visorRoot);
            else DestroyImmediate(visorRoot);
        }

        visorRoot = new GameObject("Visor_Tatico_Militar");
        visorRoot.layer = LayerMask.NameToLayer("UI");

        Canvas canvas = visorRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = visorRoot.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 4f;

        visorRoot.AddComponent<GraphicRaycaster>();
        visorRoot.AddComponent<TrackedDeviceGraphicRaycaster>();

        RectTransform rootRT = visorRoot.GetComponent<RectTransform>();
        rootRT.sizeDelta = new Vector2(1280f, 720f);

        if (cameraTransform != null)
        {
            visorRoot.transform.SetParent(cameraTransform, false);
            visorRoot.transform.localPosition = new Vector3(0f, 0f, 2.15f);
            visorRoot.transform.localRotation = Quaternion.identity;
            visorRoot.transform.localScale = Vector3.one * 0.0024f;
        }
        else
        {
            visorRoot.transform.position = new Vector3(0f, 1.55f, 2.15f);
            visorRoot.transform.localScale = Vector3.one * 0.0024f;
        }

        var hudComp = visorRoot.AddComponent<TacticalVisorHUD>();

        Color colBg = new Color(0.04f, 0.07f, 0.16f, 0.94f);      // Azul Escuro
        Color colBorder = new Color(0f, 0.85f, 1f, 0.85f);        // Ciano

        // =========================================================================
        // 1. REGIÃO SUPERIOR: FAIXA ÚNICA ALINHADA (STATUS DA PARTIDA)
        // =========================================================================
        GameObject topBar = CreateCard(visorRoot, "Faixa_Superior_Partida", new Vector2(0f, 295f), new Vector2(980f, 50f), colBg, colBorder);
        hudComp.waveText = CreateLabel(topBar, "⚔ ONDA: 1 / 3", 14, new Color(1.0f, 0.82f, 0.40f), new Vector2(-380f, 0f), new Vector2(160f, 26f), FontStyle.Bold);
        hudComp.timerText = CreateLabel(topBar, "⏱ 01:15", 16, Color.white, new Vector2(-190f, 0f), new Vector2(140f, 28f), FontStyle.Bold);
        hudComp.enemiesRemainingText = CreateLabel(topBar, "🎯 INIMIGOS: 5", 14, new Color(0f, 0.94f, 1f), new Vector2(0f, 0f), new Vector2(160f, 26f), FontStyle.Bold);
        hudComp.scoreText = CreateLabel(topBar, "🏆 PONTOS: 0 pts", 14, new Color(0f, 1f, 0.55f), new Vector2(190f, 0f), new Vector2(150f, 26f), FontStyle.Bold);
        hudComp.silverEarnedText = CreateLabel(topBar, "🪙 PRATA: 0 $P", 14, new Color(1.0f, 0.85f, 0.2f), new Vector2(380f, 0f), new Vector2(150f, 26f), FontStyle.Bold);

        // =========================================================================
        // 2. REGIÃO LATERAL ESQUERDA: CONTROLE DO DISPARO
        // =========================================================================
        GameObject leftCard = CreateCard(visorRoot, "Painel_Controle_Disparo", new Vector2(-445f, -25f), new Vector2(325f, 430f), colBg, colBorder);
        CreateLabel(leftCard, "⚙ CONTROLE DO DISPARO", 13, new Color(0f, 0.95f, 1f), new Vector2(0f, 192f), new Vector2(290f, 22f), FontStyle.Bold);

        // 2.1 Velocidade Inicial
        hudComp.weaponVelocityText = CreateLabel(leftCard, "Velocidade Inicial: 30 m/s", 12, Color.white, new Vector2(0f, 155f), new Vector2(280f, 20f), FontStyle.Bold);
        CreateQuickButton(leftCard, "Btn_Vel_Menos", "-", new Vector2(-120f, 128f), new Vector2(30f, 24f), () => hudComp.AdjustVelocity(-5f));
        GameObject vSliderObj = CreateInteractiveSliderWithHandle(leftCard, new Vector2(0f, 128f), new Vector2(190f, 20f));
        hudComp.velocitySlider = vSliderObj.GetComponent<Slider>();
        hudComp.velocitySlider.minValue = 10f;
        hudComp.velocitySlider.maxValue = 60f;
        CreateQuickButton(leftCard, "Btn_Vel_Mais", "+", new Vector2(120f, 128f), new Vector2(30f, 24f), () => hudComp.AdjustVelocity(+5f));

        // 2.2 Ângulo de Lançamento
        hudComp.weaponAngleText = CreateLabel(leftCard, "Ângulo de Elevação: 45°", 12, Color.white, new Vector2(0f, 92f), new Vector2(280f, 20f), FontStyle.Bold);
        CreateQuickButton(leftCard, "Btn_Ang_Menos", "-", new Vector2(-120f, 65f), new Vector2(30f, 24f), () => hudComp.AdjustAngle(-5f));
        GameObject aSliderObj = CreateInteractiveSliderWithHandle(leftCard, new Vector2(0f, 65f), new Vector2(190f, 20f));
        hudComp.angleSlider = aSliderObj.GetComponent<Slider>();
        hudComp.angleSlider.minValue = 0f;
        hudComp.angleSlider.maxValue = 85f;
        CreateQuickButton(leftCard, "Btn_Ang_Mais", "+", new Vector2(120f, 65f), new Vector2(30f, 24f), () => hudComp.AdjustAngle(+5f));

        // Listeners dos Sliders
        var launcherRef = Object.FindAnyObjectByType<ProjectileLauncher>();
        if (launcherRef != null)
        {
            hudComp.velocitySlider.onValueChanged.AddListener((val) => launcherRef.SetVelocity(val));
            hudComp.angleSlider.onValueChanged.AddListener((val) => launcherRef.SetAngle(val));
        }

        // 2.3 Equipamento Ativo
        CreateLabel(leftCard, "EQUIPAMENTO SELECIONADO", 11, new Color(0.7f, 0.85f, 1f), new Vector2(0f, 30f), new Vector2(280f, 18f), FontStyle.Bold);
        CreateQuickButton(leftCard, "Btn_Arma_Ant", "◀", new Vector2(-120f, 5f), new Vector2(30f, 24f), () => TacticalArmoryManager.Instance?.CyclePreviousWeapon());
        hudComp.weaponNameText = CreateLabel(leftCard, "FUZIL M4 TÁTICO", 12, Color.white, new Vector2(0f, 5f), new Vector2(190f, 22f), FontStyle.Bold);
        CreateQuickButton(leftCard, "Btn_Arma_Prox", "▶", new Vector2(120f, 5f), new Vector2(30f, 24f), () => TacticalArmoryManager.Instance?.CycleNextWeapon());
        hudComp.ammoText = CreateLabel(leftCard, "Munição: 18 / 120", 11, new Color(0.8f, 0.9f, 1f), new Vector2(0f, -18f), new Vector2(280f, 18f));

        // 2.4 Botão Destacado de Disparo
        CreateLaunchButton(leftCard, "Btn_Disparar", "🚀 DISPARAR PROJÉTIL", new Vector2(0f, -58f), new Vector2(270f, 38f), () => hudComp.FireCurrentWeapon());

        // 2.5 Barras de Vida e Escudo Integradas
        CreateResourceBar(leftCard, "Vida", "➕ VIDA", new Color(0.92f, 0.22f, 0.22f), 100, new Vector2(0f, -112f), out Text hpTxt, out RectTransform hpFill);
        hudComp.healthValueText = hpTxt;
        hudComp.healthBarFill = hpFill;

        CreateResourceBar(leftCard, "Escudo", "🛡 ESCUDO", new Color(0.15f, 0.65f, 0.95f), 50, new Vector2(0f, -152f), out Text shdTxt, out RectTransform shdFill);
        hudComp.shieldValueText = shdTxt;
        hudComp.shieldBarFill = shdFill;

        // =========================================================================
        // 3. REGIÃO LATERAL DIREITA: LABORATÓRIO DE FÍSICA
        // =========================================================================
        GameObject rightCard = CreateCard(visorRoot, "Painel_Laboratorio_Fisica", new Vector2(445f, -25f), new Vector2(345f, 430f), colBg, colBorder);
        CreateLabel(rightCard, "🔬 LABORATÓRIO DE FÍSICA", 13, new Color(0f, 0.95f, 1f), new Vector2(0f, 192f), new Vector2(310f, 22f), FontStyle.Bold);

        // 3.1 Sub-painel Gráfico Cartesiano & Vetores
        GameObject graphBox = new GameObject("Grafico_Cartesiano");
        graphBox.transform.SetParent(rightCard.transform, false);
        RectTransform gbRT = graphBox.AddComponent<RectTransform>();
        gbRT.anchoredPosition = new Vector2(0f, 95f);
        gbRT.sizeDelta = new Vector2(315f, 160f);
        var gbImg = graphBox.AddComponent<Image>();
        gbImg.color = new Color(0.02f, 0.04f, 0.08f, 0.95f);
        gbImg.raycastTarget = false;

        // Eixos Cartesianos X e Y
        GameObject axisX = new GameObject("Axis_X");
        axisX.transform.SetParent(graphBox.transform, false);
        RectTransform axRT = axisX.AddComponent<RectTransform>();
        axRT.anchoredPosition = new Vector2(10f, -55f);
        axRT.sizeDelta = new Vector2(190f, 2f);
        axisX.AddComponent<Image>().color = new Color(0.35f, 0.45f, 0.55f, 0.6f);

        GameObject axisY = new GameObject("Axis_Y");
        axisY.transform.SetParent(graphBox.transform, false);
        RectTransform ayRT = axisY.AddComponent<RectTransform>();
        ayRT.anchoredPosition = new Vector2(-50f, 0f);
        ayRT.sizeDelta = new Vector2(2f, 110f);
        axisY.AddComponent<Image>().color = new Color(0.35f, 0.45f, 0.55f, 0.6f);

        // Pontos de Curva da Parábola Dinâmica (15 pontos)
        int arcDotsCount = 15;
        hudComp.parabolaArcDots = new RectTransform[arcDotsCount];
        for (int i = 0; i < arcDotsCount; i++)
        {
            GameObject dotObj = new GameObject($"ArcDot_{i}");
            dotObj.transform.SetParent(graphBox.transform, false);
            RectTransform dRT = dotObj.AddComponent<RectTransform>();
            dRT.sizeDelta = new Vector2(3.5f, 3.5f);
            var dImg = dotObj.AddComponent<Image>();
            dImg.color = new Color(0f, 0.90f, 1f, 0.65f);
            dImg.raycastTarget = false;
            hudComp.parabolaArcDots[i] = dRT;
        }

        // Vetor Vx (Neon Verde)
        GameObject vxObj = new GameObject("Vector_Vx");
        vxObj.transform.SetParent(graphBox.transform, false);
        hudComp.vectorVxRT = vxObj.AddComponent<RectTransform>();
        hudComp.vectorVxRT.pivot = new Vector2(0f, 0.5f);
        hudComp.vectorVxRT.anchoredPosition = new Vector2(-50f, -55f);
        hudComp.vectorVxRT.sizeDelta = new Vector2(60f, 3f);
        vxObj.AddComponent<Image>().color = new Color(0f, 1f, 0.55f, 1f);

        // Vetor Vy (Neon Laranja)
        GameObject vyObj = new GameObject("Vector_Vy");
        vyObj.transform.SetParent(graphBox.transform, false);
        hudComp.vectorVyRT = vyObj.AddComponent<RectTransform>();
        hudComp.vectorVyRT.pivot = new Vector2(0.5f, 0f);
        hudComp.vectorVyRT.anchoredPosition = new Vector2(-50f, -55f);
        hudComp.vectorVyRT.sizeDelta = new Vector2(3f, 60f);
        vyObj.AddComponent<Image>().color = new Color(1f, 0.6f, 0.15f, 1f);

        // Vetor V0 (Neon Ciano Hipotenusa)
        GameObject v0Obj = new GameObject("Vector_V0");
        v0Obj.transform.SetParent(graphBox.transform, false);
        hudComp.vectorV0RT = v0Obj.AddComponent<RectTransform>();
        hudComp.vectorV0RT.pivot = new Vector2(0f, 0.5f);
        hudComp.vectorV0RT.anchoredPosition = new Vector2(-50f, -55f);
        hudComp.vectorV0RT.sizeDelta = new Vector2(85f, 4f);
        v0Obj.AddComponent<Image>().color = new Color(0f, 0.9f, 1f, 1f);

        // Marcador do Ápice (H_max)
        GameObject apexObj = new GameObject("Marker_Apex");
        apexObj.transform.SetParent(graphBox.transform, false);
        hudComp.vectorApexMarkerRT = apexObj.AddComponent<RectTransform>();
        hudComp.vectorApexMarkerRT.sizeDelta = new Vector2(40f, 18f);
        Text apexTxt = apexObj.AddComponent<Text>();
        apexTxt.text = "▲ H_máx";
        apexTxt.fontSize = 9;
        apexTxt.fontStyle = FontStyle.Bold;
        apexTxt.alignment = TextAnchor.MiddleCenter;
        apexTxt.color = new Color(1f, 0.82f, 0.40f, 1f);
        apexTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Marcador de Alcance (R)
        GameObject rangeObj = new GameObject("Marker_Range");
        rangeObj.transform.SetParent(graphBox.transform, false);
        hudComp.vectorRangeMarkerRT = rangeObj.AddComponent<RectTransform>();
        hudComp.vectorRangeMarkerRT.sizeDelta = new Vector2(30f, 18f);
        Text rangeTxt = rangeObj.AddComponent<Text>();
        rangeTxt.text = "● R";
        rangeTxt.fontSize = 9;
        rangeTxt.fontStyle = FontStyle.Bold;
        rangeTxt.alignment = TextAnchor.MiddleCenter;
        rangeTxt.color = new Color(0f, 0.94f, 1f, 1f);
        rangeTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Gravidade (Vermelho Neon para baixo)
        GameObject gObj = new GameObject("Vector_G");
        gObj.transform.SetParent(graphBox.transform, false);
        RectTransform gRT = gObj.AddComponent<RectTransform>();
        gRT.anchoredPosition = new Vector2(115f, 15f);
        gRT.sizeDelta = new Vector2(35f, 50f);
        Text gTxt = gObj.AddComponent<Text>();
        gTxt.text = "<b>g ↓</b>\n9.8";
        gTxt.fontSize = 10;
        gTxt.alignment = TextAnchor.MiddleCenter;
        gTxt.color = new Color(1f, 0.35f, 0.35f, 1f);
        gTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Rótulos numéricos dos vetores
        hudComp.vectorLabelsText = CreateLabel(graphBox, "<color=#00F0FF>|v₀|=30m/s</color>  θ=45°\n<color=#00FFAA>v_x=21.2</color>  <color=#FF9933>v_y=21.2</color>", 10, Color.white, new Vector2(-10f, -65f), new Vector2(180f, 26f));

        // 3.2 Sub-painel Equações Vivas & Valores Científicos
        hudComp.livePhysicsEquationsText = CreateLabel(rightCard, "", 10, Color.white, new Vector2(0f, -95f), new Vector2(310f, 185f));
        hudComp.livePhysicsEquationsText.alignment = TextAnchor.UpperLeft;
        hudComp.livePhysicsEquationsText.lineSpacing = 1.15f;

        // =========================================================================
        // 4. REGIÃO CENTRAL INFERIOR: PAINEL DE ANÁLISE DO DISPARO (PÓS-DISPARO)
        // =========================================================================
        GameObject shotCard = CreateCard(visorRoot, "Painel_Analise_Disparo", new Vector2(0f, -145f), new Vector2(580f, 160f), new Color(0.04f, 0.08f, 0.16f, 0.95f), new Color(0f, 0.85f, 1f, 0.9f));
        hudComp.shotAnalysisCard = shotCard;

        hudComp.shotAnalysisHeaderText = CreateLabel(shotCard, "📊 <b>ANÁLISE DO DISPARO</b> — TEORIA vs SIMULAÇÃO", 12, new Color(0f, 0.95f, 1f), new Vector2(0f, 62f), new Vector2(540f, 22f), FontStyle.Bold);
        hudComp.shotAnalysisTableText = CreateLabel(shotCard, "", 10, Color.white, new Vector2(0f, 0f), new Vector2(540f, 95f));
        hudComp.shotAnalysisTableText.alignment = TextAnchor.UpperLeft;
        hudComp.shotAnalysisTableText.lineSpacing = 1.12f;

        CreateQuickButton(shotCard, "Btn_Fechar_Analise", "✕ FECHAR", new Vector2(230f, 62f), new Vector2(75f, 20f), () => hudComp.HideShotAnalysis());
        shotCard.SetActive(false); // Inicialmente oculto até o primeiro disparo

        // =========================================================================
        // 5. BANNER DE TRANSIÇÃO DE ONDA (Pop-up Central)
        // =========================================================================
        GameObject bannerObj = CreateCard(visorRoot, "Banner_Combate", new Vector2(0f, 140f), new Vector2(620f, 85f), new Color(0.02f, 0.05f, 0.12f, 0.96f), new Color(1f, 0.82f, 0.25f, 0.95f));
        hudComp.combatBannerBadge = bannerObj;
        hudComp.combatBannerTitle = CreateLabel(bannerObj, "⚔ ONDA INICIADA", 16, new Color(1f, 0.82f, 0.25f), new Vector2(0f, 18f), new Vector2(580f, 28f), FontStyle.Bold);
        hudComp.combatBannerSub = CreateLabel(bannerObj, "PREPARE-SE!", 12, Color.white, new Vector2(0f, -14f), new Vector2(580f, 22f));
        bannerObj.SetActive(false);

        // =========================================================================
        // 6. NOTIFICAÇÃO RÁPIDA DE ABATE (Kill Notification)
        // =========================================================================
        GameObject killBadge = CreateCard(visorRoot, "Badge_Kill", new Vector2(0f, 220f), new Vector2(400f, 40f), new Color(0.02f, 0.06f, 0.12f, 0.92f), new Color(0f, 0.9f, 1f, 0.8f));
        hudComp.killNotificationBadge = killBadge;
        hudComp.killNotificationText = CreateLabel(killBadge, "💥 INIMIGO ELIMINADO!", 13, new Color(0f, 0.9f, 1f), Vector2.zero, new Vector2(380f, 26f), FontStyle.Bold);
        killBadge.SetActive(false);

        // =========================================================================
        // 7. PAINEL DE FIM DE JOGO COM FEEDBACK CIENTÍFICO COMPLETO
        // =========================================================================
        GameObject endPanel = CreateCard(visorRoot, "Painel_Fim_De_Jogo", Vector2.zero, new Vector2(760f, 460f), new Color(0.02f, 0.05f, 0.12f, 0.98f), new Color(0f, 0.85f, 1f, 0.95f));
        hudComp.endGamePanelObj = endPanel;

        hudComp.endGameTitleText = CreateLabel(endPanel, "🏆 OPERAÇÃO BALÍSTICA CONCLUÍDA!", 20, new Color(1f, 0.82f, 0.40f), new Vector2(0f, 195f), new Vector2(700f, 34f), FontStyle.Bold);

        GameObject colStats = new GameObject("Coluna_Stats");
        colStats.transform.SetParent(endPanel.transform, false);
        colStats.AddComponent<RectTransform>().anchoredPosition = new Vector2(-190f, 15f);
        colStats.GetComponent<RectTransform>().sizeDelta = new Vector2(320f, 310f);
        hudComp.endGameStatsText = CreateLabel(colStats, "", 12, Color.white, Vector2.zero, new Vector2(320f, 310f));
        hudComp.endGameStatsText.alignment = TextAnchor.UpperLeft;
        hudComp.endGameStatsText.lineSpacing = 1.15f;

        GameObject colPhysics = new GameObject("Coluna_Fisica");
        colPhysics.transform.SetParent(endPanel.transform, false);
        colPhysics.AddComponent<RectTransform>().anchoredPosition = new Vector2(180f, 15f);
        colPhysics.GetComponent<RectTransform>().sizeDelta = new Vector2(340f, 310f);
        hudComp.endGamePhysicsText = CreateLabel(colPhysics, "", 11, Color.white, Vector2.zero, new Vector2(340f, 310f));
        hudComp.endGamePhysicsText.alignment = TextAnchor.UpperLeft;
        hudComp.endGamePhysicsText.lineSpacing = 1.15f;

        CreateLaunchButton(endPanel, "Btn_Reiniciar", "🔄 REINICIAR OPERAÇÃO DE TREINAMENTO", new Vector2(0f, -195f), new Vector2(400f, 40f), () => hudComp.RestartGameFromEndGame());
        endPanel.SetActive(false);

        return visorRoot;
    }

    private static GameObject CreateCard(GameObject parent, string name, Vector2 pos, Vector2 size, Color bgColor, Color borderColor)
    {
        GameObject card = new GameObject(name);
        card.transform.SetParent(parent.transform, false);
        RectTransform rt = card.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var img = card.AddComponent<Image>();
        img.color = bgColor;
        img.raycastTarget = false;

        GameObject border = new GameObject("Borda");
        border.transform.SetParent(card.transform, false);
        RectTransform bRT = border.AddComponent<RectTransform>();
        bRT.anchorMin = Vector2.zero;
        bRT.anchorMax = Vector2.one;
        bRT.sizeDelta = new Vector2(4f, 4f);
        var bImg = border.AddComponent<Image>();
        bImg.color = borderColor;
        bImg.raycastTarget = false;

        GameObject fill = new GameObject("Preenchimento");
        fill.transform.SetParent(border.transform, false);
        RectTransform fRT = fill.AddComponent<RectTransform>();
        fRT.anchorMin = Vector2.zero;
        fRT.anchorMax = Vector2.one;
        fRT.sizeDelta = new Vector2(-4f, -4f);
        var fImg = fill.AddComponent<Image>();
        fImg.color = bgColor;
        fImg.raycastTarget = false;

        return card;
    }

    private static Text CreateLabel(GameObject parent, string text, int fontSize, Color color, Vector2 pos, Vector2 size, FontStyle style = FontStyle.Normal)
    {
        GameObject lbl = new GameObject("Label_" + text.Split(' ')[0]);
        lbl.transform.SetParent(parent.transform, false);
        RectTransform rt = lbl.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Text t = lbl.AddComponent<Text>();
        t.text = text;
        t.fontSize = fontSize;
        t.fontStyle = style;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.supportRichText = true;
        t.raycastTarget = false;
        return t;
    }

    private static void CreateResourceBar(GameObject parent, string name, string label, Color barColor, float maxValue, Vector2 pos, out Text valText, out RectTransform fillRT)
    {
        GameObject barRoot = new GameObject("Bar_" + name);
        barRoot.transform.SetParent(parent.transform, false);
        RectTransform rt = barRoot.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(270f, 24f);

        CreateLabel(barRoot, label, 11, Color.white, new Vector2(-85f, 0f), new Vector2(80f, 20f), FontStyle.Bold);

        GameObject track = new GameObject("Trilho");
        track.transform.SetParent(barRoot.transform, false);
        RectTransform tRT = track.AddComponent<RectTransform>();
        tRT.anchoredPosition = new Vector2(25f, 0f);
        tRT.sizeDelta = new Vector2(130f, 14f);
        var tImg = track.AddComponent<Image>();
        tImg.color = new Color(0.1f, 0.15f, 0.25f, 0.95f);
        tImg.raycastTarget = false;

        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(track.transform, false);
        fillRT = fill.AddComponent<RectTransform>();
        fillRT.anchorMin = new Vector2(0f, 0f);
        fillRT.anchorMax = new Vector2(1f, 1f);
        fillRT.sizeDelta = Vector2.zero;
        var fImg = fill.AddComponent<Image>();
        fImg.color = barColor;
        fImg.raycastTarget = false;

        valText = CreateLabel(barRoot, $"{maxValue:F0}", 11, Color.white, new Vector2(115f, 0f), new Vector2(40f, 20f), FontStyle.Bold);
    }

    private static GameObject CreateInteractiveSliderWithHandle(GameObject parent, Vector2 pos, Vector2 size)
    {
        GameObject sliderObj = new GameObject("Slider");
        sliderObj.transform.SetParent(parent.transform, false);
        RectTransform sRT = sliderObj.AddComponent<RectTransform>();
        sRT.anchoredPosition = pos;
        sRT.sizeDelta = size;

        Slider slider = sliderObj.AddComponent<Slider>();

        GameObject bg = new GameObject("Background");
        bg.transform.SetParent(sliderObj.transform, false);
        RectTransform bgRT = bg.AddComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero;
        bgRT.anchorMax = Vector2.one;
        bgRT.sizeDelta = Vector2.zero;
        Image bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.12f, 0.18f, 0.28f, 0.9f);

        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderObj.transform, false);
        RectTransform faRT = fillArea.AddComponent<RectTransform>();
        faRT.anchorMin = Vector2.zero;
        faRT.anchorMax = Vector2.one;
        faRT.sizeDelta = Vector2.zero;

        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);
        RectTransform fRT = fill.AddComponent<RectTransform>();
        fRT.anchorMin = Vector2.zero;
        fRT.anchorMax = Vector2.one;
        fRT.sizeDelta = Vector2.zero;
        Image fImg = fill.AddComponent<Image>();
        fImg.color = new Color(0f, 0.85f, 1f, 0.95f);

        slider.fillRect = fRT;
        slider.targetGraphic = fImg;

        return sliderObj;
    }

    private static void CreateQuickButton(GameObject parent, string name, string label, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent.transform, false);
        RectTransform rt = btnObj.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = btnObj.AddComponent<Image>();
        img.color = new Color(0.08f, 0.22f, 0.40f, 0.95f);

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;

        ColorBlock cb = btn.colors;
        cb.highlightedColor = new Color(0f, 0.85f, 1f, 1f);
        cb.pressedColor = new Color(0f, 0.5f, 0.8f, 1f);
        btn.colors = cb;

        btn.onClick.AddListener(onClick);

        CreateLabel(btnObj, label, 12, Color.white, Vector2.zero, size, FontStyle.Bold);
    }

    private static void CreateLaunchButton(GameObject parent, string name, string label, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent.transform, false);
        RectTransform rt = btnObj.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = btnObj.AddComponent<Image>();
        img.color = new Color(0f, 0.65f, 0.45f, 0.95f); // Verde-Ciano Destacado

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;

        ColorBlock cb = btn.colors;
        cb.highlightedColor = new Color(0f, 0.95f, 0.65f, 1f);
        cb.pressedColor = new Color(0f, 0.45f, 0.35f, 1f);
        btn.colors = cb;

        btn.onClick.AddListener(onClick);

        CreateLabel(btnObj, label, 13, Color.white, Vector2.zero, size, FontStyle.Bold);
    }
}
