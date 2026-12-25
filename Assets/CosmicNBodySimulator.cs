using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public enum CosmicScenarioPreset
{
    Scenario1_SunEarthMoon = 0,          // CENÁRIO 01 — Sistema Sol–Terra–Lua + Clima/Vida & Força Gravitacional
    Scenario2_InnerSolarSystem = 1,      // CENÁRIO 02 — Sistema Solar Completo (Mercúrio a Plutão — Tabela 3.3 NSSDC)
    Scenario3_ExternalPerturbations = 2  // CENÁRIO 03 — Perturbações Externas (Sistema Solar + Asteroides + Campo Intenso)
}

public enum CosmicCameraMode
{
    Overview = 0,
    InnerSystem = 1,
    FollowSelected = 2
}

/// <summary>
/// Motor Astrofísico Científico do COSMOS VR (Base Científica v1.1):
/// - Integrador Simplético Velocity Verlet (2ª ordem) com potencial suavizado Plummer (ε explícito).
/// - Malha 3D de Poço Gravitacional em tempo real (visualização do potencial Φ = −Σ Gm_j/r_j que afunda ao alterar G ou massa!).
/// - Todos os 9 astros oficiais da Tabela 3.3 (NSSDC): Mercúrio, Vênus, Terra, Marte, Júpiter, Saturno, Urano, Netuno e Plutão.
/// - Experimentos de Clima & Habitabilidade (Efeito Estufa, Luminosidade Solar e Zona Habitável para analisar existência de vida).
/// - Controle direto e acessível da Constante Gravitacional G em todos os cenários.
/// </summary>
public class CosmicNBodySimulator : MonoBehaviour
{
    public static CosmicNBodySimulator Instance { get; private set; }

    public const float SunMassEarth = 332946.0f;
    public const float SunRadiusEarth = 109.1f;
    public const float DefaultGravitationalConstantG = 0.00225f;

    public struct NSSDCPlanetSpec
    {
        public string name;
        public CelestialBodyType bodyType;
        public PlanetVisualProfile profile;
        public float massEarth;
        public float radiusEarth;
        public float flattening;
        public float orbitDistance;
        public float initialAngleDeg;
        public float inclinationDeg;
        public float axialTiltDeg;
        public float waterPct;
        public float tempK;
        public bool hasRings;
        public Color primaryColor;
        public Color secondaryColor;
        public Color orbitTint;
        public string summary;
    }

    /// <summary>
    /// Dados oficiais dos 8 planetas do Sistema Solar (Tabela 3.3 NSSDC — sem Plutão):
    /// 4 Rochosos (Mercúrio, Vênus, Terra, Marte), 2 Gigantes Gasosos (Júpiter, Saturno) e 2 Gigantes de Gelo (Urano, Netuno).
    /// </summary>
    public static readonly NSSDCPlanetSpec[] FullSolarSystemNSSDC = new NSSDCPlanetSpec[]
    {
        new NSSDCPlanetSpec {
            name = "Mercúrio", bodyType = CelestialBodyType.RockyPlanet, profile = PlanetVisualProfile.Mercury,
            massEarth = 0.0553f, radiusEarth = 0.383f, flattening = 0.0f,
            orbitDistance = 12.5f, initialAngleDeg = 228f, inclinationDeg = 7.0f, axialTiltDeg = 0.03f,
            waterPct = 0f, tempK = 440f, hasRings = false,
            primaryColor = new Color(0.62f, 0.60f, 0.58f), secondaryColor = new Color(0.40f, 0.39f, 0.38f),
            orbitTint = new Color(0.64f, 0.72f, 0.84f, 0.26f),
            summary = "1º planeta — Rochoso (0,0553 M_Terra | 0,383 R_Terra). Precessão anômala do periélio exige Relatividade Geral."
        },
        new NSSDCPlanetSpec {
            name = "Vênus", bodyType = CelestialBodyType.RockyPlanet, profile = PlanetVisualProfile.Venus,
            massEarth = 0.815f, radiusEarth = 0.950f, flattening = 0.0f,
            orbitDistance = 16.5f, initialAngleDeg = 300f, inclinationDeg = 3.4f, axialTiltDeg = 177.4f,
            waterPct = 0f, tempK = 737f, hasRings = false,
            primaryColor = new Color(0.95f, 0.78f, 0.38f), secondaryColor = new Color(0.78f, 0.54f, 0.20f),
            orbitTint = new Color(0.84f, 0.78f, 0.56f, 0.26f),
            summary = "2º planeta — Rochoso (0,815 M_Terra | 0,950 R_Terra). Atmosfera densa de CO2 torna a superfície um fluido supercrítico extremo."
        },
        new NSSDCPlanetSpec {
            name = "Terra", bodyType = CelestialBodyType.RockyPlanet, profile = PlanetVisualProfile.Earth,
            massEarth = 1.000f, radiusEarth = 1.000f, flattening = 0.0034f,
            orbitDistance = 21.5f, initialAngleDeg = 258f, inclinationDeg = 0.0f, axialTiltDeg = 23.5f,
            waterPct = 71f, tempK = 288f, hasRings = false,
            primaryColor = new Color(0.14f, 0.52f, 0.24f), secondaryColor = new Color(0.06f, 0.36f, 0.78f),
            orbitTint = new Color(0.32f, 0.72f, 0.98f, 0.36f),
            summary = "3º planeta — Rochoso Referência (1,000 M_Terra | 1,000 R_Terra). Na Zona Habitável com água líquida."
        },
        new NSSDCPlanetSpec {
            name = "Marte", bodyType = CelestialBodyType.RockyPlanet, profile = PlanetVisualProfile.Mars,
            massEarth = 0.107f, radiusEarth = 0.532f, flattening = 0.0065f,
            orbitDistance = 27.0f, initialAngleDeg = 324f, inclinationDeg = 1.85f, axialTiltDeg = 25.2f,
            waterPct = 2f, tempK = 210f, hasRings = false,
            primaryColor = new Color(0.86f, 0.34f, 0.16f), secondaryColor = new Color(0.55f, 0.20f, 0.09f),
            orbitTint = new Color(0.86f, 0.52f, 0.42f, 0.28f),
            summary = "4º planeta — Rochoso (0,107 M_Terra | 0,532 R_Terra). Fronteira interna do Cinturão de Asteroides."
        },
        new NSSDCPlanetSpec {
            name = "Júpiter", bodyType = CelestialBodyType.GasGiant, profile = PlanetVisualProfile.Jupiter,
            massEarth = 317.83f, radiusEarth = 11.21f, flattening = 0.0649f,
            orbitDistance = 39.0f, initialAngleDeg = 235f, inclinationDeg = 1.3f, axialTiltDeg = 3.1f,
            waterPct = 0f, tempK = 165f, hasRings = false,
            primaryColor = new Color(0.88f, 0.68f, 0.48f), secondaryColor = new Color(0.68f, 0.36f, 0.22f),
            orbitTint = new Color(0.90f, 0.72f, 0.52f, 0.30f),
            summary = "5º planeta — Gigante Gasoso H/He (317,83 M_Terra | 11,21 R_Terra). Vira Anã Marrom em 13x e Anã Vermelha em 80x."
        },
        new NSSDCPlanetSpec {
            name = "Saturno", bodyType = CelestialBodyType.GasGiant, profile = PlanetVisualProfile.Saturn,
            massEarth = 95.162f, radiusEarth = 9.449f, flattening = 0.0980f,
            orbitDistance = 53.0f, initialAngleDeg = 292f, inclinationDeg = 2.5f, axialTiltDeg = 26.7f,
            waterPct = 0f, tempK = 134f, hasRings = true,
            primaryColor = new Color(0.94f, 0.85f, 0.58f), secondaryColor = new Color(0.78f, 0.66f, 0.42f),
            orbitTint = new Color(0.92f, 0.84f, 0.60f, 0.30f),
            summary = "6º planeta — Gigante Gasoso H/He (95,162 M_Terra | 9,449 R_Terra). Vira Anã Marrom em 43,4x e Anã Vermelha em 267x."
        },
        new NSSDCPlanetSpec {
            name = "Urano", bodyType = CelestialBodyType.IceGiant, profile = PlanetVisualProfile.Uranus,
            massEarth = 14.536f, radiusEarth = 4.007f, flattening = 0.023f,
            orbitDistance = 66.0f, initialAngleDeg = 212f, inclinationDeg = 0.8f, axialTiltDeg = 97.8f,
            waterPct = 0f, tempK = 76f, hasRings = true,
            primaryColor = new Color(0.52f, 0.88f, 0.94f), secondaryColor = new Color(0.36f, 0.72f, 0.82f),
            orbitTint = new Color(0.55f, 0.88f, 0.95f, 0.26f),
            summary = "7º planeta — Gigante de Gelo (14,536 M_Terra | inclinação 97,8°). Com acréscimo H/He: Anã Marrom em 285x e Anã Vermelha em 1.753x."
        },
        new NSSDCPlanetSpec {
            name = "Netuno", bodyType = CelestialBodyType.IceGiant, profile = PlanetVisualProfile.Neptune,
            massEarth = 17.147f, radiusEarth = 3.883f, flattening = 0.0171f,
            orbitDistance = 78.0f, initialAngleDeg = 326f, inclinationDeg = 1.8f, axialTiltDeg = 28.3f,
            waterPct = 0f, tempK = 72f, hasRings = false,
            primaryColor = new Color(0.18f, 0.40f, 0.94f), secondaryColor = new Color(0.08f, 0.20f, 0.68f),
            orbitTint = new Color(0.34f, 0.56f, 0.96f, 0.26f),
            summary = "8º planeta — Gigante de Gelo (17,147 M_Terra | 3,883 R_Terra). Com acréscimo H/He: Anã Marrom em 241x e Anã Vermelha em 1.486x."
        }
    };

    [Header("Núcleo Físico & Integrador (Velocity Verlet)")]
    public float gravitationalConstantG = DefaultGravitationalConstantG;
    public float gravityMultiplier = 1.0f;
    public bool conserveLinearMomentumOnMassChange = false;
    public float softeningEpsilon = 0.25f;
    [Range(0.0f, 5f)]
    public float timeScale = 1.0f;
    public bool isPaused = false;
    public bool showHabitableZone = false;
    public bool vectorsVisible = true;

    [Header("Telemetria Numérica & Validação (Conservação)")]
    public string activePhysicsModelName = "Problema de 3 Corpos Newtoniano";
    public string activeIntegratorName = "Velocity Verlet (Simplético 2ª ordem)";
    public float simulatedTimeSec = 0f;
    public float lastStepDt = 0.01f;
    public int integrationStepCount = 0;
    public double totalKineticEnergy = 0.0;
    public double totalPotentialEnergy = 0.0;
    public double totalMechanicalEnergy = 0.0;
    public double initialMechanicalEnergy = 0.0;
    public double relativeEnergyDriftPct = 0.0;
    public double totalAngularMomentumMag = 0.0;

    [Header("Estado da Investigação")]
    public CosmicScenarioPreset currentScenario = CosmicScenarioPreset.Scenario1_SunEarthMoon;
    public CosmicCameraMode cameraMode = CosmicCameraMode.Overview;
    public CelestialBody selectedBody;
    public CelestialBody mostPerturbedBody;
    public List<CelestialBody> bodies = new List<CelestialBody>();
    public Vector3 systemBarycenter = Vector3.zero;

    [Header("Parâmetro Ativo e Registro de Eventos")]
    public int activeParamIndex = 0;
    public int perturbedCount = 0;
    public int collisionsCount = 0;
    public int escapedCount = 0;
    public int closeApproachesCount = 0;
    private int intruderSpawnCounter = 0;
    private float nextEventNoticeTime = 0f;
    private readonly HashSet<CelestialBody> reportedEscapes = new HashSet<CelestialBody>();

    [Header("Leitura Científica para o HUD")]
    public string activeHeadline = "";
    public string activeScientificExplanation = "";
    public string activeEquationFormula = "";
    public string activeTheorySummary = "";
    public string activeClassicalVsRelativityText = "";

    [Header("Rótulos dos 5 Controles Inferiores")]
    public string btnY_ActionLabel = "Trocar Variável";
    public string btnA_ActionLabel = "+ Aumentar";
    public string btnX_ActionLabel = "- Diminuir";
    public string btnTime_ActionLabel = "Tempo: 1,0x";
    public string btnB_ActionLabel = "Cenários";

    [Header("Quiz & Ranking")]
    public int quizScore = 0;
    public int quizCorrectCount = 0;

    private Transform bodiesContainer;
    private Transform effectsContainer;
    private GameObject barycenterMarkerObj;

    // Marcadores 3D de Periélio (mais próximo/quente) e Afélio (mais distante/frio) + Linha das Ápsides + Elipse Osculante
    private GameObject perihelionMarkerObj;
    private TextMeshPro perihelionLabel;
    private GameObject aphelionMarkerObj;
    private TextMeshPro aphelionLabel;
    private LineRenderer apsidesAxisLine;
    private LineRenderer osculatingEllipseLine;
    public float lastPerihelionDist = 0f;
    public float lastAphelionDist = 0f;
    public float lastPerihelionTempC = 15f;
    public float lastAphelionTempC = 15f;
    public string lastOrbitHabitabilityNote = "";

    // Malha 3D do Poço Gravitacional (Φ = −Σ Gm_j/r_j) — torna a atração gravitacional visível!
    private GameObject potentialGridObj;
    private Mesh potentialGridMesh;
    private Vector3[] potentialGridVerts;
    private Color[] potentialGridColors;
    private const int GridN = 28;
    private float gridHalfExtent = 44f;

    private readonly float[] timeSteps = { 0.20f, 0.50f, 1.0f, 2.0f, 3.5f };
    private int currentTimeStepIndex = 2;
    private readonly float[] gravitySteps = { 0.25f, 0.50f, 0.75f, 1.0f, 1.50f, 2.25f, 3.50f };
    private int currentGravityStepIndex = 3;
    private bool accelerationsInitialized = false;

    public static string FormatMassEarth(float massEarth)
    {
        if (massEarth >= 1e7f) return $"{massEarth:E2} M_Terra";
        if (massEarth >= 100000f) return $"{massEarth:N0} M_Terra ({massEarth / SunMassEarth:F2} M_Sol)";
        if (massEarth >= 100f) return $"{massEarth:F1} M_Terra";
        if (massEarth >= 1f) return $"{massEarth:F3} M_Terra";
        if (massEarth >= 0.0001f) return $"{massEarth:F4} M_Terra";
        return $"{massEarth:E1} M_Terra";
    }

    public static string FormatGravityMultiplier(float mult)
    {
        if (mult >= 10000f) return $"{mult:E1}x";
        if (mult >= 100f) return $"{mult:F0}x";
        if (mult >= 10f) return $"{mult:F1}x";
        if (mult >= 0.05f) return $"{mult:F2}x";
        return $"{mult:E1}x";
    }

    private void Awake()
    {
        Instance = this;
        LabVR_HUDBuilder.PurgeAllLegacyStructures();
        EnsureContainers();
    }

    private void Start()
    {
        if (bodies.Count == 0)
            LoadScenario(CosmicScenarioPreset.Scenario1_SunEarthMoon);
        SetSimulationVisibility(CosmicSandboxHUD.Instance == null || CosmicSandboxHUD.Instance.appState == CosmicAppState.ActiveSimulation);
    }

    public void SetSimulationVisibility(bool visible)
    {
        EnsureContainers();
        if (bodiesContainer != null) bodiesContainer.gameObject.SetActive(visible);
        if (effectsContainer != null) effectsContainer.gameObject.SetActive(visible);
    }

    public void ToggleVectorsVisibility()
    {
        vectorsVisible = !vectorsVisible;
        ApplyVectorsVisibility();
        if (potentialGridObj != null) potentialGridObj.SetActive(vectorsVisible);
        UpdateScientificBanner(
            vectorsVisible ? "VISUALIZAÇÃO GRAVITACIONAL ATIVADA (Fg + Poço Φ)" : "VISUALIZAÇÃO GRAVITACIONAL OCULTA",
            vectorsVisible
                ? "Setas laranjas = Força Gravitacional (Fg = Gm₁m₂/r²); setas verdes = Velocidade (v); malha = Poço de Potencial Gravitacional Φ = −GM/r."
                : "Vetores de força e malha de potencial ocultos. Aperte [F] para exibir novamente."
        );
    }

    public void ToggleHabitableZone()
    {
        showHabitableZone = !showHabitableZone;
        for (int i = 0; i < bodies.Count; i++)
            if (bodies[i] != null) bodies[i].UpdateHabitableZoneVisual();

        UpdateScientificBanner(
            showHabitableZone ? "ZONA HABITÁVEL (FAIXA GOLDILOCKS) EXIBIDA" : "ZONA HABITÁVEL OCULTA",
            showHabitableZone
                ? "A faixa verde mostra a região onde a radiação solar permite água líquida (0°C–50°C) na superfície de um planeta rochoso com atmosfera."
                : "Faixa visual da Zona Habitável desativada. Aperte [H] para exibir."
        );
    }

    public void TogglePause()
    {
        isPaused = !isPaused;
        RefreshButtonLabels();
    }

    public void CycleGravityConstant(int dir = 1)
    {
        StepGravityConstantUnbounded(dir > 0 ? 1f : -1f);
    }

    /// <summary>
    /// Ajuste contínuo e praticamente ilimitado da Constante Gravitacional G (0,0001x até 10^8x!):
    /// permite observar crescimento contínuo da atração gravitacional (ou gravidade quase nula!).
    /// </summary>
    public void StepGravityConstantUnbounded(float sign)
    {
        float factor = sign > 0f ? 1.32f : (1f / 1.32f);
        gravityMultiplier = Mathf.Clamp(gravityMultiplier * factor, 0.0001f, 1e8f);
        if (Mathf.Abs(gravityMultiplier - 1.0f) < 0.06f) gravityMultiplier = 1.0f;
        gravitationalConstantG = DefaultGravitationalConstantG * gravityMultiplier;
        RecaptureInitialEnergyReference();

        string gLabel = FormatGravityMultiplier(gravityMultiplier);
        if (gravityMultiplier > 1.05f)
        {
            UpdateScientificBanner(
                $"CONSTANTE GRAVITACIONAL AUMENTADA: G = {gLabel} (Segure A para crescer sem limite!)",
                "Pela Lei da Gravitação Universal de Newton, elevar G multiplica todas as forças de atração (setas laranjas crescem e o poço gravitacional afunda)."
            );
        }
        else if (gravityMultiplier < 0.95f)
        {
            UpdateScientificBanner(
                $"CONSTANTE GRAVITACIONAL REDUZIDA: G = {gLabel} (Segure X para aproximar de zero!)",
                "Com G menor, a Velocidade de Escape cai pela Lei da Gravitação Universal — os planetas vencem a atração e dispersam-se pelo espaço!"
            );
        }
        else
        {
            UpdateScientificBanner(
                "CONSTANTE GRAVITACIONAL NO EQUILÍBRIO: G = 1,00x",
                "Constante G no valor de referência do modelo newtoniano adotado."
            );
        }
        RefreshButtonLabels();
    }

    public void ToggleMomentumConservationMode()
    {
        conserveLinearMomentumOnMassChange = !conserveLinearMomentumOnMassChange;
        if (conserveLinearMomentumOnMassChange)
        {
            UpdateScientificBanner(
                "HIPÓTESE DE MASSA: Conservação de Momento Linear (p = m · v)",
                "Teoria: Ao aumentar a massa sem energia externa, v diminui (v' = m·v/m'), reduzindo energia cinética e alongando a órbita em elipse."
            );
        }
        else
        {
            UpdateScientificBanner(
                "HIPÓTESE DE MASSA: Velocidade Mantida (Massa de Teste se Cancela)",
                "Teoria: Como GMm/r² = mv²/r → v = √(GM/r), a massa m cancela-se na aceleração, alterando apenas o baricentro e os vizinhos."
            );
        }
        RefreshButtonLabels();
    }

    public CelestialBody FindNearestStar(Vector3 pos)
    {
        CelestialBody best = null; float bestD = float.MaxValue;
        for (int i = 0; i < bodies.Count; i++)
        {
            CelestialBody b = bodies[i];
            if (b != null && b.bodyType == CelestialBodyType.Star)
            {
                float d = (b.transform.position - pos).sqrMagnitude;
                if (d < bestD) { bestD = d; best = b; }
            }
        }
        return best;
    }

    public CelestialBody FindMostMassiveBody()
    {
        CelestialBody best = null; float bestM = -1f;
        for (int i = 0; i < bodies.Count; i++)
        {
            CelestialBody b = bodies[i];
            if (b != null && b.bodyType != CelestialBodyType.Debris && b.bodyType != CelestialBodyType.SupernovaNebula && b.mass > bestM)
            { bestM = b.mass; best = b; }
        }
        return best;
    }

    public void SelectBodyExplicit(CelestialBody body, bool focusCamera = false)
    {
        if (body == null) return;
        selectedBody = body;
        if (focusCamera)
        {
            cameraMode = CosmicCameraMode.FollowSelected;
            MobileVRRig.Instance?.ResetOrbitInspectAngles();
        }
        RefreshActiveBanner();
        RefreshButtonLabels();
    }

    public void CycleCameraMode()
    {
        if (currentScenario == CosmicScenarioPreset.Scenario1_SunEarthMoon)
            cameraMode = cameraMode == CosmicCameraMode.Overview ? CosmicCameraMode.FollowSelected : CosmicCameraMode.Overview;
        else
            cameraMode = (CosmicCameraMode)(((int)cameraMode + 1) % 3);

        if (MobileVRRig.Instance != null)
        {
            if (cameraMode == CosmicCameraMode.FollowSelected) MobileVRRig.Instance.ResetOrbitInspectAngles();
            else MobileVRRig.Instance.ApplyVantagePointForMode(currentScenario, cameraMode);
        }
    }

    public string GetCameraModeLabel()
    {
        if (cameraMode == CosmicCameraMode.FollowSelected && selectedBody != null)
            return $"Foco: {selectedBody.bodyName}";
        if (cameraMode == CosmicCameraMode.InnerSystem)
            return "Sist. Interno";
        return "Visão Geral";
    }

    // =========================================================================
    // QUIZ & RANKING
    // =========================================================================
    public void ResetQuizResults() { quizScore = 0; quizCorrectCount = 0; }
    public void RecordQuizAnswer(bool isCorrect, int pointsValue) { if (isCorrect) { quizCorrectCount++; quizScore += pointsValue; } }

    public string GetGamifiedRankTitle()
    {
        if (quizScore >= 1200) return "PESQUISADOR SÊNIOR (4/4 ACERTOS)";
        if (quizScore >= 900) return "ASTROFÍSICO DE ELITE (3/4 ACERTOS)";
        if (quizScore >= 600) return "EXPLORADOR ORBITAL (2/4 ACERTOS)";
        if (quizScore >= 300) return "OBSERVADOR CIENTÍFICO (1/4 ACERTO)";
        return "CADETE EM TREINAMENTO (0/4 ACERTOS)";
    }

    public void SaveQuizScoreToRanking()
    {
        string pName = (CosmicSandboxHUD.Instance != null && !string.IsNullOrWhiteSpace(CosmicSandboxHUD.Instance.playerName))
            ? CosmicSandboxHUD.Instance.playerName : "EXPLORADOR";
        List<(string name, int score)> entries = GetSavedLeaderboardRaw();
        int idx = entries.FindIndex(e => e.name.Equals(pName, System.StringComparison.OrdinalIgnoreCase));
        if (idx >= 0) { if (quizScore >= entries[idx].score) entries[idx] = (pName, quizScore); }
        else entries.Add((pName, quizScore));
        entries.Sort((a, b) => b.score.CompareTo(a.score));
        int saveCount = Mathf.Min(entries.Count, 8);
        PlayerPrefs.SetInt("CosmosVR_QuizRankCount", saveCount);
        for (int i = 0; i < saveCount; i++)
        {
            PlayerPrefs.SetString($"CosmosVR_QuizRankName_{i}", entries[i].name);
            PlayerPrefs.SetInt($"CosmosVR_QuizRankScore_{i}", entries[i].score);
        }
        PlayerPrefs.Save();
    }

    private List<(string name, int score)> GetSavedLeaderboardRaw()
    {
        List<(string name, int score)> list = new List<(string name, int score)>();
        int count = PlayerPrefs.GetInt("CosmosVR_QuizRankCount", 0);
        for (int i = 0; i < count; i++)
            list.Add((PlayerPrefs.GetString($"CosmosVR_QuizRankName_{i}", "EXPLORADOR"), PlayerPrefs.GetInt($"CosmosVR_QuizRankScore_{i}", 0)));
        return list;
    }

    public List<(string name, int score)> GetGamifiedLeaderboard()
    {
        List<(string name, int score)> list = GetSavedLeaderboardRaw();
        string curName = (CosmicSandboxHUD.Instance != null && !string.IsNullOrWhiteSpace(CosmicSandboxHUD.Instance.playerName))
            ? CosmicSandboxHUD.Instance.playerName : "EXPLORADOR";
        if (!list.Exists(e => e.name.Equals(curName, System.StringComparison.OrdinalIgnoreCase))) list.Add((curName, quizScore));
        (string, int)[] defaults = { ("ISAAC NEWTON", 1100), ("JOHANNES KEPLER", 900), ("ALBERT EINSTEIN", 950), ("GALILEU GALILEI", 600) };
        foreach (var d in defaults)
        {
            if (list.Count >= 5) break;
            if (!list.Exists(e => e.name.Equals(d.Item1, System.StringComparison.OrdinalIgnoreCase))) list.Add(d);
        }
        list.Sort((a, b) => b.score.CompareTo(a.score));
        return list;
    }

    private void EnsureContainers()
    {
        if (bodiesContainer == null)
        {
            Transform existing = transform.Find("Corpos_Celestes_Ativos");
            if (existing != null) bodiesContainer = existing;
            else { GameObject obj = new GameObject("Corpos_Celestes_Ativos"); obj.transform.SetParent(transform, false); bodiesContainer = obj.transform; }
        }
        if (effectsContainer == null)
        {
            Transform existing = transform.Find("Efeitos_Cataclismicos");
            if (existing != null) effectsContainer = existing;
            else { GameObject obj = new GameObject("Efeitos_Cataclismicos"); obj.transform.SetParent(transform, false); effectsContainer = obj.transform; }
        }
    }

    // =========================================================================
    // MALHA 3D DE POÇO GRAVITACIONAL (POTENCIAL Φ = −Σ G·m_j / √(r² + s²))
    // =========================================================================
    private void BuildPotentialWellGrid(float halfExtent)
    {
        EnsureContainers();
        gridHalfExtent = halfExtent;
        if (potentialGridObj != null)
        {
            if (Application.isPlaying) Destroy(potentialGridObj);
            else DestroyImmediate(potentialGridObj);
        }

        potentialGridObj = new GameObject("GravitationalPotentialWell_Grid");
        potentialGridObj.transform.SetParent(effectsContainer, false);
        MeshFilter mf = potentialGridObj.AddComponent<MeshFilter>();
        MeshRenderer mr = potentialGridObj.AddComponent<MeshRenderer>();

        potentialGridMesh = new Mesh { name = "GravityWellMesh" };
        int vertsCount = GridN * GridN;
        potentialGridVerts = new Vector3[vertsCount];
        potentialGridColors = new Color[vertsCount];

        List<int> lineIndices = new List<int>(GridN * (GridN - 1) * 4);
        for (int z = 0; z < GridN; z++)
        {
            for (int x = 0; x < GridN; x++)
            {
                int i = z * GridN + x;
                if (x < GridN - 1) { lineIndices.Add(i); lineIndices.Add(i + 1); }
                if (z < GridN - 1) { lineIndices.Add(i); lineIndices.Add(i + GridN); }
            }
        }

        potentialGridMesh.vertices = potentialGridVerts;
        potentialGridMesh.colors = potentialGridColors;
        potentialGridMesh.SetIndices(lineIndices.ToArray(), MeshTopology.Lines, 0);
        mf.sharedMesh = potentialGridMesh;

        Material gridMat = CelestialBody.CreateURPTransparentMaterial(new Color(0.28f, 0.58f, 0.96f, 0.34f), null, true);
        mr.sharedMaterial = gridMat;
        potentialGridObj.SetActive(vectorsVisible);
        UpdatePotentialWellGrid();
    }

    private void UpdatePotentialWellGrid()
    {
        if (potentialGridObj == null || !potentialGridObj.activeSelf || potentialGridMesh == null) return;

        float baseY = -4.2f;
        float step = (gridHalfExtent * 2f) / (GridN - 1);
        float softSq = 28.0f;
        float depthGain = 0.00042f * gravityMultiplier;

        for (int gz = 0; gz < GridN; gz++)
        {
            float wz = -gridHalfExtent + gz * step;
            for (int gx = 0; gx < GridN; gx++)
            {
                float wx = -gridHalfExtent + gx * step;
                float dip = 0f;

                for (int b = 0; b < bodies.Count; b++)
                {
                    CelestialBody body = bodies[b];
                    if (body == null || body.mass < 50f || body.bodyType == CelestialBodyType.Debris || body.bodyType == CelestialBodyType.SupernovaNebula)
                        continue;
                    Vector3 bp = body.transform.position;
                    float dx = wx - bp.x;
                    float dz = wz - bp.z;
                    float rSoft = Mathf.Sqrt(dx * dx + dz * dz + softSq);
                    dip += (body.mass * depthGain) / rSoft;
                }

                dip = Mathf.Min(dip, 20.0f);
                int idx = gz * GridN + gx;
                potentialGridVerts[idx] = new Vector3(wx, baseY - dip, wz);
            }
        }

        potentialGridMesh.vertices = potentialGridVerts;
        potentialGridMesh.RecalculateBounds();
    }

    // =========================================================================
    // INTEGRADOR SIMPLÉTICO VELOCITY VERLET
    // =========================================================================
    private void FixedUpdate()
    {
        if (CosmicSandboxHUD.Instance != null && CosmicSandboxHUD.Instance.appState != CosmicAppState.ActiveSimulation)
            return;
        if (isPaused || timeScale <= 0.001f || bodies.Count == 0) return;

        // 4 subpassos por FixedUpdate (6 em tempo acelerado) garantem >700 passos por órbita lunar em Velocity Verlet!
        int subSteps = timeScale >= 1.5f ? 6 : 4;
        float dt = (Time.fixedDeltaTime * timeScale) / subSteps;
        lastStepDt = dt;

        for (int s = 0; s < subSteps; s++)
        {
            StepVelocityVerlet(dt);
            simulatedTimeSec += dt;
            integrationStepCount++;
        }
    }

    private void Update()
    {
        if (CosmicSandboxHUD.Instance != null && CosmicSandboxHUD.Instance.appState != CosmicAppState.ActiveSimulation)
            return;

        float dt = isPaused ? 0f : (Time.deltaTime * Mathf.Max(timeScale, 0.25f));
        for (int i = bodies.Count - 1; i >= 0; i--)
        {
            CelestialBody b = bodies[i];
            if (b == null) { bodies.RemoveAt(i); continue; }
            b.UpdateThermodynamics(bodies, dt);
        }

        AnalyzeSystemDynamicsAndConservation();
        UpdatePotentialWellGrid();
    }

    private bool ComputeAllAccelerations(bool detectCollisions)
    {
        int count = bodies.Count;
        for (int i = 0; i < count; i++)
        {
            if (bodies[i] != null)
            {
                bodies[i].acceleration = Vector3.zero;
                bodies[i].netGravitationalForce = 0f;
                bodies[i].dominantAttractor = null;
                bodies[i].dominantForceMag = 0f;
                bodies[i].totalPairwiseForceMag = 0f;
            }
        }

        float epsSq = softeningEpsilon * softeningEpsilon;

        for (int i = 0; i < count; i++)
        {
            CelestialBody bi = bodies[i];
            if (bi == null || bi.bodyType == CelestialBodyType.SupernovaNebula) continue;

            for (int j = i + 1; j < count; j++)
            {
                CelestialBody bj = bodies[j];
                if (bj == null || bj.bodyType == CelestialBodyType.SupernovaNebula) continue;
                if (bi.bodyType == CelestialBodyType.Debris && bj.bodyType == CelestialBodyType.Debris) continue;

                Vector3 diff = bj.transform.position - bi.transform.position;
                float distSq = diff.sqrMagnitude;
                float dist = Mathf.Sqrt(distSq);

                if (detectCollisions)
                {
                    float colThresh = (bi.radius + bj.radius) * 0.85f;
                    if (dist < colThresh && dist > 0.0001f)
                    {
                        ResolveCollision(bi, bj);
                        return true;
                    }
                }

                float softDistSq = distSq + epsSq;
                float invSoftDist3 = 1.0f / (softDistSq * Mathf.Sqrt(softDistSq));

                Vector3 accelVecI = diff * (gravitationalConstantG * bj.mass * invSoftDist3);
                Vector3 accelVecJ = -diff * (gravitationalConstantG * bi.mass * invSoftDist3);
                float forceMag = accelVecI.magnitude * bi.mass;

                bi.acceleration += accelVecI;
                bj.acceleration += accelVecJ;
                bi.netGravitationalForce += forceMag;
                bj.netGravitationalForce += forceMag;

                if (bj.bodyType != CelestialBodyType.Debris)
                {
                    bi.totalPairwiseForceMag += forceMag;
                    if (forceMag > bi.dominantForceMag) { bi.dominantForceMag = forceMag; bi.dominantAttractor = bj; }
                }
                if (bi.bodyType != CelestialBodyType.Debris)
                {
                    bj.totalPairwiseForceMag += forceMag;
                    if (forceMag > bj.dominantForceMag) { bj.dominantForceMag = forceMag; bj.dominantAttractor = bi; }
                }
            }
        }
        return false;
    }

    private void StepVelocityVerlet(float dt)
    {
        if (!accelerationsInitialized) { ComputeAllAccelerations(false); accelerationsInitialized = true; }

        int count = bodies.Count;
        for (int i = 0; i < count; i++)
        {
            CelestialBody b = bodies[i];
            if (b == null || b.bodyType == CelestialBodyType.SupernovaNebula) continue;
            Vector3 safeAcc = Vector3.ClampMagnitude(b.acceleration, 12000f);
            b.velocity += 0.5f * safeAcc * dt;
            if (!float.IsFinite(b.velocity.x) || !float.IsFinite(b.velocity.y) || !float.IsFinite(b.velocity.z))
                b.velocity = Vector3.zero;
            Vector3 stepDelta = Vector3.ClampMagnitude(b.velocity * dt, 120f);
            b.transform.position += stepDelta;
        }

        if (ComputeAllAccelerations(true)) { accelerationsInitialized = false; return; }

        count = bodies.Count;
        for (int i = 0; i < count; i++)
        {
            CelestialBody b = bodies[i];
            if (b == null || b.bodyType == CelestialBodyType.SupernovaNebula) continue;
            Vector3 safeAcc = Vector3.ClampMagnitude(b.acceleration, 12000f);
            b.velocity += 0.5f * safeAcc * dt;
            if (!float.IsFinite(b.velocity.x) || !float.IsFinite(b.velocity.y) || !float.IsFinite(b.velocity.z))
                b.velocity = Vector3.zero;
        }
    }

    private void RecaptureInitialEnergyReference()
    {
        ComputeEnergyAndAngularMomentum();
        initialMechanicalEnergy = totalMechanicalEnergy;
    }

    private void ComputeEnergyAndAngularMomentum()
    {
        double K = 0.0, U = 0.0;
        Vector3 L = Vector3.zero;
        float epsSq = softeningEpsilon * softeningEpsilon;

        for (int i = 0; i < bodies.Count; i++)
        {
            CelestialBody bi = bodies[i];
            if (bi == null || bi.bodyType == CelestialBodyType.Debris || bi.bodyType == CelestialBodyType.SupernovaNebula) continue;

            K += 0.5 * bi.mass * bi.velocity.sqrMagnitude;
            L += Vector3.Cross(bi.transform.position - systemBarycenter, bi.velocity * bi.mass);

            for (int j = i + 1; j < bodies.Count; j++)
            {
                CelestialBody bj = bodies[j];
                if (bj == null || bj.bodyType == CelestialBodyType.Debris || bj.bodyType == CelestialBodyType.SupernovaNebula) continue;
                float rSoft = Mathf.Sqrt((bj.transform.position - bi.transform.position).sqrMagnitude + epsSq);
                U -= (gravitationalConstantG * (double)bi.mass * (double)bj.mass) / rSoft;
            }
        }

        totalKineticEnergy = K; totalPotentialEnergy = U; totalMechanicalEnergy = K + U;
        totalAngularMomentumMag = L.magnitude;
        relativeEnergyDriftPct = System.Math.Abs(initialMechanicalEnergy) > 1e-4
            ? System.Math.Abs((totalMechanicalEnergy - initialMechanicalEnergy) / initialMechanicalEnergy) * 100.0
            : 0.0;
    }

    private void ResolveCollision(CelestialBody a, CelestialBody b)
    {
        if (a == null || b == null) return;
        CelestialBody survivor = a.mass >= b.mass ? a : b;
        CelestialBody absorbed = survivor == a ? b : a;

        Vector3 impactPos = Vector3.Lerp(survivor.transform.position, absorbed.transform.position, 0.5f);
        float newMass = survivor.mass + absorbed.mass;
        survivor.velocity = (survivor.mass * survivor.velocity + absorbed.mass * absorbed.velocity) / Mathf.Max(newMass, 0.0001f);
        survivor.mass = newMass;
        survivor.cataclysmicHeatBonusK += 680f;
        survivor.UpdateRadiusFromMass();

        if (absorbed.bodyType != CelestialBodyType.Debris)
        {
            collisionsCount++;
            StartCoroutine(SpawnRingWaveCoroutine(impactPos, new Color(0.95f, 0.56f, 0.20f), Mathf.Max(survivor.radius * 3.5f, 4.5f), 0.9f));
            SpawnImpactDebris(impactPos, survivor.velocity, survivor.radius, 5);
            UpdateScientificBanner(
                $"COLISÃO INELÁSTICA: {absorbed.bodyName.ToUpper()} + {survivor.bodyName.ToUpper()}",
                $"Fusão com conservação de momento linear p_f = m₁v₁ + m₂v₂ (Nova massa = {FormatMassEarth(newMass)}). Energia cinética relativa dissipada em calor."
            );
            nextEventNoticeTime = Time.time + 2.0f;
        }

        if (selectedBody == absorbed) selectedBody = survivor;
        bodies.Remove(absorbed);
        Destroy(absorbed.gameObject);
        RecaptureInitialEnergyReference();
    }

    public void UpdateScientificBanner(string headline, string explanation)
    {
        activeHeadline = headline;
        activeScientificExplanation = explanation;
        CosmicSandboxHUD.Instance?.NotifyInterferenceExplanation(headline, explanation);
    }

    // =========================================================================
    // CARREGAMENTO DOS 3 CENÁRIOS INVESTIGATIVOS
    // =========================================================================
    public void ClearAllBodies()
    {
        StopAllCoroutines();
        EnsureContainers();
        bodies.Clear();
        selectedBody = null;
        mostPerturbedBody = null;
        reportedEscapes.Clear();
        accelerationsInitialized = false;
        simulatedTimeSec = 0f; integrationStepCount = 0;
        perturbedCount = 0; collisionsCount = 0; escapedCount = 0; closeApproachesCount = 0;
        intruderSpawnCounter = 0;
        potentialGridObj = null;
        perihelionMarkerObj = null; perihelionLabel = null;
        aphelionMarkerObj = null; aphelionLabel = null;
        apsidesAxisLine = null; osculatingEllipseLine = null;

        if (barycenterMarkerObj != null)
        {
            if (Application.isPlaying) Destroy(barycenterMarkerObj);
            else DestroyImmediate(barycenterMarkerObj);
            barycenterMarkerObj = null;
        }

        for (int i = bodiesContainer.childCount - 1; i >= 0; i--)
        {
            if (Application.isPlaying) Destroy(bodiesContainer.GetChild(i).gameObject);
            else DestroyImmediate(bodiesContainer.GetChild(i).gameObject);
        }
        for (int i = effectsContainer.childCount - 1; i >= 0; i--)
        {
            if (Application.isPlaying) Destroy(effectsContainer.GetChild(i).gameObject);
            else DestroyImmediate(effectsContainer.GetChild(i).gameObject);
        }
    }

    public void LoadScenario(CosmicScenarioPreset preset)
    {
        ClearAllBodies();
        currentScenario = preset;
        cameraMode = CosmicCameraMode.Overview;
        activeParamIndex = 0;
        currentTimeStepIndex = 2; timeScale = 1.0f;
        currentGravityStepIndex = 3; gravityMultiplier = 1.0f; gravitationalConstantG = DefaultGravitationalConstantG;
        isPaused = false;
        vectorsVisible = true;
        showHabitableZone = (preset == CosmicScenarioPreset.Scenario1_SunEarthMoon); // Zona Habitável visível no Cenário 1!

        switch (preset)
        {
            case CosmicScenarioPreset.Scenario1_SunEarthMoon:
                BuildScenario1_SunEarthMoon();
                BuildPotentialWellGrid(44f);
                break;
            case CosmicScenarioPreset.Scenario2_InnerSolarSystem:
                BuildScenario2_FullSolarSystem();
                BuildPotentialWellGrid(86f);
                break;
            case CosmicScenarioPreset.Scenario3_ExternalPerturbations:
                BuildScenario3_ExternalPerturbations();
                BuildPotentialWellGrid(86f);
                break;
        }

        ComputeAllAccelerations(false);
        accelerationsInitialized = true;
        RecaptureInitialEnergyReference();
        ApplyVectorsVisibility();

        if (MobileVRRig.Instance != null)
            MobileVRRig.Instance.ApplyVantagePointForMode(preset, cameraMode);

        RefreshButtonLabels();
    }

    // -------------------------------------------------------------------------
    // CENÁRIO 01 — SOL–TERRA–LUA (ÓRBITA LUNAR 100% ESTÁVEL + PERIÉLIO/AFÉLIO & CLIMA)
    // -------------------------------------------------------------------------
    private void BuildScenario1_SunEarthMoon()
    {
        activePhysicsModelName = "Problema de 3 Corpos Newtoniano (Sol–Terra–Lua) + Periélio/Afélio & Clima";

        CelestialBody sun = CreateSunBody("Sol", SunMassEarth, isSinglePlanetFocus: true);

        // Parâmetros calibrados pelo Critério de Estabilidade de Hénon na Esfera de Hill:
        // r_H = dEarth * (m_Terra / (3 * M_Sol))^(1/3) = 21,5 * (28000 / 998838)^(1/3) ≈ 6,53 u.
        // Limite prógrado de longo prazo = 0,48 * r_H ≈ 3,14 u → Lua em dMoon = 2,60 u (0,40 * r_H) fica 100% ESTÁVEL!
        float dEarth = 21.5f;         // Centro exato da Zona Habitável (15°C)!
        float earthSimMass = 28000f;  // Massa de escala VR para Esfera de Hill ampla e estável
        float moonMass = 0.0123f;
        float epsSq = softeningEpsilon * softeningEpsilon;

        // Velocidade relativa exata de 2 corpos compensada pelo potencial Plummer + excentricidade leve natural (e ≈ 0,02)
        float mTot = sun.mass + earthSimMass + moonMass;
        float rESSoft3 = (dEarth * dEarth + epsSq) * Mathf.Sqrt(dEarth * dEarth + epsSq);
        float vRelES = Mathf.Sqrt(gravitationalConstantG * mTot * dEarth * dEarth / rESSoft3) * 1.010f;

        // Posicionamento e velocidades no referencial baricêntrico exato (baricentro em repouso na origem!)
        float sunFrac = earthSimMass / mTot;
        float earthFrac = sun.mass / mTot;
        sun.transform.position = new Vector3(0f, 0f, dEarth * sunFrac);
        sun.velocity = new Vector3(-vRelES * sunFrac, 0f, 0f);

        Vector3 earthPos = new Vector3(0f, 0f, -dEarth * earthFrac);
        Vector3 earthVel = new Vector3(vRelES * earthFrac, 0f, 0f);

        CelestialBody earth = CreateCelestialBody(
            "Terra", CelestialBodyType.RockyPlanet, PlanetVisualProfile.Earth,
            earthSimMass, 1.000f, 1.000f, 0.0034f, 1.20f,
            earthPos, earthVel,
            new Color(0.14f, 0.52f, 0.24f), new Color(0.06f, 0.36f, 0.78f),
            71f, 23.5f, 288f, false, "Terra Blue Marble — órbita na Zona Habitável com Lua estável na Esfera de Hill.", sun, 0f, new Color(0.32f, 0.72f, 0.98f, 0.32f)
        );
        earth.initialOrbitRadius = dEarth;

        // Velocidade tangencial exata da Lua ao redor da Terra (compensada para o potencial Plummer!)
        float dMoon = 2.60f;
        float rEMSoft3 = (dMoon * dMoon + epsSq) * Mathf.Sqrt(dMoon * dMoon + epsSq);
        float vMoonRel = Mathf.Sqrt(gravitationalConstantG * (earthSimMass + moonMass) * dMoon * dMoon / rEMSoft3);

        CelestialBody moon = CreateCelestialBody(
            "Lua", CelestialBodyType.Moon, PlanetVisualProfile.Moon,
            moonMass, 0.0123f, 0.273f, 0.0012f, 0.34f,
            earth.transform.position + new Vector3(dMoon, 0f, 0f),
            earth.velocity + new Vector3(0f, 0f, vMoonRel),
            new Color(0.75f, 0.75f, 0.74f), new Color(0.36f, 0.36f, 0.38f),
            0f, 6.7f, 220f, false, "Satélite natural em órbita estável dentro da Esfera de Hill da Terra (d = 0,40 r_H).", earth, 0f, new Color(0.70f, 0.78f, 0.88f, 0.22f)
        );
        moon.initialOrbitRadius = dMoon;

        // Conserva momento total exato do par Terra-Lua
        earth.velocity -= new Vector3(0f, 0f, vMoonRel) * (moonMass / earthSimMass);
        selectedBody = earth;

        activeTheorySummary =
            "<color=#60A5FA><b>CENÁRIO 01 — SOL–TERRA–LUA, PERIÉLIO/AFÉLIO & CLIMA</b></color>\n\n" +
            "• <b>Estabilidade da Lua (Esfera de Hill):</b> a Lua orbita a Terra dentro da zona de estabilidade prógrada (abaixo de 48% do raio de Hill). Afastá-la demais faz a gravidade do Sol capturá-la!\n\n" +
            "• <b>Periélio e Afélio (Marcadores 3D):</b> o <b>Periélio</b> (laranja) é o ponto mais próximo e mais quente da órbita; o <b>Afélio</b> (azul) é o ponto mais distante e mais frio.\n\n" +
            "• <b>Zona Habitável & Qualidade de Vida:</b> alterar a velocidade orbital (v) alonga a órbita em elipse — se a Terra cruzar as bordas da faixa verde, sofre extremos de calor no Periélio e frio no Afélio!";

        activeClassicalVsRelativityText = BuildStandardClassicalVsGRText(
            "O movimento acoplado Sol–Terra–Lua, a estabilidade na Esfera de Hill, Periélio/Afélio (Leis de Kepler), Conservação de Energia/Momento e a variação climática ao longo da órbita.",
            "A dilatação temporal gravitacional (corrigida diariamente em relógios GPS) e a curvatura real do espaço-tempo — a malha 3D aqui ilustra apenas o potencial gravitacional clássico."
        );

        UpdateScenario1Banner();
    }

    private void UpdateScenario1Banner()
    {
        string target = selectedBody != null ? selectedBody.bodyName : "Terra";
        string[] labels = {
            $"1/6: CONSTANTE GRAVITACIONAL G ({gravityMultiplier:F2}x)",
            $"2/6: CLIMA / EFEITO ESTUFA ({target}: {selectedBody?.SurfaceTempCelsius:F0}°C)",
            $"3/6: VELOCIDADE ORBITAL DE {target.ToUpper()} (v)",
            $"4/6: DISTÂNCIA ORBITAL DE {target.ToUpper()} (d)",
            $"5/6: MASSA DE {target.ToUpper()} (m)",
            $"6/6: TROCAR CORPO ALVO (Atual: {target})"
        };
        string[] notes = {
            "Aperte (A)+ ou (X)- em G e observe as setas laranjas (Fg) e o poço gravitacional mudarem a atração em tempo real!",
            "Aperte (A)+ ou (X)- no Efeito Estufa para analisar a existência de vida: <0°C congela, 0–50°C vida favorável, >100°C evapora os oceanos!",
            "Altere (A)+ ou (X)- em v (seta verde): acima de v_circ forma elipse; acima de v_esc ocorre escape do sistema.",
            "Altere (A)+ ou (X)- na distância: sair da Zona Habitável verde congela ou ferve o planeta (e na Lua cruza a Esfera de Hill!).",
            "Altere (A)+ ou (X)- na massa: compare [M] p=mv OFF (m cancela em v) vs. ON (p=mv reduz v e cria elipse!).",
            "Use (A) ou (X) para alternar entre Terra, Lua e Sol (ou toque direto no astro 3D)."
        };
        UpdateScientificBanner($"CENÁRIO 01: SOL–TERRA–LUA  ·  {labels[activeParamIndex]}", notes[activeParamIndex]);
    }

    // -------------------------------------------------------------------------
    // CENÁRIO 02 — SISTEMA SOLAR COMPLETO (MERCÚRIO A PLUTÃO — TABELA 3.3 NSSDC)
    // -------------------------------------------------------------------------
    private void BuildScenario2_FullSolarSystem()
    {
        activePhysicsModelName = "N-Corpos Newtoniano — 8 Planetas do Sistema Solar (NSSDC)";

        CelestialBody sun = CreateSunBody("Sol", SunMassEarth, isSinglePlanetFocus: false);
        Vector3 totalMom = Vector3.zero;
        CelestialBody earth = null;

        for (int i = 0; i < FullSolarSystemNSSDC.Length; i++)
        {
            CelestialBody p = CreateOrbitingPlanetFromSpec(sun, FullSolarSystemNSSDC[i], isSinglePlanetFocus: false);
            totalMom += p.velocity * p.mass;
            if (FullSolarSystemNSSDC[i].profile == PlanetVisualProfile.Earth) earth = p;
        }
        sun.velocity = -totalMom / sun.mass;
        selectedBody = earth;

        activeTheorySummary =
            "<color=#60A5FA><b>CENÁRIO 02 — MODELO FÍSICO & CLASSES COMPOSICIONAIS</b></color>\n\n" +
            "• <b>8 Planetas Oficiais (Tabela 3.3 NSSDC):</b> 4 Rochosos (Mercúrio, Vênus, Terra, Marte), 2 Gigantes Gasosos H/He (Júpiter, Saturno) e 2 Gigantes de Gelo (Urano, Netuno).\n\n" +
            "• <b>Evolução por Massa & Lei do Raio R(M):</b> Rochosos nunca viram estrelas (acima de 1.000 M_Terra contraem-se em matéria degenerada). Gigantes de H/He viram Anã Marrom (4.132 M_Terra) e Anã Vermelha (25.426 M_Terra) com compressão gravitacional.\n\n" +
            "• <b>Leis de Kepler, Baricentro & Clima:</b> altere G, massa, velocidade ou clima em qualquer planeta para observar perturbações mútuas e habitabilidade.";

        activeClassicalVsRelativityText = BuildStandardClassicalVsGRText(
            "As órbitas elípticas dos 8 planetas (Mercúrio a Netuno), as Leis de Kepler, o deslocamento do baricentro e as perturbações gravitacionais mútuas entre gigantes como Júpiter e Saturno.",
            "A precessão anômala do periélio de Mercúrio (desvio extra de 43 segundos de arco por século), explicada apenas pela Teoria da Relatividade Geral de Einstein."
        );

        UpdateScenario2Banner();
    }

    private void UpdateScenario2Banner()
    {
        string target = selectedBody != null ? selectedBody.bodyName : "Planeta";
        string tempInfo = selectedBody != null
            ? (selectedBody.bodyType == CelestialBodyType.Star ? $"L={selectedBody.stellarLuminosity:F2} L_Sol" : $"{selectedBody.SurfaceTempCelsius:F0}°C")
            : "";
        string bodyNote = selectedBody != null && !string.IsNullOrWhiteSpace(selectedBody.astronomicalInfo)
            ? selectedBody.astronomicalInfo
            : "Navegue pelos planetas com [◄/►] ou toque no astro 3D.";

        string[] labels = {
            $"1/6: CONSTANTE GRAVITACIONAL G ({FormatGravityMultiplier(gravityMultiplier)})",
            $"2/6: CLIMA & VIDA — {target.ToUpper()} ({tempInfo})",
            $"3/6: MASSA DE {target.ToUpper()} ({FormatMassEarth(selectedBody != null ? selectedBody.mass : 1f)})",
            $"4/6: VELOCIDADE ORBITAL DE {target.ToUpper()} (v)",
            $"5/6: DISTÂNCIA ORBITAL DE {target.ToUpper()} (d)",
            $"6/6: ASTRO SELECIONADO — {target.ToUpper()}"
        };
        string[] notes = {
            $"Alvo: {target}. Aperte/segure (A)+ ou (X)- em G e observe as setas laranjas (Fg) e o poço gravitacional em todo o Sistema Solar!",
            $"Alvo: {target} ({selectedBody?.habitabilityStatusLabel}). Use (A)+ ou (X)- para alterar Efeito Estufa (ou Luminosidade se o Sol estiver focado).",
            $"Alvo: {target}. 2x–10x: instabilidade orbital; 10x–100x: efeito estilingue/expulsões; em gigantes gasosos: 13 M_Júpiter = Anã Marrom, 80 M_Júpiter = Anã Vermelha!",
            $"Alvo: {target}. Use (A)+ ou (X)- na velocidade orbital: acima da Velocidade de Escape o astro deixa o Sistema Solar.",
            $"Alvo: {target}. Use (A)+ ou (X)- na distância: altera a atração gravitacional (1/d²) e o fluxo solar recebido.",
            $"{target}: {bodyNote}"
        };
        UpdateScientificBanner($"CENÁRIO 02: SISTEMA SOLAR  ·  {labels[activeParamIndex]}", notes[activeParamIndex]);
    }

    // -------------------------------------------------------------------------
    // CENÁRIO 03 — PERTURBAÇÕES EXTERNAS (SISTEMA SOLAR + ASTEROIDES + CAMPO INTENSO)
    // -------------------------------------------------------------------------
    private void BuildScenario3_ExternalPerturbations()
    {
        activePhysicsModelName = "N-Corpos Newtoniano — Perturbações Externas & Campo Intenso (Clássico)";

        CelestialBody sun = CreateSunBody("Sol", SunMassEarth, isSinglePlanetFocus: false);
        Vector3 totalMom = Vector3.zero;
        CelestialBody earth = null;

        // Todos os 8 planetas principais (Mercúrio a Netuno) + Cinturão de Asteroides entre Marte e Júpiter!
        for (int i = 0; i < 8; i++)
        {
            CelestialBody p = CreateOrbitingPlanetFromSpec(sun, FullSolarSystemNSSDC[i], isSinglePlanetFocus: false);
            totalMom += p.velocity * p.mass;
            if (FullSolarSystemNSSDC[i].profile == PlanetVisualProfile.Earth) earth = p;
        }

        // Cinturão de 5 asteroides entre Marte (27) e Júpiter (39)
        for (int a = 0; a < 5; a++)
        {
            float ang = (25f + a * 72f) * Mathf.Deg2Rad;
            float dist = 31.5f + (a % 3) * 1.4f;
            Vector3 pos = new Vector3(Mathf.Cos(ang) * dist, 0f, Mathf.Sin(ang) * dist);
            Vector3 tang = new Vector3(-Mathf.Sin(ang), 0f, Mathf.Cos(ang));
            float spd = Mathf.Sqrt(gravitationalConstantG * sun.mass / dist);
            CelestialBody ast = CreateCelestialBody(
                $"Asteroide A{a + 1}", CelestialBodyType.DwarfPlanet, PlanetVisualProfile.Asteroid,
                0.002f, 0.002f, 0.14f, 0f, 0.34f, pos, tang * spd,
                new Color(0.54f, 0.48f, 0.42f), new Color(0.28f, 0.24f, 0.20f),
                0f, 35f, 180f, false, "Asteroide no cinturão principal entre Marte e Júpiter.", sun, (a - 2f) * 2.5f,
                new Color(0.65f, 0.68f, 0.75f, 0.18f)
            );
            totalMom += ast.velocity * ast.mass;
        }

        sun.velocity = -totalMom / sun.mass;
        selectedBody = earth;

        activeTheorySummary =
            "<color=#60A5FA><b>CENÁRIO 03 — MODELO FÍSICO & LEIS APLICADAS</b></color>\n\n" +
            "• <b>Dinâmica de Perturbações Externas (N-Corpos):</b> sistema planetário completo + cinturão de asteroides sujeito a encontros próximos e colisões inelásticas (Conservação do Momento Linear).\n\n" +
            "• <b>Deflexão Gravitacional e Efeito Estilingue:</b> asteroides e planetas desviam suas trajetórias ao cruzarem o campo de Júpiter ou de corpos massivos intrusos.\n\n" +
            "• <b>Representação Simplificada de Campo Intenso:</b> o Corpo de Elevada Massa utiliza a Lei da Gravitação Universal de Newton para estudar instabilidade, capturas e escapes hiperbólicos.";

        activeClassicalVsRelativityText = BuildStandardClassicalVsGRText(
            "A deflexão gravitacional de asteroides e planetas, trocas de energia orbital, instabilidade de N-corpos, capturas gravitacionais e ejeções para o espaço profundo.",
            "Um buraco negro relativístico real: o horizonte de eventos (Raio de Schwarzschild), a curvatura extrema do espaço-tempo, a dilatação do tempo e as lentes gravitacionais reais exigem Relatividade Geral."
        );

        UpdateScenario3Banner();
    }

    private void UpdateScenario3Banner()
    {
        string target = selectedBody != null ? selectedBody.bodyName : "Terra";
        string[] labels = {
            "1/6: CORPO DE ELEVADA MASSA (CAMPO INTENSO CLÁSSICO)",
            "2/6: LANÇAR / INSERIR ASTEROIDES PERTURBADORES",
            $"3/6: CONSTANTE GRAVITACIONAL G ({gravityMultiplier:F2}x)",
            $"4/6: MASSA DE {target.ToUpper()} (M_Terra)",
            $"5/6: VELOCIDADE ORBITAL DE {target.ToUpper()} (v)",
            $"6/6: TROCAR CORPO ALVO (Atual: {target})"
        };
        string[] notes = {
            "Aperte (A) para lançar um Corpo de Elevada Massa (0,60 M_Sol — modelo newtoniano) cruzando o sistema; (X) aumenta sua massa!",
            "Aperte (A) para lançar um Asteroide em trajetória cruzada; (X) adiciona 3 asteroides ao cinturão.",
            "Aperte (A)+ ou (X)- em G e observe as setas de atração gravitacional (Fg) e o poço gravitacional intensificarem as perturbações!",
            "Altere (A)+ ou (X)- na massa do astro selecionado e acompanhe o efeito gravitacional nos vizinhos.",
            "Altere (A)+ ou (X)- na velocidade orbital para induzir elipses extremas ou escapes.",
            "Use (A) ou (X) para alternar entre os planetas, asteroides e intrusos (ou toque no astro 3D)."
        };
        UpdateScientificBanner($"CENÁRIO 03: PERTURBAÇÕES EXTERNAS  ·  {labels[activeParamIndex]}", notes[activeParamIndex]);
    }

    private static string BuildStandardClassicalVsGRText(string classicalAnswers, string grOnlyAnswers)
    {
        return
            "<color=#60A5FA><b>O QUE A MECÂNICA CLÁSSICA (NEWTON) RESPONDE:</b></color>\n" +
            $"• {classicalAnswers}\n" +
            "• Válida com alta precisão quando as velocidades são muito menores que a velocidade da luz e os campos gravitacionais são moderados.\n\n" +
            "<color=#F59E0B><b>O QUE SÓ A RELATIVIDADE GERAL (EINSTEIN) RESPONDE:</b></color>\n" +
            $"• {grOnlyAnswers}\n" +
            "• Descreve a gravidade como curvatura do espaço-tempo, prevendo ondas gravitacionais, dilatação temporal e desvios reais da luz.";
    }

    // =========================================================================
    // CONTROLES UNIFICADOS DOS 3 CENÁRIOS (6 VARIÁVEIS POR CENÁRIO!)
    // =========================================================================
    public void HandleScenarioButtonY_CycleMode(int dir = 1)
    {
        const int count = 6;
        activeParamIndex = (activeParamIndex + dir + count) % count;

        // Se o aluno entrou no modo Clima/Vida, ativa a faixa visual da Zona Habitável automaticamente!
        if ((currentScenario == CosmicScenarioPreset.Scenario1_SunEarthMoon || currentScenario == CosmicScenarioPreset.Scenario2_InnerSolarSystem)
            && activeParamIndex == 1 && !showHabitableZone)
        {
            showHabitableZone = true;
            for (int i = 0; i < bodies.Count; i++) if (bodies[i] != null) bodies[i].UpdateHabitableZoneVisual();
        }

        RefreshActiveBanner();
        RefreshButtonLabels();
    }

    public void HandleScenarioDPadHorizontal(int dir) => HandleScenarioButtonY_CycleMode(dir);

    public void HandleScenarioDPadVertical(float sign)
    {
        if (sign > 0f) HandleScenarioButtonA(Vector3.zero, Vector3.forward);
        else HandleScenarioButtonX(Vector3.zero, Vector3.forward);
    }

    public void HandleScenarioButtonA(Vector3 viewerPos, Vector3 viewerForward) { ExecuteScenarioAction(+1f); RefreshButtonLabels(); }
    public void HandleScenarioButtonX(Vector3 viewerPos, Vector3 viewerForward) { ExecuteScenarioAction(-1f); RefreshButtonLabels(); }
    public void HandleScenarioButtonY_Reset() => LoadScenario(currentScenario);

    public void HandleScenarioShoulders(int dir)
    {
        currentTimeStepIndex = Mathf.Clamp(currentTimeStepIndex + dir, 0, timeSteps.Length - 1);
        timeScale = timeSteps[currentTimeStepIndex];
        isPaused = false;
        RefreshButtonLabels();
    }

    private void ExecuteScenarioAction(float sign)
    {
        if (currentScenario == CosmicScenarioPreset.Scenario1_SunEarthMoon)
        {
            if (activeParamIndex == 0) StepGravityConstantUnbounded(sign);
            else if (activeParamIndex == 1) AdjustSelectedClimate(sign);
            else if (activeParamIndex == 2) AdjustSelectedVelocity(sign);
            else if (activeParamIndex == 3) AdjustSelectedDistance(sign);
            else if (activeParamIndex == 4) AdjustSelectedMass(sign, allowEvolution: false);
            else { SelectNextBody(sign > 0 ? 1 : -1); UpdateScenario1Banner(); }
        }
        else if (currentScenario == CosmicScenarioPreset.Scenario2_InnerSolarSystem)
        {
            if (activeParamIndex == 0) StepGravityConstantUnbounded(sign);
            else if (activeParamIndex == 1) AdjustSelectedClimate(sign);
            else if (activeParamIndex == 2) AdjustSelectedMass(sign, allowEvolution: true);
            else if (activeParamIndex == 3) AdjustSelectedVelocity(sign);
            else if (activeParamIndex == 4) AdjustSelectedDistance(sign);
            else { SelectNextBody(sign > 0 ? 1 : -1); UpdateScenario2Banner(); }
        }
        else
        {
            if (activeParamIndex == 0) { if (sign > 0) SpawnHighMassPerturber(); else BoostExistingHighMassPerturber(); }
            else if (activeParamIndex == 1) { if (sign > 0) SpawnCrossingAsteroid(); else SpawnAsteroidGroup(3); }
            else if (activeParamIndex == 2) StepGravityConstantUnbounded(sign);
            else if (activeParamIndex == 3) AdjustSelectedMass(sign, allowEvolution: true);
            else if (activeParamIndex == 4) AdjustSelectedVelocity(sign);
            else { SelectNextBody(sign > 0 ? 1 : -1); UpdateScenario3Banner(); }
        }
    }

    /// <summary>
    /// Controle experimental de Clima & Habitabilidade (Vida):
    /// - Em planetas: altera o Efeito Estufa / Atmosfera (ΔT_estufa), transformando gelo/água líquida/seca/evaporação!
    /// - No Sol: altera a Luminosidade Solar (L_Sol), expandindo ou contraindo a Zona Habitável Goldilocks!
    /// </summary>
    private void AdjustSelectedClimate(float sign)
    {
        if (selectedBody == null) return;

        if (!showHabitableZone)
        {
            showHabitableZone = true;
            for (int i = 0; i < bodies.Count; i++) if (bodies[i] != null) bodies[i].UpdateHabitableZoneVisual();
        }

        if (selectedBody.bodyType == CelestialBodyType.Star)
        {
            float oldL = selectedBody.stellarLuminosity;
            selectedBody.stellarLuminosity = Mathf.Clamp(selectedBody.stellarLuminosity * (sign > 0 ? 1.35f : 0.74f), 0.01f, 10000f);
            selectedBody.starTemperatureK = Mathf.Clamp(5778f * Mathf.Pow(selectedBody.stellarLuminosity, 0.25f), 2200f, 35000f);
            selectedBody.UpdateHabitableZoneVisual();
            UpdateScientificBanner(
                $"CLIMA ALTERADO: Luminosidade do {selectedBody.bodyName} ({oldL:F2} → {selectedBody.stellarLuminosity:F2} L_Sol)",
                "Pelo Balanço Radiativo, a Zona Habitável verde expande-se com a raiz da luminosidade solar (aquecendo ou resfriando todo o sistema!)."
            );
            return;
        }

        float deltaK = sign > 0 ? 28f : -28f;
        selectedBody.greenhouseOffsetK = Mathf.Clamp(selectedBody.greenhouseOffsetK + deltaK, -260f, 10000f);
        selectedBody.UpdateThermodynamics(bodies, 0.85f);

        string tempStr = $"{selectedBody.SurfaceTempCelsius:F0}°C ({selectedBody.surfaceTempK:F0} K)";
        string lifeNote = selectedBody.isHabitableForLife
            ? $"EXISTÊNCIA DE VIDA FAVORÁVEL! {selectedBody.bodyName} mantém água líquida em superfície ({tempStr})."
            : $"CONDIÇÃO ATUAL: {selectedBody.habitabilityStatusLabel} ({tempStr}). Ajuste o efeito estufa ou a distância para buscar a faixa 0°C–50°C!";

        UpdateScientificBanner(
            $"CLIMA ALTERADO: Efeito Estufa em {selectedBody.bodyName} (ΔEstufa = {selectedBody.greenhouseOffsetK:+0;-0;0} K  |  {tempStr})",
            lifeNote
        );
    }

    private void AdjustSelectedVelocity(float sign)
    {
        if (selectedBody == null) return;
        CelestialBody refBody = selectedBody.parentOrbitBody != null ? selectedBody.parentOrbitBody : FindMostMassiveBody();
        if (refBody == null || refBody == selectedBody) return;

        Vector3 relV = selectedBody.velocity - refBody.velocity;
        float oldV = relV.magnitude;
        if (oldV < 0.05f)
        {
            Vector3 relPos = selectedBody.transform.position - refBody.transform.position;
            relV = Vector3.Cross(Vector3.up, relPos.normalized).normalized * 2.0f;
            oldV = relV.magnitude;
        }
        // Crescimento/redução contínua praticamente ilimitada (segure A ou X!)
        float newV = Mathf.Clamp(oldV * (sign > 0 ? 1.22f : 0.82f), 0.001f, 50000f);
        selectedBody.velocity = refBody.velocity + relV.normalized * newV;
        selectedBody.ClearOrbitTrail();
        RecaptureInitialEnergyReference();

        float r = Mathf.Max(Vector3.Distance(selectedBody.transform.position, refBody.transform.position), 0.8f);
        float vCirc = Mathf.Sqrt(gravitationalConstantG * refBody.mass / r);
        float vEsc = Mathf.Sqrt(2f * gravitationalConstantG * refBody.mass / r);

        string theory = newV >= vEsc * 0.99f
            ? $"Pela Equação da Velocidade de Escape ({vEsc:F2}): {selectedBody.bodyName} escapa da Zona Habitável para o espaço frio (inabitável)!"
            : (newV > vCirc * 1.06f
                ? $"Órbita alongada para fora (Afélio mais distante e mais frio!): observe os marcadores Periélio/Afélio e o aumento da variação térmica (ΔT)!"
                : $"Órbita contraída para dentro (Periélio mais próximo e mais quente!): aproximar-se do Sol eleva a temperatura e ameaça a água líquida!");

        UpdateScientificBanner($"VELOCIDADE DE {selectedBody.bodyName.ToUpper()} ({oldV:F2} → {newV:F2} u/s)", theory);
    }

    private void AdjustSelectedDistance(float sign)
    {
        if (selectedBody == null) return;
        CelestialBody refBody = selectedBody.parentOrbitBody != null ? selectedBody.parentOrbitBody : FindMostMassiveBody();
        if (refBody == null || refBody == selectedBody) return;

        Vector3 rel = selectedBody.transform.position - refBody.transform.position;
        float oldD = Mathf.Max(rel.magnitude, 1.0f);
        float minD = selectedBody.bodyType == CelestialBodyType.Moon ? 1.6f : 8.5f;
        float newD = Mathf.Clamp(oldD * (sign > 0 ? 1.20f : 0.83f), minD, 5000f);
        selectedBody.transform.position = refBody.transform.position + rel.normalized * newD;
        selectedBody.ClearOrbitTrail();
        RecaptureInitialEnergyReference();

        string extra = (selectedBody.bodyType == CelestialBodyType.Moon && newD > 3.2f)
            ? "A Lua ultrapassou a zona estável da Esfera de Hill da Terra (~3,1 u) — a gravidade solar tende a arrancá-la!"
            : "Alterar a distância desloca Periélio e Afélio em relação à Zona Habitável verde: mais perto aquece (estufa), mais longe congela!";

        UpdateScientificBanner($"DISTÂNCIA DE {selectedBody.bodyName.ToUpper()} ({oldD:F1} → {newD:F1} u)", extra);
    }

    private void AdjustSelectedMass(float sign, bool allowEvolution)
    {
        if (selectedBody == null) return;
        float oldM = selectedBody.mass;
        // Crescimento/redução contínua praticamente ilimitada (até 10^12 M_Terra!)
        selectedBody.mass = Mathf.Clamp(selectedBody.mass * (sign > 0 ? 2.2f : 0.45f), 1e-6f, 1e12f);

        if (conserveLinearMomentumOnMassChange && oldM > 0.0001f && selectedBody.velocity.sqrMagnitude > 0.001f)
        {
            float vScale = Mathf.Clamp(oldM / Mathf.Max(selectedBody.mass, 0.0001f), 0.40f, 1.80f);
            selectedBody.velocity *= vScale;
            selectedBody.ClearOrbitTrail();
        }
        selectedBody.UpdateRadiusFromMass();

        string evo = allowEvolution ? selectedBody.CheckMassEvolutionTransform() : null;
        RecaptureInitialEnergyReference();

        var evoSpec = CelestialBody.GetMassEvolutionSpec(selectedBody.visualProfile);
        float baseMassRef = (currentScenario == CosmicScenarioPreset.Scenario1_SunEarthMoon && selectedBody.visualProfile == PlanetVisualProfile.Earth)
            ? Mathf.Max(selectedBody.initialMass, 0.0001f)
            : Mathf.Max(selectedBody.nssdcMassEarth, 0.0001f);
        float massMult = selectedBody.mass / baseMassRef;

        if (evo == "RED_DWARF_STAR")
        {
            StartCoroutine(SpawnRingWaveCoroutine(selectedBody.transform.position, new Color(1.0f, 0.42f, 0.22f), 12f, 1.3f));
            UpdateScientificBanner($"SISTEMA BINÁRIO: {selectedBody.bodyName.ToUpper()} ({massMult:F0}x | ≥ 80 M_Júpiter!)",
                $"Ignição de Hidrogênio ({evoSpec.compositionClass}): atingiu ≥ 25.426 M_Terra e virou Estrela Anã Vermelha! O baricentro sai completamente de dentro do Sol.");
            return;
        }
        if (evo == "BROWN_DWARF")
        {
            StartCoroutine(SpawnRingWaveCoroutine(selectedBody.transform.position, new Color(0.90f, 0.30f, 0.16f), 8f, 1.0f));
            UpdateScientificBanner($"ANÃ MARROM: {selectedBody.bodyName.ToUpper()} ({massMult:F1}x | ≥ 13 M_Júpiter!)",
                $"Ignição de Deutério ({evoSpec.compositionClass}): atingiu ≥ 4.132 M_Terra ('estrela fracassada' com calor próprio e raio comprimido pela gravidade).");
            return;
        }
        if (evo == "DEGENERATE_ROCKY")
        {
            StartCoroutine(SpawnRingWaveCoroutine(selectedBody.transform.position, new Color(0.65f, 0.82f, 1.0f), 7f, 0.9f));
            UpdateScientificBanner($"MATÉRIA DEGENERADA: {selectedBody.bodyName.ToUpper()} (≥ 1.000 M_Terra!)",
                "Regime de anã branca fria de ferro/silicato: a pressão de degenerescência eletrônica faz o RAIO ENCOLHER conforme a massa aumenta (não vira estrela!).");
            return;
        }

        string theory;
        if (conserveLinearMomentumOnMassChange)
        {
            theory = $"Conservação do Momento Linear (p = m·v): massa de {selectedBody.bodyName} mudou ({massMult:F1}x) e v ajustou para {selectedBody.velocity.magnitude:F2} u/s, alongando a órbita.";
        }
        else if (selectedBody.bodyType == CelestialBodyType.RockyPlanet && selectedBody.mass >= CelestialBody.DegenerateRockyMassEarth)
        {
            theory = $"{selectedBody.bodyName} ({massMult:F0}x — Matéria Degenerada): acima de 1.000 M_Terra o raio contrai (R ∝ M^-1/3) virando uma anã fria ultradensa de ferro/silicato!";
        }
        else if (massMult >= 100f)
        {
            theory = evoSpec.msgExtreme;
        }
        else if (massMult >= evoSpec.severeChaosMult)
        {
            theory = evoSpec.msgSevere;
        }
        else if (massMult >= 2f)
        {
            theory = evoSpec.msgModerate;
        }
        else
        {
            theory = $"{selectedBody.bodyName} ({evoSpec.compositionClass} · {massMult:F2}x): com velocidade fixa, m cancela na própria aceleração orbital, alterando a atração sobre vizinhos.";
        }

        UpdateScientificBanner($"MASSA DE {selectedBody.bodyName.ToUpper()} ({FormatMassEarth(oldM)} → {FormatMassEarth(selectedBody.mass)} | {massMult:F1}x)", theory);
    }

    private void SpawnHighMassPerturber()
    {
        intruderSpawnCounter++;
        float massVal = SunMassEarth * 0.60f;
        Vector3 startPos = new Vector3(-48f, 0f, -34f + (intruderSpawnCounter % 3) * 16f);
        Vector3 vel = new Vector3(4.8f, 0f, 1.4f);

        CelestialBody hm = CreateCelestialBody(
            $"Corpo Elevada Massa #{intruderSpawnCounter}", CelestialBodyType.BlackHole, PlanetVisualProfile.BlackHole,
            massVal, massVal, 0.001f, 0f, 2.3f, startPos, vel,
            Color.black, new Color(1f, 0.58f, 0.16f), 0f, 12f, 50f, false,
            "Representação clássica simplificada de campo gravitacional intenso (0,60 M_Sol). Efeitos relativísticos NÃO calculados."
        );
        hm.showVectors = vectorsVisible;
        selectedBody = hm;
        RecaptureInitialEnergyReference();

        UpdateScientificBanner(
            $"INSERIDO: Corpo de Elevada Massa ({FormatMassEarth(massVal)}) — Modelo Newtoniano",
            "Observe o poço gravitacional profundo na malha 3D e as setas Fg desviando planetas e asteroides! [Horizonte real exige Relatividade Geral]"
        );
    }

    private void BoostExistingHighMassPerturber()
    {
        CelestialBody hm = bodies.Find(b => b != null && b.bodyType == CelestialBodyType.BlackHole);
        if (hm == null) { SpawnHighMassPerturber(); return; }
        float oldM = hm.mass;
        hm.mass = Mathf.Clamp(hm.mass * 2.0f, SunMassEarth * 0.25f, 1e12f);
        hm.UpdateRadiusFromMass();
        selectedBody = hm;
        RecaptureInitialEnergyReference();
        UpdateScientificBanner(
            $"ALTERADO: Corpo de Elevada Massa ({FormatMassEarth(oldM)} → {FormatMassEarth(hm.mass)})",
            "Aumentar a massa aprofunda o poço gravitacional e intensifica a deflexão newtoniana sobre todo o Sistema Solar."
        );
    }

    private void SpawnCrossingAsteroid()
    {
        intruderSpawnCounter++;
        float ang = (200f + intruderSpawnCounter * 37f) * Mathf.Deg2Rad;
        Vector3 pos = new Vector3(Mathf.Cos(ang) * 44f, 0f, Mathf.Sin(ang) * 44f);
        Vector3 toInner = (new Vector3(6f, 0f, -12f) - pos).normalized;

        CelestialBody ast = CreateCelestialBody(
            $"Asteroide Intruso #{intruderSpawnCounter}", CelestialBodyType.DwarfPlanet, PlanetVisualProfile.Asteroid,
            0.005f, 0.005f, 0.15f, 0f, 0.36f, pos, toInner * 5.8f,
            new Color(0.56f, 0.50f, 0.44f), new Color(0.28f, 0.24f, 0.20f),
            0f, 40f, 190f, false, "Asteroide em trajetória cruzada."
        );
        ast.showVectors = vectorsVisible;
        selectedBody = ast;
        RecaptureInitialEnergyReference();

        UpdateScientificBanner($"LANÇADO: {ast.bodyName} em Trajetória Cruzada",
            "Observe a seta laranja Fg desviar o asteroide ao aproximar-se dos planetas internos, de Júpiter ou do Sol!");
    }

    private void SpawnAsteroidGroup(int count)
    {
        CelestialBody sun = FindMostMassiveBody();
        if (sun == null) return;
        for (int i = 0; i < count; i++)
        {
            intruderSpawnCounter++;
            float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float dist = Random.Range(29f, 36f);
            Vector3 pos = sun.transform.position + new Vector3(Mathf.Cos(ang) * dist, 0f, Mathf.Sin(ang) * dist);
            Vector3 tang = new Vector3(-Mathf.Sin(ang), 0f, Mathf.Cos(ang));
            float spd = Mathf.Sqrt(gravitationalConstantG * sun.mass / dist) * Random.Range(0.90f, 1.10f);
            CreateCelestialBody($"Asteroide #{intruderSpawnCounter}", CelestialBodyType.DwarfPlanet, PlanetVisualProfile.Asteroid,
                0.002f, 0.002f, 0.14f, 0f, 0.32f, pos, sun.velocity + tang * spd,
                new Color(0.55f, 0.49f, 0.42f), new Color(0.28f, 0.24f, 0.20f),
                0f, Random.Range(0f, 60f), 180f, false, "Asteroide no cinturão.", sun);
        }
        RecaptureInitialEnergyReference();
        UpdateScientificBanner($"ADICIONADOS +{count} ASTEROIDES AO CINTURÃO",
            "Asteroides de baixa massa sofrem fortes deflexões gravitacionais ao passar próximos a Júpiter ou corpos massivos.");
    }

    public void SelectNextBody(int direction = 1)
    {
        List<CelestialBody> valid = bodies.FindAll(b => b != null && b.bodyType != CelestialBodyType.Debris && b.bodyType != CelestialBodyType.SupernovaNebula);
        if (valid.Count == 0) return;
        int idx = valid.IndexOf(selectedBody);
        selectedBody = valid[(idx + direction + valid.Count) % valid.Count];
        RefreshActiveBanner();
        RefreshButtonLabels();
    }

    private void RefreshActiveBanner()
    {
        if (currentScenario == CosmicScenarioPreset.Scenario1_SunEarthMoon) UpdateScenario1Banner();
        else if (currentScenario == CosmicScenarioPreset.Scenario2_InnerSolarSystem) UpdateScenario2Banner();
        else UpdateScenario3Banner();
    }

    private void ApplyVectorsVisibility()
    {
        for (int i = 0; i < bodies.Count; i++)
            if (bodies[i] != null) bodies[i].showVectors = vectorsVisible;
    }

    public void RefreshButtonLabels()
    {
        btnTime_ActionLabel = isPaused ? "PAUSADO\n[LB/RB] Tempo" : $"Tempo: {timeScale:F2}x\n[LB] -  |  [RB] +";
        btnB_ActionLabel = "Menu Cenários";
        string tName = selectedBody != null ? selectedBody.bodyName : "Corpo";
        string climTarget = (selectedBody != null && selectedBody.bodyType == CelestialBodyType.Star) ? "Luminosidade" : $"Estufa ({tName})";

        string gStr = FormatGravityMultiplier(gravityMultiplier);
        if (currentScenario == CosmicScenarioPreset.Scenario1_SunEarthMoon)
        {
            string[] nextP = { "Ir p/ Clima & Vida", "Ir p/ Velocidade (v)", "Ir p/ Distância (d)", "Ir p/ Massa (m)", "Ir p/ Trocar Alvo", "Ir p/ Gravidade (G)" };
            btnY_ActionLabel = nextP[activeParamIndex];
            btnA_ActionLabel = activeParamIndex == 0 ? $"+ Gravidade G ({gStr})" : (activeParamIndex == 1 ? $"+ {climTarget}" : (activeParamIndex == 2 ? $"+ Velocidade ({tName})" : (activeParamIndex == 3 ? $"+ Distância ({tName})" : (activeParamIndex == 4 ? $"+ Massa ({tName})" : "Próximo Corpo ›"))));
            btnX_ActionLabel = activeParamIndex == 0 ? $"- Gravidade G ({gStr})" : (activeParamIndex == 1 ? $"- {climTarget}" : (activeParamIndex == 2 ? $"- Velocidade ({tName})" : (activeParamIndex == 3 ? $"- Distância ({tName})" : (activeParamIndex == 4 ? $"- Massa ({tName})" : "‹ Corpo Anterior"))));
        }
        else if (currentScenario == CosmicScenarioPreset.Scenario2_InnerSolarSystem)
        {
            string[] nextP = { "Ir p/ Clima & Vida", "Ir p/ Massa (M_Terra)", "Ir p/ Velocidade (v)", "Ir p/ Distância (d)", "Ir p/ Trocar Planeta", "Ir p/ Gravidade (G)" };
            btnY_ActionLabel = nextP[activeParamIndex];
            btnA_ActionLabel = activeParamIndex == 0 ? $"+ Gravidade G ({gStr})" : (activeParamIndex == 1 ? $"+ {climTarget}" : (activeParamIndex == 2 ? $"+ Massa ({tName})" : (activeParamIndex == 3 ? $"+ Velocidade ({tName})" : (activeParamIndex == 4 ? $"+ Distância ({tName})" : "Próximo Planeta ›"))));
            btnX_ActionLabel = activeParamIndex == 0 ? $"- Gravidade G ({gStr})" : (activeParamIndex == 1 ? $"- {climTarget}" : (activeParamIndex == 2 ? $"- Massa ({tName})" : (activeParamIndex == 3 ? $"- Velocidade ({tName})" : (activeParamIndex == 4 ? $"- Distância ({tName})" : "‹ Planeta Anterior"))));
        }
        else
        {
            string[] nextP = { "Ir p/ Asteroides", "Ir p/ Gravidade (G)", "Ir p/ Massa (m)", "Ir p/ Velocidade (v)", "Ir p/ Trocar Alvo", "Ir p/ Campo Intenso" };
            btnY_ActionLabel = nextP[activeParamIndex];
            btnA_ActionLabel = activeParamIndex == 0 ? "+ Lançar Corpo Massivo" : (activeParamIndex == 1 ? "+ Lançar Asteroide" : (activeParamIndex == 2 ? $"+ Gravidade G ({gStr})" : (activeParamIndex == 3 ? $"+ Massa ({tName})" : (activeParamIndex == 4 ? $"+ Velocidade ({tName})" : "Próximo Corpo ›"))));
            btnX_ActionLabel = activeParamIndex == 0 ? "+ Massa do Intruso" : (activeParamIndex == 1 ? "+3 Asteroides Órbita" : (activeParamIndex == 2 ? $"- Gravidade G ({gStr})" : (activeParamIndex == 3 ? $"- Massa ({tName})" : (activeParamIndex == 4 ? $"- Velocidade ({tName})" : "‹ Corpo Anterior"))));
        }
    }

    // =========================================================================
    // ANÁLISE DINÂMICA, BARICENTRO, FORÇA GRAVITACIONAL, CLIMA & CONSERVAÇÃO
    // =========================================================================
    private void AnalyzeSystemDynamicsAndConservation()
    {
        CelestialBody sun = bodies.Find(b => b != null && b.bodyType == CelestialBodyType.Star);

        Vector3 weightedPos = Vector3.zero, weightedVel = Vector3.zero;
        float totalMass = 0f;
        for (int i = 0; i < bodies.Count; i++)
        {
            CelestialBody b = bodies[i];
            if (b == null || b.bodyType == CelestialBodyType.Debris || b.bodyType == CelestialBodyType.SupernovaNebula) continue;
            weightedPos += b.transform.position * b.mass;
            weightedVel += b.velocity * b.mass;
            totalMass += b.mass;
        }

        if (totalMass > 0.01f) systemBarycenter = weightedPos / totalMass;
        Vector3 cmVel = totalMass > 0.01f ? (weightedVel / totalMass) : Vector3.zero;

        if (sun != null)
        {
            float baryOffset = Vector3.Distance(systemBarycenter, sun.transform.position);
            UpdateBarycenterMarker(baryOffset > 1.2f);
            sun.isPerturbed = baryOffset > 1.2f;
        }

        ComputeEnergyAndAngularMomentum();

        int pert = 0, esc = 0;
        float maxSev = 0f;
        CelestialBody worst = null;

        for (int i = 0; i < bodies.Count; i++)
        {
            CelestialBody b = bodies[i];
            if (b == null || b == sun || b.bodyType == CelestialBodyType.Debris || b.bodyType == CelestialBodyType.SupernovaNebula) continue;

            b.dominanceRatio = b.totalPairwiseForceMag > 0.0001f ? (b.dominantForceMag / b.totalPairwiseForceMag) : 1f;
            CelestialBody dom = b.dominantAttractor != null ? b.dominantAttractor : sun;
            if (dom == null) continue;

            Vector3 relPos = b.transform.position - dom.transform.position;
            Vector3 relVel = b.velocity - dom.velocity;
            float rDom = Mathf.Max(relPos.magnitude, 0.5f);
            float mu = gravitationalConstantG * (b.mass + dom.mass);
            float eOsc = 0.5f * relVel.sqrMagnitude - (mu / rDom);
            float hOsc = Vector3.Cross(relPos, relVel).magnitude;
            float ecc = Mathf.Sqrt(Mathf.Max(0f, 1f + (2f * eOsc * hOsc * hOsc) / Mathf.Max(mu * mu, 0.001f)));

            Vector3 relCm = b.transform.position - systemBarycenter;
            Vector3 velCm = b.velocity - cmVel;
            float eSys = 0.5f * velCm.sqrMagnitude - (gravitationalConstantG * totalMass / Mathf.Max(relCm.magnitude, 1f));

            float distRef = sun != null ? Vector3.Distance(b.transform.position, sun.transform.position) : relCm.magnitude;
            float radDev = b.initialOrbitRadius > 0.8f ? Mathf.Abs(rDom - b.initialOrbitRadius) / b.initialOrbitRadius : 0f;

            bool wasEsc = b.isEscapingSystem;
            b.isMultiBodyUnstable = (b.dominanceRatio < 0.72f);
            b.isEscapingSystem = (eSys >= 0f && relCm.magnitude > 28f) || distRef > 140f;
            b.isCapturedByNonSun = (!b.isEscapingSystem && sun != null && dom != sun && b.bodyType != CelestialBodyType.Moon && b.dominanceRatio >= 0.72f && eOsc < 0f);
            b.isPerturbed = b.isEscapingSystem || b.isCapturedByNonSun || b.isMultiBodyUnstable || (b.bodyType != CelestialBodyType.Moon && (radDev > 0.16f || ecc > 0.18f));
            b.perturbationSeverity = radDev + (b.isEscapingSystem ? 3f : 0f) + (b.isCapturedByNonSun ? 2f : 0f);

            if (b.isEscapingSystem)
            {
                b.dynamicalStateLabel = "Escape (E ≥ 0)";
                esc++;
                if (!wasEsc && !reportedEscapes.Contains(b) && Time.time >= nextEventNoticeTime)
                {
                    reportedEscapes.Add(b);
                    UpdateScientificBanner($"ESCAPE REGISTRADO: {b.bodyName.ToUpper()}",
                        $"Energia orbital tornou-se positiva (E ≥ 0): {b.bodyName} superou v_esc e segue trajetória hiperbólica aberta.");
                    nextEventNoticeTime = Time.time + 2.2f;
                }
            }
            else if (b.isMultiBodyUnstable) { b.dynamicalStateLabel = "Instável (N-Corpos)"; pert++; }
            else if (b.isCapturedByNonSun) { b.dynamicalStateLabel = $"Capturado por {dom.bodyName}"; pert++; }
            else if (b.isPerturbed) { b.dynamicalStateLabel = $"Elipse (e={ecc:F2})"; pert++; }
            else b.dynamicalStateLabel = $"Estável (e={ecc:F2})";

            if (b != selectedBody && b.isPerturbed && b.perturbationSeverity > maxSev) { maxSev = b.perturbationSeverity; worst = b; }
        }

        mostPerturbedBody = worst; perturbedCount = pert; escapedCount = esc;

        UpdateOrbitalApsidesAndClimateAnalysis(sun);

        if (selectedBody != null)
        {
            CelestialBody refDom = selectedBody.dominantAttractor != null ? selectedBody.dominantAttractor : sun;
            float d = refDom != null && refDom != selectedBody ? Vector3.Distance(selectedBody.transform.position, refDom.transform.position) : 0f;
            float vRel = refDom != null && refDom != selectedBody ? (selectedBody.velocity - refDom.velocity).magnitude : selectedBody.velocity.magnitude;
            float accelG = selectedBody.acceleration.magnitude;
            string lifeCol = selectedBody.isHabitableForLife ? "#34D399" : "#F59E0B";

            string climaLine = selectedBody.bodyType == CelestialBodyType.Star
                ? $"Luminosidade: <b>{selectedBody.stellarLuminosity:F2} L_Sol</b>  ·  Temp.: <b>{selectedBody.starTemperatureK:F0} K</b>"
                : $"Clima: <b>{selectedBody.SurfaceTempCelsius:F0}°C</b>  ·  <color={lifeCol}><b>{selectedBody.habitabilityStatusLabel}</b></color>";

            string apsidesLine = !string.IsNullOrEmpty(lastOrbitHabitabilityNote)
                ? $"\n<color=#FF9F55>Periélio: <b>{lastPerihelionDist:F1}u ({lastPerihelionTempC:F0}°C)</b></color> | <color=#60C8FF>Afélio: <b>{lastAphelionDist:F1}u ({lastAphelionTempC:F0}°C)</b></color> | ΔT: <b>{Mathf.Abs(lastPerihelionTempC - lastAphelionTempC):F0}°C</b>\n{lastOrbitHabitabilityNote}"
                : $"\n<color=#94A3B8>Verlet ΔE: <b>{relativeEnergyDriftPct:F3}%</b>  |  d={d:F1} u  |  Pert.: {pert}  |  Esc.: {esc}  |  Col.: {collisionsCount}</color>";

            float displayMass = (currentScenario == CosmicScenarioPreset.Scenario1_SunEarthMoon && selectedBody.visualProfile == PlanetVisualProfile.Earth)
                ? selectedBody.nssdcMassEarth * (selectedBody.mass / Mathf.Max(selectedBody.initialMass, 0.0001f))
                : selectedBody.mass;

            activeEquationFormula =
                $"<color=#60A5FA><b>{selectedBody.bodyName.ToUpper()}</b></color>  ·  <b>{selectedBody.dynamicalStateLabel}</b>  ·  G = <color=#F59E0B><b>{FormatGravityMultiplier(gravityMultiplier)}</b></color>\n" +
                $"Massa: <b>{FormatMassEarth(displayMass)}</b>  |  R: <b>{selectedBody.nssdcRadiusEarth:F3} R_Terra</b>  |  a_g: <color=#F59E0B><b>{accelG:F2}</b></color>  |  v: <color=#34D399><b>{vRel:F2}</b></color>\n" +
                $"{climaLine}{apsidesLine}";
        }
    }

    /// <summary>
    /// Calcula os pontos exatos de Periélio (mais próximo e mais quente) e Afélio (mais distante e mais frio)
    /// via Vetor Excentricidade de Laplace–Runge–Lenz e analisa a Zona Habitável & Qualidade de Vida!
    /// </summary>
    private void UpdateOrbitalApsidesAndClimateAnalysis(CelestialBody sun)
    {
        lastOrbitHabitabilityNote = "";
        if (sun == null) { SetApsidesMarkersVisible(false); return; }

        // Se o astro selecionado for um planeta orbitando o Sol, analisa ele; no Cenário 1 com Lua/Sol focado, mostra a Terra!
        CelestialBody planet = null;
        if (selectedBody != null && selectedBody != sun &&
            (selectedBody.bodyType == CelestialBodyType.RockyPlanet || selectedBody.bodyType == CelestialBodyType.GasGiant ||
             selectedBody.bodyType == CelestialBodyType.IceGiant || selectedBody.bodyType == CelestialBodyType.DwarfPlanet))
        {
            planet = selectedBody;
        }
        else if (currentScenario == CosmicScenarioPreset.Scenario1_SunEarthMoon)
        {
            planet = bodies.Find(b => b != null && b.visualProfile == PlanetVisualProfile.Earth);
        }

        if (planet == null) { SetApsidesMarkersVisible(false); return; }

        Vector3 rVec = planet.transform.position - sun.transform.position;
        Vector3 vVec = planet.velocity - sun.velocity;
        float rMag = rVec.magnitude;
        if (rMag < 1.5f) { SetApsidesMarkersVisible(false); return; }

        float mu = gravitationalConstantG * (sun.mass + planet.mass);
        Vector3 hVec = Vector3.Cross(rVec, vVec);
        float energy = 0.5f * vVec.sqrMagnitude - (mu / rMag);

        // Órbita aberta (escape): sem afélio fechado!
        if (energy >= -0.0001f || hVec.sqrMagnitude < 0.01f)
        {
            SetApsidesMarkersVisible(false);
            lastOrbitHabitabilityNote = "<color=#F87171><b>Órbita Aberta (Escape):</b> sem Afélio — afasta-se da Zona Habitável e congela!</color>";
            return;
        }

        // Vetor de Excentricidade de Laplace–Runge–Lenz: e = (v × h)/μ − r̂
        Vector3 eVec = Vector3.Cross(vVec, hVec) / Mathf.Max(mu, 0.001f) - (rVec / rMag);
        float ecc = Mathf.Clamp(eVec.magnitude, 0f, 0.94f);
        float semiMajorA = -mu / (2f * energy);
        float rPeri = Mathf.Clamp(semiMajorA * (1f - ecc), 3.0f, 180f);
        float rAfel = Mathf.Clamp(semiMajorA * (1f + ecc), rPeri + 0.1f, 220f);

        Vector3 periDir = ecc > 0.008f ? eVec.normalized : (rVec / rMag);
        Vector3 orbitNormal = hVec.normalized;
        Vector3 minorDir = Vector3.Cross(orbitNormal, periDir).normalized;

        Vector3 periPos = sun.transform.position + periDir * rPeri;
        Vector3 afelPos = sun.transform.position - periDir * rAfel;

        float tPeriC = CelestialBody.EstimateSurfaceTempCelsiusAtDistance(planet, sun, rPeri);
        float tAfelC = CelestialBody.EstimateSurfaceTempCelsiusAtDistance(planet, sun, rAfel);
        float deltaT = Mathf.Abs(tPeriC - tAfelC);

        lastPerihelionDist = rPeri;
        lastAphelionDist = rAfel;
        lastPerihelionTempC = tPeriC;
        lastAphelionTempC = tAfelC;

        // Diagnóstico de Zona Habitável & Qualidade de Vida!
        float lumScale = Mathf.Clamp(Mathf.Sqrt(Mathf.Max(sun.stellarLuminosity, 0.04f)), 0.35f, 4.5f);
        float hzIn = 17.5f * lumScale;
        float hzOut = 26.5f * lumScale;
        bool periInHZ = (rPeri >= hzIn && rPeri <= hzOut);
        bool afelInHZ = (rAfel >= hzIn && rAfel <= hzOut);

        if (planet.bodyType == CelestialBodyType.GasGiant || planet.bodyType == CelestialBodyType.IceGiant)
        {
            lastOrbitHabitabilityNote = $"<color=#94A3B8>Zona Habitável: <b>{hzIn:F0}–{hzOut:F0} u</b> · Sem superfície sólida para vida · Verlet ΔE: {relativeEnergyDriftPct:F3}%</color>";
        }
        else if (periInHZ && afelInHZ && deltaT <= 22f && planet.isHabitableForLife)
        {
            lastOrbitHabitabilityNote = "<color=#34D399><b>Zona Habitável: DENTRO</b> · Órbita quase circular → clima ameno e <b>alta qualidade de vida</b>!</color>";
        }
        else if (periInHZ || afelInHZ || (rPeri < hzIn && rAfel > hzOut))
        {
            lastOrbitHabitabilityNote = $"<color=#F59E0B><b>Órbita Alongada (e={ecc:F2}) CRUZA Z. Habitável!</b> Extremos de calor/frio (ΔT={deltaT:F0}°C) comprometem a vida!</color>";
        }
        else if (rAfel < hzIn)
        {
            lastOrbitHabitabilityNote = "<color=#F87171><b>Fora da Zona Habitável (muito próximo):</b> radiação excessiva evapora água líquida!</color>";
        }
        else
        {
            lastOrbitHabitabilityNote = "<color=#60C8FF><b>Fora da Zona Habitável (muito distante):</b> frio extremo congela toda a água superficial!</color>";
        }

        EnsureApsidesMarkersBuilt();
        SetApsidesMarkersVisible(true);

        perihelionMarkerObj.transform.position = periPos;
        aphelionMarkerObj.transform.position = afelPos;

        if (perihelionLabel != null)
        {
            perihelionLabel.text = $"<color=#FF8A4C><b>PERIÉLIO</b></color>\n<size=72%>Mais Próximo ({rPeri:F1} u)\nMais Quente: <b>{tPeriC:F0}°C</b></size>";
            OrientBillboardLabel(perihelionLabel.transform);
        }
        if (aphelionLabel != null)
        {
            aphelionLabel.text = $"<color=#60C8FF><b>AFÉLIO</b></color>\n<size=72%>Mais Distante ({rAfel:F1} u)\nMais Frio: <b>{tAfelC:F0}°C</b></size>";
            OrientBillboardLabel(aphelionLabel.transform);
        }

        // Linha sutil conectando Periélio ↔ Sol ↔ Afélio (Eixo Maior da Elipse)
        if (apsidesAxisLine != null)
        {
            apsidesAxisLine.positionCount = 2;
            apsidesAxisLine.SetPosition(0, periPos);
            apsidesAxisLine.SetPosition(1, afelPos);
        }

        // Traça a elipse osculante prevista sempre que a órbita estiver alongada (e >= 0,04)
        if (osculatingEllipseLine != null)
        {
            if (ecc >= 0.035f)
            {
                float bAxis = semiMajorA * Mathf.Sqrt(Mathf.Max(0.01f, 1f - ecc * ecc));
                Vector3 center = sun.transform.position - periDir * (semiMajorA * ecc);
                const int segs = 72;
                osculatingEllipseLine.positionCount = segs;
                for (int i = 0; i < segs; i++)
                {
                    float ang = (i / (float)segs) * Mathf.PI * 2f;
                    Vector3 pt = center + periDir * (Mathf.Cos(ang) * semiMajorA) + minorDir * (Mathf.Sin(ang) * bAxis);
                    osculatingEllipseLine.SetPosition(i, pt);
                }
            }
            else
            {
                osculatingEllipseLine.positionCount = 0;
            }
        }
    }

    private void EnsureApsidesMarkersBuilt()
    {
        if (perihelionMarkerObj != null) return;
        EnsureContainers();

        perihelionMarkerObj = CreateApsisBeacon("Marker_Perielio", new Color(1.0f, 0.45f, 0.16f, 1f), out perihelionLabel);
        aphelionMarkerObj = CreateApsisBeacon("Marker_Afelio", new Color(0.28f, 0.78f, 1.0f, 1f), out aphelionLabel);

        GameObject axisObj = new GameObject("Line_Apsides");
        axisObj.transform.SetParent(effectsContainer, false);
        apsidesAxisLine = axisObj.AddComponent<LineRenderer>();
        apsidesAxisLine.sharedMaterial = CelestialBody.CreateURPTransparentMaterial(new Color(0.85f, 0.90f, 1.0f, 0.20f), null, true);
        apsidesAxisLine.startWidth = 0.05f; apsidesAxisLine.endWidth = 0.05f;
        apsidesAxisLine.useWorldSpace = true;

        GameObject ellObj = new GameObject("Line_OsculatingEllipse");
        ellObj.transform.SetParent(effectsContainer, false);
        osculatingEllipseLine = ellObj.AddComponent<LineRenderer>();
        osculatingEllipseLine.sharedMaterial = CelestialBody.CreateURPTransparentMaterial(new Color(1.0f, 0.78f, 0.30f, 0.40f), null, true);
        osculatingEllipseLine.startWidth = 0.07f; osculatingEllipseLine.endWidth = 0.07f;
        osculatingEllipseLine.useWorldSpace = true;
        osculatingEllipseLine.loop = true;
    }

    private GameObject CreateApsisBeacon(string objName, Color col, out TextMeshPro label)
    {
        GameObject root = new GameObject(objName);
        root.transform.SetParent(effectsContainer, false);

        GameObject dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dot.name = "BeaconDot";
        dot.transform.SetParent(root.transform, false);
        dot.transform.localScale = Vector3.one * 0.72f;
        var c = dot.GetComponent<Collider>();
        if (c != null) Destroy(c);
        Material m = new Material(CelestialBody.ResolveSafeUnlitShader());
        m.color = col;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
        dot.GetComponent<MeshRenderer>().sharedMaterial = m;

        GameObject lblObj = new GameObject("Label");
        lblObj.transform.SetParent(root.transform, false);
        lblObj.transform.localPosition = new Vector3(0f, 1.45f, 0f);
        label = lblObj.AddComponent<TextMeshPro>();
        label.fontSize = 6.0f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        if (Application.isPlaying)
        {
            try { label.outlineWidth = 0.24f; label.outlineColor = new Color32(0, 0, 0, 235); }
            catch { }
        }
        return root;
    }

    private static void OrientBillboardLabel(Transform t)
    {
        if (t == null || Camera.main == null) return;
        Vector3 dir = t.position - Camera.main.transform.position;
        float dist = dir.magnitude;
        if (dist > 0.01f)
        {
            t.rotation = Quaternion.LookRotation(dir / dist);
            t.localScale = Vector3.one * Mathf.Clamp(dist * 0.020f, 0.45f, 2.0f);
        }
    }

    private void SetApsidesMarkersVisible(bool visible)
    {
        if (perihelionMarkerObj != null && perihelionMarkerObj.activeSelf != visible) perihelionMarkerObj.SetActive(visible);
        if (aphelionMarkerObj != null && aphelionMarkerObj.activeSelf != visible) aphelionMarkerObj.SetActive(visible);
        if (apsidesAxisLine != null && apsidesAxisLine.gameObject.activeSelf != visible) apsidesAxisLine.gameObject.SetActive(visible);
        if (osculatingEllipseLine != null && osculatingEllipseLine.gameObject.activeSelf != visible) osculatingEllipseLine.gameObject.SetActive(visible);
    }

    private void UpdateBarycenterMarker(bool show)
    {
        if (!show) { if (barycenterMarkerObj != null) barycenterMarkerObj.SetActive(false); return; }
        if (barycenterMarkerObj == null)
        {
            EnsureContainers();
            barycenterMarkerObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            barycenterMarkerObj.name = "CentroDeMassa_Baricentro";
            barycenterMarkerObj.transform.SetParent(effectsContainer, false);
            barycenterMarkerObj.transform.localScale = Vector3.one * 0.75f;
            var col = barycenterMarkerObj.GetComponent<Collider>();
            if (col != null) Destroy(col);
            Material m = new Material(CelestialBody.ResolveSafeUnlitShader());
            Color c = new Color(0.96f, 0.65f, 0.14f, 1f);
            m.color = c;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            barycenterMarkerObj.GetComponent<MeshRenderer>().sharedMaterial = m;
        }
        barycenterMarkerObj.SetActive(true);
        barycenterMarkerObj.transform.position = systemBarycenter;
    }

    private void SpawnImpactDebris(Vector3 center, Vector3 baseVel, float offsetRadius, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 randDir = Random.onUnitSphere; randDir.y *= 0.35f; randDir.Normalize();
            Vector3 pos = center + randDir * (offsetRadius * 1.25f + Random.Range(0.4f, 1.0f));
            Vector3 vel = baseVel + randDir * Random.Range(2.2f, 5.5f);
            CelestialBody d = CreateCelestialBody($"Fragmento_{i}", CelestialBodyType.Debris, PlanetVisualProfile.Generic,
                0.0005f, 0.0005f, 0.02f, 0f, 0.16f, pos, vel,
                new Color(1f, 0.55f, 0.15f), new Color(0.9f, 0.25f, 0.05f), 0f, 0f, 1200f, false, "Fragmento.");
            Destroy(d.gameObject, 3.0f);
        }
    }

    private IEnumerator SpawnRingWaveCoroutine(Vector3 center, Color color, float maxRadius, float duration)
    {
        EnsureContainers();
        GameObject ringObj = new GameObject("OpenShockwaveRing");
        ringObj.transform.SetParent(effectsContainer, false);
        ringObj.transform.position = center;
        LineRenderer lr = ringObj.AddComponent<LineRenderer>();
        Material mat = new Material(CelestialBody.ResolveSafeUnlitShader());
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        lr.sharedMaterial = mat; lr.useWorldSpace = false; lr.loop = true;
        int segs = 56; lr.positionCount = segs;
        Vector3[] unit = new Vector3[segs];
        for (int i = 0; i < segs; i++) { float ang = (i / (float)segs) * Mathf.PI * 2f; unit[i] = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)); }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime * Mathf.Clamp(timeScale, 0.25f, 2.0f);
            float t = Mathf.Clamp01(elapsed / duration);
            float r = Mathf.Lerp(1.2f, maxRadius, 1f - Mathf.Pow(1f - t, 2f));
            float w = Mathf.Lerp(0.32f, 0.03f, t);
            if (lr != null) { lr.startWidth = w; lr.endWidth = w; for (int i = 0; i < segs; i++) lr.SetPosition(i, unit[i] * r); }
            yield return null;
        }
        if (ringObj != null) Destroy(ringObj);
    }

    private CelestialBody CreateSunBody(string sunName, float sunMassEarth, bool isSinglePlanetFocus)
    {
        float sunVisR = CelestialBody.ComputeProportionalVisualRadius(SunRadiusEarth, CelestialBodyType.Star, isSinglePlanetFocus);
        CelestialBody sun = CreateCelestialBody(
            sunName, CelestialBodyType.Star, PlanetVisualProfile.Sun,
            sunMassEarth, SunMassEarth, SunRadiusEarth, 0.00005f, sunVisR,
            Vector3.zero, Vector3.zero,
            new Color(1f, 0.88f, 0.44f), new Color(1f, 0.56f, 0.14f),
            0f, 7.25f, 5778f, false,
            "Estrela central — 99,86% da massa do Sistema Solar (332.946 M_Terra, 109,1 R_Terra)."
        );
        sun.stellarLuminosity = 1.0f;
        sun.rotationSpeed = 6f;
        return sun;
    }

    private CelestialBody CreateOrbitingPlanetFromSpec(CelestialBody centralBody, NSSDCPlanetSpec spec, bool isSinglePlanetFocus = false)
    {
        float dist = spec.orbitDistance;
        float rad = spec.initialAngleDeg * Mathf.Deg2Rad;
        Quaternion inclRot = Quaternion.Euler(spec.inclinationDeg, 0f, 0f);

        Vector3 localPos = new Vector3(Mathf.Cos(rad) * dist, 0f, Mathf.Sin(rad) * dist);
        Vector3 localTangent = new Vector3(-Mathf.Sin(rad), 0f, Mathf.Cos(rad));
        Vector3 worldPos = centralBody.transform.position + inclRot * localPos;
        float speed = Mathf.Sqrt(gravitationalConstantG * centralBody.mass / Mathf.Max(dist, 1.0f));
        Vector3 worldVel = centralBody.velocity + (inclRot * localTangent) * speed;

        float visR = CelestialBody.ComputeProportionalVisualRadius(spec.radiusEarth, spec.bodyType, isSinglePlanetFocus);
        return CreateCelestialBody(
            spec.name, spec.bodyType, spec.profile,
            spec.massEarth, spec.massEarth, spec.radiusEarth, spec.flattening, visR,
            worldPos, worldVel, spec.primaryColor, spec.secondaryColor,
            spec.waterPct, spec.axialTiltDeg, spec.tempK, spec.hasRings, spec.summary,
            centralBody, spec.inclinationDeg, spec.orbitTint
        );
    }

    public CelestialBody CreateCelestialBody(
        string name, CelestialBodyType type, PlanetVisualProfile profile,
        float simMass, float nssdcMass, float nssdcRadius, float nssdcFlattening, float visualRadius,
        Vector3 position, Vector3 velocity,
        Color primaryCol, Color secondaryCol, float waterPct, float axialTiltDeg, float initialTempK,
        bool hasRings, string info, CelestialBody parentBody = null, float orbitInclination = 0f, Color? orbitTint = null)
    {
        EnsureContainers();
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(bodiesContainer, false);
        obj.transform.position = position;

        CelestialBody cb = obj.AddComponent<CelestialBody>();
        cb.bodyName = name; cb.bodyType = type; cb.visualProfile = profile;
        cb.mass = simMass; cb.initialMass = Mathf.Max(simMass, 0.0001f);
        cb.nssdcMassEarth = nssdcMass; cb.nssdcRadiusEarth = nssdcRadius; cb.nssdcFlattening = nssdcFlattening;
        cb.baseVisualRadius = visualRadius; cb.radius = visualRadius;
        cb.velocity = velocity; cb.waterPercentage = waterPct; cb.axialTilt = axialTiltDeg;
        cb.surfaceTempK = initialTempK; cb.equilibriumTempK = initialTempK; cb.baselineTempK = initialTempK;
        cb.astronomicalInfo = info; cb.parentOrbitBody = parentBody; cb.orbitalInclinationDeg = orbitInclination;
        cb.initialOrbitRadius = parentBody != null ? Vector3.Distance(position, parentBody.transform.position) : position.magnitude;
        if (type == CelestialBodyType.Star) cb.starTemperatureK = initialTempK;

        cb.InitializeVisuals(primaryCol, secondaryCol, hasRings, orbitTint);
        bodies.Add(cb);
        return cb;
    }
}
