using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;

public enum CosmicAppState
{
    WelcomeScreen = 0,         // Tela 1: COSMOS VR + Botão JOGAR
    NameEntryScreen = 1,       // Tela 2: Identificação do Pesquisador
    PhaseSelectScreen = 2,     // Tela 3: Seleção dos 3 Cenários Investigativos (sem botão PRÓXIMA!)
    ActiveSimulation = 3,      // Tela 4: Simulação 3D Limpa + Modal Teoria & Limites
    FinalQuizScreen = 4,       // Tela 5: Quiz Científico (4 Questões)
    GamifiedRankingScreen = 5  // Tela 6: Ranking Científico
}

/// <summary>
/// Interface Padronizada e Científica do COSMOS VR (Design System Dark-Slate & Aerospace Blue):
/// - Paleta única e sóbria sem poluição cromática: 75%+ da tela livre para manipulação e observação 3D.
/// - Tela 3 com 3 cenários investigativos oficiais (Sol–Terra–Lua, Sistema Solar Interno, Perturbações Externas)
///   navegados diretamente por abas, setas ◄/►, LB/RB ou gesto de deslizar (sem botão PRÓXIMA!).
/// - Modal recolhível [T] Teoria & Limites explicitando o que a Mecânica Clássica responde vs. Relatividade Geral.
/// </summary>
public class CosmicSandboxHUD : MonoBehaviour
{
    public static CosmicSandboxHUD Instance { get; private set; }

    // =========================================================================
    // PALETA CIENTÍFICA PADRONIZADA (DESIGN SYSTEM ÚNICO)
    // =========================================================================
    private static readonly Color ColSpaceBg       = new Color(0.024f, 0.043f, 0.086f, 1.00f); // #060B16
    private static readonly Color ColSurface       = new Color(0.047f, 0.082f, 0.149f, 1.00f); // #0C1526
    private static readonly Color ColSurfaceGlass  = new Color(0.047f, 0.082f, 0.149f, 0.88f); // #0C1526 88%
    private static readonly Color ColSurfaceElev   = new Color(0.075f, 0.125f, 0.227f, 1.00f); // #13203A
    private static readonly Color ColBorder        = new Color(0.173f, 0.302f, 0.459f, 0.85f); // #2C4D75
    private static readonly Color ColBorderActive  = new Color(0.376f, 0.647f, 0.980f, 1.00f); // #60A5FA
    private static readonly Color ColAccent        = new Color(0.145f, 0.388f, 0.922f, 1.00f); // #2563EB
    private static readonly Color ColAccentSoft    = new Color(0.098f, 0.235f, 0.490f, 0.95f); // #193C7D
    private static readonly Color ColTextMain      = new Color(0.945f, 0.961f, 0.976f, 1.00f); // #F1F5F9
    private static readonly Color ColTextMuted     = new Color(0.580f, 0.639f, 0.722f, 1.00f); // #94A3B8
    private static readonly Color ColEmerald       = new Color(0.090f, 0.410f, 0.280f, 1.00f);
    private static readonly Color ColAmberBorder   = new Color(0.961f, 0.620f, 0.043f, 0.90f); // #F59E0B
    private static readonly Color ColError         = new Color(0.550f, 0.140f, 0.160f, 1.00f);

    [Header("Estado do Aplicativo")]
    public CosmicAppState appState = CosmicAppState.WelcomeScreen;
    public string playerName = "";
    public int selectedPhaseIndex = 0; // 0..2 (3 Cenários Investigativos)

    public bool IsTheoryModalOpen => theoryModalRoot != null && theoryModalRoot.activeSelf;

    private const int TotalScenarios = 3;

    // Raízes das 6 telas
    private GameObject welcomeScreenRoot;
    private GameObject nameEntryScreenRoot;
    private GameObject phaseSelectScreenRoot;
    private GameObject simulationHudRoot;
    private GameObject finalQuizScreenRoot;
    private GameObject gamifiedRankingScreenRoot;

    // Tela 1: Welcome
    private RectTransform welcomePlayBtnRect;

    // Tela 2: Teclado
    private TextMeshProUGUI yourNameValueText;
    private readonly List<Image> keyBorderImgs = new List<Image>();
    private readonly List<Image> keyInnerImgs = new List<Image>();
    private readonly List<TextMeshProUGUI> keyLabelTxts = new List<TextMeshProUGUI>();
    private readonly List<RectTransform> keyRects = new List<RectTransform>();
    private readonly string[] row1Keys = { "A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K" };
    private readonly string[] row2Keys = { "L", "M", "N", "O", "P", "Q", "R", "S", "T", "U", "V" };
    private readonly string[] row3Keys = { "W", "X", "Y", "Z", "APAGAR", "ESPACO", "END" };
    private int kbRow = 0;
    private int kbCol = 0;

    // Tela 3: Seleção dos 3 Cenários (sem PRÓXIMA!)
    private TextMeshProUGUI phaseTopNumberText;
    private TextMeshProUGUI phaseMainTitleText;
    private Image phaseArtworkImage;
    private TextMeshProUGUI phaseModelText;
    private TextMeshProUGUI phaseExperimentsText;
    private TextMeshProUGUI phaseLimitsText;
    private RectTransform phaseStartBtnRect;
    private RectTransform phaseQuizBtnRect;
    private readonly List<Image> phaseTabBgs = new List<Image>();
    private readonly List<Image> phaseTabBorders = new List<Image>();
    private readonly List<RectTransform> phaseTabRects = new List<RectTransform>();
    private float lastMenuActionTime = -10f;

    // Suporte a gesto de deslizar (swipe horizontal) na Tela 3
    private bool isSwipingScenario = false;
    private Vector2 swipeStartPos;

    // Tela 4: HUD Enxuto & Padronizado da Simulação
    private TextMeshProUGUI simTopHeaderText;
    private TextMeshProUGUI simCameraBtnText;
    private Image simForceBtnBg;
    private TextMeshProUGUI simForceBtnText;
    private Image simHabZoneBtnBg;
    private TextMeshProUGUI simHabZoneBtnText;
    private Image simTheoryBtnBg;
    private TextMeshProUGUI simTheoryBtnText;
    private Image simMomentumBtnBg;
    private TextMeshProUGUI simMomentumBtnText;
    private Image simGravityBtnBg;
    private TextMeshProUGUI simGravityBtnText;
    private Image simPauseBtnBg;
    private TextMeshProUGUI simPauseBtnText;
    private TextMeshProUGUI simTelemetryText;
    private RectTransform simTelemetryCardRect;
    private RectTransform simTheoryStripRect;
    private Image simZoomBtnBg;
    private TextMeshProUGUI simZoomBtnText;
    private int hudReadZoomLevel = 0; // 0=Normal (1.0x), 1=Ampliado (1.30x), 2=Grande (1.55x)
    private GameObject simGazePillRoot;
    private TextMeshProUGUI simGazeTargetText;
    private TextMeshProUGUI simInfoHeadlineText;
    private TextMeshProUGUI simInfoBodyText;
    private readonly List<Image> dockCardBackgrounds = new List<Image>();
    private readonly List<RectTransform> dockCardRects = new List<RectTransform>();
    private readonly List<TextMeshProUGUI> dockCardActionTexts = new List<TextMeshProUGUI>();
    private readonly List<(RectTransform rect, System.Action action)> simTopPillFallbacks = new List<(RectTransform, System.Action)>();

    // Modal Recolhível: Teoria & Limites (com Zoom de Leitura + Foco por Coluna + Pan!)
    private GameObject theoryModalRoot;
    private RectTransform theoryModalCardRect;
    private TextMeshProUGUI theoryModalZoomBtnText;
    private float theoryModalZoom = 1.0f;
    private Vector2 theoryModalPan = Vector2.zero;
    private int theoryFocusCol = 0; // 0=Completo, -1=Esquerda, +1=Direita
    private TextMeshProUGUI theoryModelSummaryText;
    private TextMeshProUGUI theoryClassicalVsGrText;
    private TextMeshProUGUI theoryConservationText;

    // Tela 5: Quiz Científico (4 Questões)
    private int quizQuestionIndex = 0;
    private int quizSelectedOption = 0;
    private bool quizShowingFeedback = false;
    private TextMeshProUGUI quizHeaderText;
    private TextMeshProUGUI quizQuestionText;
    private TextMeshProUGUI quizFeedbackText;
    private readonly List<Image> quizOptBgs = new List<Image>();
    private readonly List<Image> quizOptBorders = new List<Image>();
    private readonly List<TextMeshProUGUI> quizOptTxts = new List<TextMeshProUGUI>();
    private readonly List<RectTransform> quizOptRects = new List<RectTransform>();

    private struct QuizQuestionData
    {
        public string tag;
        public string question;
        public string[] options;
        public int correctIdx;
        public int points;
        public string explanation;
    }

    private readonly QuizQuestionData[] quizQuestions = new QuizQuestionData[]
    {
        new QuizQuestionData
        {
            tag = "QUESTÃO 1 DE 4  ·  SOL–TERRA–LUA & VELOCIDADE DE ESCAPE",
            question = "No sistema Sol–Terra–Lua, o que ocorre quando a velocidade orbital de um corpo atinge ou supera a velocidade de escape v_esc = √(2GM/r)?",
            options = new string[] {
                "A) A energia orbital fica negativa e o corpo cai imediatamente no astro central",
                "B) A energia mecânica específica torna-se não negativa (E ≥ 0) e o corpo segue trajetória aberta, escapando do campo gravitacional",
                "C) A órbita permanece perfeitamente circular com raio menor"
            },
            correctIdx = 1,
            points = 300,
            explanation = "Correto! Quando v ≥ v_esc, a energia específica E = v²/2 − GM/r deixa de ser negativa (E ≥ 0) e a órbita abre-se em parábola ou hipérbole."
        },
        new QuizQuestionData
        {
            tag = "QUESTÃO 2 DE 4  ·  MASSA NA ÓRBITA & CONSERVAÇÃO DE MOMENTO",
            question = "Por que aumentar a massa de um planeta mantendo a mesma velocidade quase não altera sua própria órbita imediata — e quando ela muda para elipse?",
            options = new string[] {
                "A) Porque m cancela-se em GMm/r² = mv²/r; a órbita alonga-se se o momento linear (p = m·v) for conservado (v cai), além de deslocar o baricentro e perturbar vizinhos",
                "B) Porque a força gravitacional não depende da massa dos corpos celestes",
                "C) Porque o Sol mantém-se rigorosamente imóvel independente da massa planetária"
            },
            correctIdx = 0,
            points = 300,
            explanation = "Correto! A massa de teste cancela-se na aceleração gravitacional; com p = m·v conservado, v diminui e alonga a órbita, enquanto o aumento de massa desloca o baricentro."
        },
        new QuizQuestionData
        {
            tag = "QUESTÃO 3 DE 4  ·  MASSA EXTREMA: ANÃ MARROM & SISTEMA BINÁRIO",
            question = "Segundo a astrofísica, o que ocorre se aumentarmos drasticamente a massa de um gigante gasoso como Júpiter em ~13x e depois em ~80x?",
            options = new string[] {
                "A) Planetas rochosos como a Terra viram super-estrelas imediatamente ao dobrar de massa",
                "B) A ~13 M_Júpiter inicia fusão de deutério (Anã Marrom) e a ~80 M_Júpiter inicia fusão de hidrogênio (Estrela Anã Vermelha), formando um sistema binário",
                "C) O Sol permanece rigorosamente imóvel e nada muda nas órbitas vizinhas"
            },
            correctIdx = 1,
            points = 300,
            explanation = "Correto! Gigantes gasosos ricos em H/He tornam-se Anãs Marrons (~13 M_Júpiter) e Anãs Vermelhas (~80 M_Júpiter), deslocando o baricentro para fora do Sol!"
        },
        new QuizQuestionData
        {
            tag = "QUESTÃO 4 DE 4  ·  FRONTEIRA CLÁSSICA × RELATIVIDADE GERAL",
            question = "Qual fenômeno NÃO é respondido pela Mecânica Clássica newtoniana (F = Gm₁m₂/r²) e exige obrigatoriamente a Relatividade Geral de Einstein?",
            options = new string[] {
                "A) A 3ª Lei de Kepler e a deflexão gravitacional newtoniana de asteroides",
                "B) A precessão anômala do periélio de Mercúrio (43\"/século), o horizonte de eventos real de buracos negros e a curvatura do espaço-tempo",
                "C) A conservação do momento angular orbital em órbitas planetárias de baixa velocidade"
            },
            correctIdx = 1,
            points = 300,
            explanation = "Correto! A física newtoniana modela muito bem órbitas em regime v << c, mas precessão relativística de Mercúrio, horizonte de eventos e curvatura do espaço-tempo exigem Relatividade Geral."
        }
    };

    // Tela 6: Ranking Científico
    private TextMeshProUGUI rankPlayerBannerText;
    private readonly TextMeshProUGUI[] podiumNameTexts = new TextMeshProUGUI[3];
    private readonly TextMeshProUGUI[] podiumScoreTexts = new TextMeshProUGUI[3];
    private TextMeshProUGUI rankOthersText;
    private int rankingSelectedAction = 0;
    private readonly List<Image> rankActionBgs = new List<Image>();
    private readonly List<Image> rankActionBorders = new List<Image>();
    private readonly List<TextMeshProUGUI> rankActionTxts = new List<TextMeshProUGUI>();
    private readonly List<RectTransform> rankActionRects = new List<RectTransform>();

    private float nextNavInputTime = 0f;
    private bool uiBuiltInRuntime = false;
    private int lastScreenW = 0;
    private int lastScreenH = 0;

    // Sprites
    private static Sprite panelSprite;
    private static Sprite pillSprite;
    private static Sprite circleSprite;
    private static Sprite playTriangleSprite;
    private static Sprite welcomeBgSprite;
    private static Sprite iconTargetSprite;
    private static Sprite iconFlaskSprite;
    private static Sprite iconBulbSprite;
    private static readonly Sprite[] scenarioArtworkSprites = new Sprite[TotalScenarios];

    private void Awake()
    {
        Instance = this;
        EnsureSpritesGenerated();
        ApplySafeCanvasScaling();
        if (Application.isPlaying)
        {
            ConfigureRuntimeEventSystem();
            RebuildAllScreensNow();
        }
    }

    private void ApplySafeCanvasScaling()
    {
        lastScreenW = Screen.width;
        lastScreenH = Screen.height;

        bool wantStereo = MobileVRRig.Instance != null ? MobileVRRig.Instance.isSplitScreenVR : true;
        ApplyStereoHUDMode(wantStereo);
    }

    /// <summary>
    /// Modo Estereoscópico VR (Tela Dividida nos 2 Olhos):
    /// Anexa o Canvas em WorldSpace à cabeça (headPivot) com escala óptica exata para caber 100%
    /// dentro da lente esquerda E da lente direita simultaneamente — menus, teclado, HUD, teoria e quiz!
    /// </summary>
    public void ApplyStereoHUDMode(bool stereoSplitScreen)
    {
        Canvas canvas = GetComponent<Canvas>();
        RectTransform rt = GetComponent<RectTransform>();
        if (canvas == null || rt == null) return;

        MobileVRRig rig = MobileVRRig.Instance != null ? MobileVRRig.Instance : FindAnyObjectByType<MobileVRRig>();

        if (stereoSplitScreen && rig != null && rig.headPivot != null && rig.leftEyeCamera != null)
        {
            CanvasScaler scaler = GetComponent<CanvasScaler>();
            if (scaler != null) scaler.enabled = false;

            if (transform.parent != rig.headPivot)
                transform.SetParent(rig.headPivot, false);

            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = rig.leftEyeCamera;
            canvas.sortingOrder = 100;

            const float visorDistance = 1.40f;
            float fovRad = rig.leftEyeCamera.fieldOfView * Mathf.Deg2Rad;
            float visibleH = 2.0f * visorDistance * Mathf.Tan(fovRad * 0.5f);
            float eyeAspect = (Screen.width * 0.5f) / Mathf.Max((float)Screen.height, 1f);
            float visibleW = visibleH * eyeAspect;

            // Encaixe óptico de 92% em cada olho: 100% visível nos 2 olhos sem cortes nas lentes VR!
            float scale = Mathf.Min((visibleW * 0.92f) / 1920f, (visibleH * 0.92f) / 1080f);

            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(1920f, 1080f);
            rt.localPosition = new Vector3(0f, 0f, visorDistance);
            rt.localRotation = Quaternion.identity;
            rt.localScale = new Vector3(scale, scale, scale);
        }
        else
        {
            if (transform.parent != null)
                transform.SetParent(null, false);

            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.enabled = true;
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                float aspect = Screen.width / Mathf.Max((float)Screen.height, 1f);
                scaler.matchWidthOrHeight = aspect >= (1920f / 1080f) ? 1.0f : 0.0f;
            }
        }
    }

    private bool IsPointInRect(RectTransform rt, Vector2 screenPos)
    {
        if (rt == null) return false;
        Canvas c = GetComponent<Canvas>();
        if (c != null && c.renderMode == RenderMode.WorldSpace && MobileVRRig.Instance != null)
        {
            Camera left = MobileVRRig.Instance.leftEyeCamera;
            Camera right = MobileVRRig.Instance.rightEyeCamera;
            if (left != null && RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, left)) return true;
            if (right != null && right.enabled && RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, right)) return true;
            return false;
        }
        return RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, null);
    }

    private void ConfigureRuntimeEventSystem()
    {
        EventSystem es = EventSystem.current != null ? EventSystem.current : FindAnyObjectByType<EventSystem>();
        if (es == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            es = esObj.AddComponent<EventSystem>();
            esObj.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }
        es.sendNavigationEvents = false;
        es.SetSelectedGameObject(null);

        var inputMod = es.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        if (inputMod != null) inputMod.enabled = true;

        var xrMod = es.GetComponent<UnityEngine.XR.Interaction.Toolkit.UI.XRUIInputModule>();
        if (xrMod != null) xrMod.enabled = false;
    }

    private Button AttachCleanButton(GameObject targetObj, UnityEngine.Events.UnityAction onClick, float debounceSec = 0.18f)
    {
        Button btn = targetObj.GetComponent<Button>();
        if (btn == null) btn = targetObj.AddComponent<Button>();
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        Graphic g = targetObj.GetComponent<Graphic>();
        if (g != null) { g.raycastTarget = true; btn.targetGraphic = g; }
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() =>
        {
            if (debounceSec > 0f && Time.unscaledTime - lastMenuActionTime < debounceSec) return;
            lastMenuActionTime = Time.unscaledTime;
            onClick?.Invoke();
        });
        return btn;
    }

    private bool TryGetDirectPointerDown(out Vector2 screenPos)
    {
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) { screenPos = Touchscreen.current.primaryTouch.position.ReadValue(); return true; }
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) { screenPos = Mouse.current.position.ReadValue(); return true; }
        if (Input.touchCount > 0 && Input.GetTouch(0).phase == UnityEngine.TouchPhase.Began) { screenPos = Input.GetTouch(0).position; return true; }
        if (Input.GetMouseButtonDown(0)) { screenPos = Input.mousePosition; return true; }
        screenPos = Vector2.zero;
        return false;
    }

    private bool TryGetDirectPointerUp(out Vector2 screenPos)
    {
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasReleasedThisFrame) { screenPos = Touchscreen.current.primaryTouch.position.ReadValue(); return true; }
        if (Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame) { screenPos = Mouse.current.position.ReadValue(); return true; }
        if (Input.touchCount > 0 && (Input.GetTouch(0).phase == UnityEngine.TouchPhase.Ended || Input.GetTouch(0).phase == UnityEngine.TouchPhase.Canceled)) { screenPos = Input.GetTouch(0).position; return true; }
        if (Input.GetMouseButtonUp(0)) { screenPos = Input.mousePosition; return true; }
        screenPos = Vector2.zero;
        return false;
    }

    private void Start()
    {
        if (Application.isPlaying && !uiBuiltInRuntime) RebuildAllScreensNow();
        ApplySafeCanvasScaling();
        SetAppState(CosmicAppState.WelcomeScreen);
    }

    public static CosmicSandboxHUD BuildCosmicHUD(Transform parentHead)
    {
        EnsureSpritesGenerated();
        string[] oldHuds = { "Visor_Tatico_Militar", "Visor_Cosmico_Astronomia", "Canvas_HUD", "Visor_HUD" };
        foreach (var h in oldHuds) { var obj = GameObject.Find(h); if (obj != null) DestroyImmediate(obj); }

        GameObject visorRoot = new GameObject("Visor_Cosmico_Astronomia");
        Canvas canvas = visorRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = visorRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1.0f;

        visorRoot.AddComponent<GraphicRaycaster>();
        return visorRoot.AddComponent<CosmicSandboxHUD>();
    }

    private void RebuildAllScreensNow()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            if (Application.isPlaying) Destroy(transform.GetChild(i).gameObject);
            else DestroyImmediate(transform.GetChild(i).gameObject);
        }

        BuildWelcomeScreen(transform);
        BuildNameEntryScreen(transform);
        BuildPhaseSelectScreen(transform);
        BuildActiveSimulationHUD(transform);
        BuildFinalQuizScreen(transform);
        BuildGamifiedRankingScreen(transform);

        uiBuiltInRuntime = true;
    }

    private static void EnsureSpritesGenerated()
    {
        if (panelSprite == null) panelSprite = GenerateCleanPanelSprite();
        if (pillSprite == null) pillSprite = GenerateRoundedPillSprite();
        if (circleSprite == null) circleSprite = GenerateCircleSprite();
        if (playTriangleSprite == null) playTriangleSprite = GeneratePlayTriangleSprite();
        if (iconTargetSprite == null) iconTargetSprite = GenerateTargetIconSprite();
        if (iconFlaskSprite == null) iconFlaskSprite = GenerateFlaskIconSprite();
        if (iconBulbSprite == null) iconBulbSprite = GenerateBulbIconSprite();

        if (welcomeBgSprite == null)
        {
            Texture2D tex = Resources.Load<Texture2D>("CosmosWelcomeBg_Clean");
            if (tex == null) tex = Resources.Load<Texture2D>("CosmosWelcomeBg");
            if (tex != null) welcomeBgSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        }

        string[] artNames = { "Phase1_Art", "Phase2_Art", "Phase3_Art" };
        for (int i = 0; i < TotalScenarios; i++)
        {
            if (scenarioArtworkSprites[i] == null)
            {
                Texture2D t = Resources.Load<Texture2D>(artNames[i]);
                if (t != null) scenarioArtworkSprites[i] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f));
                else scenarioArtworkSprites[i] = GenerateFallbackArtworkSprite();
            }
        }
    }

    // =========================================================================
    // LEITURA DE NAVEGAÇÃO (CONTROLE BLUETOOTH + TECLADO)
    // =========================================================================
    private void ReadMenuNavigation(out int dCol, out int dRow)
    {
        dCol = 0; dRow = 0;
        if (Time.time < nextNavInputTime) return;
        float hx = 0f, hy = 0f;

        if (Gamepad.current != null)
        {
            Vector2 dpad = Gamepad.current.dpad.ReadValue();
            Vector2 stick = Gamepad.current.leftStick.ReadValue();
            if (Mathf.Abs(dpad.x) > 0.4f || Mathf.Abs(dpad.y) > 0.4f) { hx = dpad.x; hy = dpad.y; }
            else if (Mathf.Abs(stick.x) > 0.45f || Mathf.Abs(stick.y) > 0.45f) { hx = stick.x; hy = stick.y; }
        }
        if (Mathf.Abs(hx) < 0.3f && Mathf.Abs(hy) < 0.3f)
        {
            try { hx = Input.GetAxisRaw("Horizontal"); hy = Input.GetAxisRaw("Vertical"); } catch { }
        }
        if (Keyboard.current != null)
        {
            if (Keyboard.current.rightArrowKey.isPressed || Keyboard.current.dKey.isPressed) hx = 1f;
            else if (Keyboard.current.leftArrowKey.isPressed || Keyboard.current.aKey.isPressed) hx = -1f;
            if (Keyboard.current.upArrowKey.isPressed || Keyboard.current.wKey.isPressed) hy = 1f;
            else if (Keyboard.current.downArrowKey.isPressed || Keyboard.current.sKey.isPressed) hy = -1f;
        }

        if (Mathf.Abs(hx) > 0.45f || Mathf.Abs(hy) > 0.45f)
        {
            if (Mathf.Abs(hx) >= Mathf.Abs(hy)) dCol = hx > 0f ? 1 : -1;
            else dRow = hy > 0f ? -1 : 1;
            nextNavInputTime = Time.time + 0.19f;
        }
    }

    private bool WasConfirmPressed()
    {
        return (Gamepad.current != null && (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.rightTrigger.wasPressedThisFrame)) ||
               Input.GetKeyDown(KeyCode.JoystickButton0) ||
               Input.GetKeyDown(KeyCode.Return) ||
               Input.GetKeyDown(KeyCode.KeypadEnter) ||
               (Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame));
    }

    private bool WasBackPressed()
    {
        return (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame) ||
               Input.GetKeyDown(KeyCode.JoystickButton1) ||
               (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame);
    }

    // =========================================================================
    // TELA 1: PÁGINA INICIAL PADRONIZADA (100% OPACA)
    // =========================================================================
    private void BuildWelcomeScreen(Transform parent)
    {
        welcomeScreenRoot = CreateFullScreenLayer(parent, "Tela1_BemVindo_CosmosVR");
        welcomeScreenRoot.AddComponent<RectMask2D>();

        GameObject solidBacking = new GameObject("SolidSpaceBacking");
        solidBacking.transform.SetParent(welcomeScreenRoot.transform, false);
        StretchFull(solidBacking.AddComponent<RectTransform>());
        solidBacking.AddComponent<Image>().color = ColSpaceBg;

        if (welcomeBgSprite != null)
        {
            GameObject bgObj = new GameObject("Bg_CleanSpaceArt");
            bgObj.transform.SetParent(welcomeScreenRoot.transform, false);
            StretchFull(bgObj.AddComponent<RectTransform>());
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.sprite = welcomeBgSprite;
            bgImg.color = new Color(0.92f, 0.95f, 1.0f, 1.0f);
            AspectRatioFitter fitter = bgObj.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = welcomeBgSprite.rect.width / Mathf.Max(welcomeBgSprite.rect.height, 1f);
        }

        // Véu sutil para garantir legibilidade limpa sem ruído visual
        GameObject scrim = new GameObject("SubtleScrim");
        scrim.transform.SetParent(welcomeScreenRoot.transform, false);
        StretchFull(scrim.AddComponent<RectTransform>());
        Image scrimImg = scrim.AddComponent<Image>();
        scrimImg.color = new Color(0.02f, 0.04f, 0.08f, 0.38f);
        scrimImg.raycastTarget = false;

        GameObject titleCard = CreateCleanCard(welcomeScreenRoot.transform, "TitleBackdrop",
            new Vector2(0f, 160f), new Vector2(1240f, 320f),
            new Color(0.047f, 0.082f, 0.149f, 0.84f), ColBorder);
        titleCard.GetComponent<Image>().raycastTarget = false;
        titleCard.transform.parent.GetComponent<Image>().raycastTarget = false;

        CreateShadowedText(titleCard.transform, "Logo_Title",
            "<color=#F1F5F9><b>C O S M O</b></color>   <color=#60A5FA><b>V R</b></color>",
            new Vector2(0f, 52f), new Vector2(1180f, 130f), 104f, TextAlignmentOptions.Center, ColTextMain);

        GameObject divider = new GameObject("AccentLine");
        divider.transform.SetParent(titleCard.transform, false);
        RectTransform divRt = divider.AddComponent<RectTransform>();
        divRt.anchoredPosition = new Vector2(0f, -26f);
        divRt.sizeDelta = new Vector2(720f, 3f);
        Image divImg = divider.AddComponent<Image>();
        divImg.color = ColBorderActive;
        divImg.raycastTarget = false;

        CreateShadowedText(titleCard.transform, "Logo_Subtitle",
            "L A B O R A T Ó R I O   D E   M E C Â N I C A   C E L E S T E   E   G R A V I T A Ç Ã O",
            new Vector2(0f, -84f), new Vector2(1180f, 52f), 25f, TextAlignmentOptions.Center, ColTextMuted);

        // Botão Primário Padronizado (Aerospace Blue Sólido)
        GameObject playOuter = new GameObject("Botao_Jogar_Principal");
        playOuter.transform.SetParent(welcomeScreenRoot.transform, false);
        welcomePlayBtnRect = playOuter.AddComponent<RectTransform>();
        welcomePlayBtnRect.anchoredPosition = new Vector2(0f, -185f);
        welcomePlayBtnRect.sizeDelta = new Vector2(490f, 118f);
        Image outerImg = playOuter.AddComponent<Image>();
        outerImg.sprite = pillSprite; outerImg.type = Image.Type.Sliced; outerImg.color = ColBorderActive;

        GameObject playInner = new GameObject("InnerFill");
        playInner.transform.SetParent(playOuter.transform, false);
        RectTransform inRt = playInner.AddComponent<RectTransform>();
        inRt.anchorMin = Vector2.zero; inRt.anchorMax = Vector2.one;
        inRt.offsetMin = new Vector2(4f, 4f); inRt.offsetMax = new Vector2(-4f, -4f);
        Image inImg = playInner.AddComponent<Image>();
        inImg.sprite = pillSprite; inImg.type = Image.Type.Sliced; inImg.color = ColAccent;

        AttachCleanButton(playInner, () => SetAppState(CosmicAppState.NameEntryScreen));
        AttachCleanButton(playOuter, () => SetAppState(CosmicAppState.NameEntryScreen));

        GameObject iconCircle = new GameObject("PlayIconBadge");
        iconCircle.transform.SetParent(playInner.transform, false);
        RectTransform icRt = iconCircle.AddComponent<RectTransform>();
        icRt.anchoredPosition = new Vector2(-128f, 0f);
        icRt.sizeDelta = new Vector2(68f, 68f);
        Image icImg = iconCircle.AddComponent<Image>();
        icImg.sprite = circleSprite; icImg.color = new Color(1f, 1f, 1f, 0.94f); icImg.raycastTarget = false;

        GameObject triObj = new GameObject("PlayTriangle");
        triObj.transform.SetParent(iconCircle.transform, false);
        RectTransform triRt = triObj.AddComponent<RectTransform>();
        triRt.anchoredPosition = new Vector2(4f, 0f);
        triRt.sizeDelta = new Vector2(34f, 34f);
        Image triImg = triObj.AddComponent<Image>();
        triImg.sprite = playTriangleSprite; triImg.color = ColAccent; triImg.raycastTarget = false;

        CreateShadowedText(playInner.transform, "JogarLabel",
            "<b>J O G A R</b>", new Vector2(38f, 0f), new Vector2(310f, 88f), 48f, TextAlignmentOptions.Center, ColTextMain);

        GameObject hintPill = CreateCleanCard(welcomeScreenRoot.transform, "Hint_Iniciar",
            new Vector2(0f, -330f), new Vector2(760f, 52f),
            ColSurfaceGlass, ColBorder);
        CreateShadowedText(hintPill.transform, "Dica_Iniciar",
            "<color=#60A5FA><b>[Botão A / Enter]</b></color>  ou  <color=#F1F5F9><b>Toque em JOGAR</b></color> para começar",
            Vector2.zero, new Vector2(720f, 44f), 22f, TextAlignmentOptions.Center, ColTextMuted);
    }

    // =========================================================================
    // TELA 2: IDENTIFICAÇÃO DO PESQUISADOR (PALETA UNIFICADA)
    // =========================================================================
    private void BuildNameEntryScreen(Transform parent)
    {
        nameEntryScreenRoot = CreateFullScreenLayer(parent, "Tela2_Identificacao");

        GameObject bgObj = new GameObject("Bg_DarkNavy");
        bgObj.transform.SetParent(nameEntryScreenRoot.transform, false);
        StretchFull(bgObj.AddComponent<RectTransform>());
        bgObj.AddComponent<Image>().color = ColSpaceBg;

        CreateShadowedText(nameEntryScreenRoot.transform, "Logo_CosmosVR",
            "<color=#F1F5F9><b>COSMO</b></color> <color=#60A5FA><b>VR</b></color>\n" +
            "<size=40%><color=#94A3B8>I D E N T I F I C A Ç Ã O   D O   E S T U D A N T E</color></size>",
            new Vector2(0f, 382f), new Vector2(1400f, 132f), 58f, TextAlignmentOptions.Center, ColTextMain);

        keyBorderImgs.Clear(); keyInnerImgs.Clear(); keyLabelTxts.Clear(); keyRects.Clear();
        BuildKeyboardRow(nameEntryScreenRoot.transform, row1Keys, 165f, 148f, 128f, 114f, 0);
        BuildKeyboardRow(nameEntryScreenRoot.transform, row2Keys, 20f, 148f, 128f, 114f, 1);
        BuildKeyboardRow(nameEntryScreenRoot.transform, row3Keys, -130f, 215f, 190f, 114f, 2);

        GameObject nameBar = CreateCleanCard(nameEntryScreenRoot.transform, "Campo_YourName",
            new Vector2(0f, -310f), new Vector2(1320f, 96f),
            ColSurface, ColBorderActive);
        yourNameValueText = CreateShadowedText(nameBar.transform, "YourNameTxt",
            "<b>NOME:</b>   <color=#60A5FA><b>_</b></color>", Vector2.zero, new Vector2(1260f, 84f), 42f, TextAlignmentOptions.Center, ColTextMain);

        CreateShadowedText(nameEntryScreenRoot.transform, "Rodape_Teclado",
            "<color=#60A5FA><b>[Setas / Analógico]</b></color> Mover   ·   " +
            "<color=#F1F5F9><b>[Botão A / Toque]</b></color> Selecionar   ·   " +
            "<color=#94A3B8><b>[Botão X]</b></color> Apagar   ·   " +
            "<color=#34D399><b>[Botão Y / Start]</b></color> Confirmar",
            new Vector2(0f, -445f), new Vector2(1600f, 48f), 23f, TextAlignmentOptions.Center, ColTextMuted);

        RefreshNameKeyboardHighlight();
    }

    private void BuildKeyboardRow(Transform parent, string[] keys, float yPos, float spacingX, float width, float height, int rowIdx)
    {
        float startX = -((keys.Length - 1) * spacingX) * 0.5f;
        for (int c = 0; c < keys.Length; c++)
        {
            string k = keys[c];
            GameObject borderObj = new GameObject($"Key_R{rowIdx}_C{c}_{k}");
            borderObj.transform.SetParent(parent, false);
            RectTransform brt = borderObj.AddComponent<RectTransform>();
            brt.anchoredPosition = new Vector2(startX + c * spacingX, yPos);
            brt.sizeDelta = new Vector2(width, height);
            Image bImg = borderObj.AddComponent<Image>();
            bImg.sprite = panelSprite; bImg.type = Image.Type.Sliced; bImg.color = ColBorder;

            GameObject innerObj = new GameObject("Inner");
            innerObj.transform.SetParent(borderObj.transform, false);
            RectTransform irt = innerObj.AddComponent<RectTransform>();
            irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
            irt.offsetMin = new Vector2(3.5f, 3.5f); irt.offsetMax = new Vector2(-3.5f, -3.5f);
            Image iImg = innerObj.AddComponent<Image>();
            iImg.sprite = panelSprite; iImg.type = Image.Type.Sliced; iImg.color = ColSurface;

            int rCap = rowIdx, cCap = c;
            AttachCleanButton(innerObj, () => { kbRow = rCap; kbCol = cCap; RefreshNameKeyboardHighlight(); PressCurrentKeyboardKey(); }, 0.06f);

            TextMeshProUGUI txt = CreateShadowedText(innerObj.transform, "Lbl", $"<b>{k}</b>",
                Vector2.zero, new Vector2(width - 10f, height - 10f), k.Length > 1 ? 26f : 48f, TextAlignmentOptions.Center, ColTextMain);

            keyBorderImgs.Add(bImg); keyInnerImgs.Add(iImg); keyLabelTxts.Add(txt); keyRects.Add(brt);
        }
    }

    private int GetFlatKeyIndex(int row, int col) => row == 0 ? col : (row == 1 ? 11 + col : 22 + col);
    private int GetRowLength(int row) => row == 0 ? row1Keys.Length : (row == 1 ? row2Keys.Length : row3Keys.Length);
    private string GetKeyString(int row, int col) => row == 0 ? row1Keys[col] : (row == 1 ? row2Keys[col] : row3Keys[col]);

    private void RefreshNameKeyboardHighlight()
    {
        if (yourNameValueText != null)
            yourNameValueText.text = $"<b>NOME:</b>   <color=#60A5FA><b>{playerName}_</b></color>";
        int selFlat = GetFlatKeyIndex(kbRow, kbCol);
        for (int i = 0; i < keyBorderImgs.Count; i++)
        {
            bool isSel = (i == selFlat);
            bool isEndKey = (i == keyBorderImgs.Count - 1);
            if (isSel)
            {
                keyBorderImgs[i].color = ColBorderActive;
                keyInnerImgs[i].color = ColAccent;
                keyLabelTxts[i].color = ColTextMain;
                keyRects[i].localScale = Vector3.one * 1.10f;
            }
            else if (isEndKey)
            {
                keyBorderImgs[i].color = new Color(0.20f, 0.72f, 0.52f, 0.90f);
                keyInnerImgs[i].color = ColEmerald;
                keyLabelTxts[i].color = ColTextMain;
                keyRects[i].localScale = Vector3.one;
            }
            else
            {
                keyBorderImgs[i].color = ColBorder;
                keyInnerImgs[i].color = ColSurface;
                keyLabelTxts[i].color = ColTextMain;
                keyRects[i].localScale = Vector3.one;
            }
        }
    }

    private void PressCurrentKeyboardKey()
    {
        string k = GetKeyString(kbRow, kbCol);
        if (k == "END")
        {
            if (string.IsNullOrWhiteSpace(playerName)) playerName = "EXPLORADOR";
            selectedPhaseIndex = 0;
            SetAppState(CosmicAppState.PhaseSelectScreen);
            return;
        }
        else if (k == "APAGAR") { if (playerName.Length > 0) playerName = playerName.Substring(0, playerName.Length - 1); }
        else if (k == "ESPACO") { if (playerName.Length < 15) playerName += " "; }
        else { if (playerName.Length < 15) playerName += k; }
        RefreshNameKeyboardHighlight();
    }

    // =========================================================================
    // TELA 3: SELEÇÃO DOS 3 CENÁRIOS INVESTIGATIVOS (SEM BOTÃO PRÓXIMA!)
    // Troca fluida por Abas Superiores, Setas ◄ / ►, LB/RB ou Deslizar (Swipe)
    // =========================================================================
    private void BuildPhaseSelectScreen(Transform parent)
    {
        phaseSelectScreenRoot = CreateFullScreenLayer(parent, "Tela3_Selecao_3Cenarios");

        GameObject bg = new GameObject("Bg_SpaceOpaque");
        bg.transform.SetParent(phaseSelectScreenRoot.transform, false);
        StretchFull(bg.AddComponent<RectTransform>());
        bg.AddComponent<Image>().color = ColSpaceBg;

        // 3 Abas Superiores Padronizadas (acesso direto aos 3 Cenários Investigativos)
        phaseTabBgs.Clear();
        phaseTabBorders.Clear();
        phaseTabRects.Clear();
        string[] tabTitles = {
            "01  ·  SOL–TERRA–LUA & CLIMA",
            "02  ·  SISTEMA SOLAR (NSSDC)",
            "03  ·  PERTURBAÇÕES EXTERNAS"
        };
        for (int i = 0; i < TotalScenarios; i++)
        {
            float tx = -560f + i * 560f;
            GameObject tab = CreateCleanCard(phaseSelectScreenRoot.transform, $"ScenarioTab_{i}",
                new Vector2(tx, 444f), new Vector2(536f, 58f),
                ColSurface, ColBorder);
            phaseTabBgs.Add(tab.GetComponent<Image>());
            phaseTabBorders.Add(tab.transform.parent.GetComponent<Image>());
            phaseTabRects.Add(tab.transform.parent.GetComponent<RectTransform>());
            int cap = i;
            AttachCleanButton(tab, () => { selectedPhaseIndex = cap; RefreshPhaseSelectScreen(); }, 0.10f);
            CreateShadowedText(tab.transform, "Lbl", $"<b>{tabTitles[i]}</b>", Vector2.zero, new Vector2(510f, 48f), 21.5f, TextAlignmentOptions.Center, ColTextMain);
        }

        // Card Principal Padronizado (margens seguras sem cortes em celulares ultrawide!)
        GameObject mainCard = CreateCleanCard(phaseSelectScreenRoot.transform, "Card_Cenario_Principal",
            new Vector2(0f, -34f), new Vector2(1680f, 816f),
            ColSurface, ColBorder);
        mainCard.GetComponent<Image>().raycastTarget = false;
        mainCard.transform.parent.GetComponent<Image>().raycastTarget = false;

        phaseTopNumberText = CreateShadowedText(mainCard.transform, "Topo_Cenario",
            "", new Vector2(0f, 366f), new Vector2(1200f, 34f), 20.5f, TextAlignmentOptions.Center, ColBorderActive);

        phaseMainTitleText = CreateShadowedText(mainCard.transform, "Titulo_Cenario",
            "", new Vector2(0f, 324f), new Vector2(1580f, 56f), 38f, TextAlignmentOptions.Center, ColTextMain);

        // Moldura da Arte à Esquerda
        GameObject artFrame = CreateCleanCard(mainCard.transform, "Moldura_Arte_Frame",
            new Vector2(-440f, 30f), new Vector2(680f, 444f),
            ColSpaceBg, ColBorder);
        artFrame.GetComponent<Image>().raycastTarget = false;
        artFrame.transform.parent.GetComponent<Image>().raycastTarget = false;

        GameObject artBox = new GameObject("Moldura_Arte");
        artBox.transform.SetParent(artFrame.transform, false);
        RectTransform artRt = artBox.AddComponent<RectTransform>();
        artRt.anchorMin = Vector2.zero; artRt.anchorMax = Vector2.one;
        artRt.offsetMin = new Vector2(4f, 4f); artRt.offsetMax = new Vector2(-4f, -4f);
        phaseArtworkImage = artBox.AddComponent<Image>();
        phaseArtworkImage.sprite = scenarioArtworkSprites[0];
        phaseArtworkImage.raycastTarget = false;

        // 3 Blocos Teóricos à Direita (Padronizados e Limpos)
        phaseModelText = CreateTopicBlock(mainCard.transform, iconTargetSprite, new Vector2(368f, 178f), 138f);
        phaseExperimentsText = CreateTopicBlock(mainCard.transform, iconFlaskSprite, new Vector2(368f, 30f), 138f);
        phaseLimitsText = CreateTopicBlock(mainCard.transform, iconBulbSprite, new Vector2(368f, -118f), 138f);

        // BOTÃO CENTRAL ÚNICO: ▶ INICIAR CENÁRIO (Sem PRÓXIMA / Sem ANTERIOR!)
        GameObject startOuter = new GameObject("Botao_Iniciar_Cenario");
        startOuter.transform.SetParent(mainCard.transform, false);
        phaseStartBtnRect = startOuter.AddComponent<RectTransform>();
        phaseStartBtnRect.anchoredPosition = new Vector2(-115f, -296f);
        phaseStartBtnRect.sizeDelta = new Vector2(480f, 96f);
        Image sOutImg = startOuter.AddComponent<Image>();
        sOutImg.sprite = pillSprite; sOutImg.type = Image.Type.Sliced; sOutImg.color = ColBorderActive;

        GameObject startInner = new GameObject("StartInner");
        startInner.transform.SetParent(startOuter.transform, false);
        RectTransform siRt = startInner.AddComponent<RectTransform>();
        siRt.anchorMin = Vector2.zero; siRt.anchorMax = Vector2.one;
        siRt.offsetMin = new Vector2(4f, 4f); siRt.offsetMax = new Vector2(-4f, -4f);
        Image siImg = startInner.AddComponent<Image>();
        siImg.sprite = pillSprite; siImg.type = Image.Type.Sliced; siImg.color = ColAccent;
        AttachCleanButton(startInner, EnterSelectedScenario);
        AttachCleanButton(startOuter, EnterSelectedScenario);

        GameObject playTri = new GameObject("PlayTriangle");
        playTri.transform.SetParent(startInner.transform, false);
        RectTransform ptRt = playTri.AddComponent<RectTransform>();
        ptRt.anchoredPosition = new Vector2(-156f, 0f);
        ptRt.sizeDelta = new Vector2(36f, 36f);
        Image ptImg = playTri.AddComponent<Image>();
        ptImg.sprite = playTriangleSprite; ptImg.color = ColTextMain; ptImg.raycastTarget = false;

        CreateShadowedText(startInner.transform, "IniciarLbl", "<b>INICIAR CENÁRIO</b>",
            new Vector2(24f, 0f), new Vector2(350f, 72f), 31f, TextAlignmentOptions.Center, ColTextMain);

        // Botão Secundário Destacado: [Y] QUIZ CIENTÍFICO (acessível no Controle pelo Botão Y ou X!)
        GameObject quizCard = CreateCleanCard(mainCard.transform, "Botao_Quiz_Cientifico",
            new Vector2(345f, -296f), new Vector2(360f, 92f),
            ColSurfaceElev, ColBorderActive);
        phaseQuizBtnRect = quizCard.transform.parent.GetComponent<RectTransform>();
        AttachCleanButton(quizCard, StartFinalQuizFlow);
        CreateShadowedText(quizCard.transform, "QuizLbl", "<b>[Y] QUIZ CIENTÍFICO</b>\n<size=68%><color=#60A5FA>4 Questões · Ranking</color></size>",
            Vector2.zero, new Vector2(334f, 74f), 22.5f, TextAlignmentOptions.Center, ColTextMain);

        CreateShadowedText(mainCard.transform, "Dica_Controle_Cenario",
            "<color=#60A5FA><b>[◄/► · Abas]</b></color> Trocar Cenário   ·   " +
            "<color=#F1F5F9><b>[A]</b></color> Iniciar   ·   " +
            "<color=#34D399><b>[Y]</b></color> Abrir Quiz   ·   " +
            "<color=#94A3B8><b>[B]</b></color> Alterar Nome",
            new Vector2(0f, -372f), new Vector2(1540f, 38f), 20.5f, TextAlignmentOptions.Center, ColTextMuted);
    }

    private TextMeshProUGUI CreateTopicBlock(Transform parent, Sprite iconSprite, Vector2 centerPos, float rowHeight)
    {
        GameObject box = CreateCleanCard(parent, "TopicCard", centerPos, new Vector2(830f, rowHeight),
            ColSurfaceElev, new Color(0.173f, 0.302f, 0.459f, 0.55f));
        box.GetComponent<Image>().raycastTarget = false;
        box.transform.parent.GetComponent<Image>().raycastTarget = false;

        GameObject iconObj = new GameObject("Icon");
        iconObj.transform.SetParent(box.transform, false);
        RectTransform iRt = iconObj.AddComponent<RectTransform>();
        iRt.anchoredPosition = new Vector2(-362f, 0f); iRt.sizeDelta = new Vector2(56f, 56f);
        Image img = iconObj.AddComponent<Image>();
        img.sprite = iconSprite; img.color = ColBorderActive; img.raycastTarget = false;

        return CreateShadowedText(box.transform, "TopicText", "", new Vector2(34f, 0f), new Vector2(710f, rowHeight - 14f), 22f, TextAlignmentOptions.Left, ColTextMain);
    }

    private void RefreshPhaseSelectScreen()
    {
        if (phaseTopNumberText != null)
            phaseTopNumberText.text = $"<b>CENÁRIO INVESTIGATIVO 0{selectedPhaseIndex + 1} DE {TotalScenarios}  ·  INTEGRADOR VELOCITY VERLET</b>";

        if (phaseArtworkImage != null && selectedPhaseIndex >= 0 && selectedPhaseIndex < scenarioArtworkSprites.Length)
            phaseArtworkImage.sprite = scenarioArtworkSprites[selectedPhaseIndex];

        for (int i = 0; i < phaseTabBgs.Count; i++)
        {
            bool active = (i == selectedPhaseIndex);
            phaseTabBgs[i].color = active ? ColAccent : ColSurface;
            phaseTabBorders[i].color = active ? ColBorderActive : ColBorder;
            phaseTabRects[i].localScale = active ? Vector3.one * 1.03f : Vector3.one;
        }

        if (selectedPhaseIndex == 0)
        {
            phaseMainTitleText.text = "<b>SISTEMA SOL–TERRA–LUA  ·  PERIÉLIO, AFÉLIO & CLIMA</b>";
            phaseModelText.text =
                "<color=#60A5FA><b>MODELO FÍSICO (3 CORPOS ESTÁVEL + CLIMA):</b></color>\n" +
                "Sol–Terra–Lua com órbita lunar estável na Esfera de Hill, marcadores 3D de Periélio/Afélio, Zona Habitável e Terra Blue Marble reativa.";
            phaseExperimentsText.text =
                "<color=#60A5FA><b>EXPERIMENTOS CONTROLADOS:</b></color>\n" +
                "Altere velocidade (v), distância (d), G e Clima/Estufa para ver como a órbita alongada muda Periélio, Afélio, temperatura e qualidade de vida!";
            phaseLimitsText.text =
                "<color=#F59E0B><b>CLÁSSICA × RELATIVIDADE GERAL:</b></color>\n" +
                "Responde atração Fg, Kepler, Esfera de Hill, Periélio/Afélio e balanço térmico. Dilatação temporal (GPS) e curvatura real exigem Relatividade Geral.";
        }
        else if (selectedPhaseIndex == 1)
        {
            phaseMainTitleText.text = "<b>SISTEMA SOLAR COMPLETO — 8 PLANETAS (NSSDC)</b>";
            phaseModelText.text =
                "<color=#60A5FA><b>MODELO FÍSICO (3 CLASSES COMPOSICIONAIS):</b></color>\n" +
                "Sol + 4 Rochosos (Mercúrio–Marte), <b>2 Gigantes Gasosos (Júpiter, Saturno)</b> e <b>2 Gigantes de Gelo (Urano, Netuno)</b> com dados reais.";
            phaseExperimentsText.text =
                "<color=#60A5FA><b>EXPERIMENTOS CONTROLADOS:</b></color>\n" +
                "Teste gatilhos de massa por planeta (caos orbital, matéria degenerada, Anã Marrom em 13 M_J e Anã Vermelha em 80 M_J), constante G e Clima.";
            phaseLimitsText.text =
                "<color=#F59E0B><b>CLÁSSICA × RELATIVIDADE GERAL:</b></color>\n" +
                "Responde órbitas dos 8 planetas e perturbações de Júpiter/Saturno. NÃO explica a precessão anômala do periélio de Mercúrio (43\"/século).";
        }
        else
        {
            phaseMainTitleText.text = "<b>PERTURBAÇÕES EXTERNAS & CAMPO INTENSO</b>";
            phaseModelText.text =
                "<color=#60A5FA><b>MODELO FÍSICO (APROXIMAÇÃO NEWTONIANA):</b></color>\n" +
                "Sistema Solar Completo + cinturão de asteroides sujeito a asteroides cruzados e a um corpo de elevada massa (poço gravitacional intenso).";
            phaseExperimentsText.text =
                "<color=#60A5FA><b>EXPERIMENTOS CONTROLADOS:</b></color>\n" +
                "Lance asteroides ou um corpo de elevada massa, altere a Constante G e observe setas Fg, deflexões, capturas e escapes.";
            phaseLimitsText.text =
                "<color=#F59E0B><b>CLÁSSICA × RELATIVIDADE GERAL:</b></color>\n" +
                "O corpo massivo é representação clássica simplificada: horizonte de eventos real, curvatura do espaço-tempo e lentes exigem Relatividade Geral.";
        }
    }

    private void ChangeSelectedScenario(int delta)
    {
        selectedPhaseIndex = (selectedPhaseIndex + delta + TotalScenarios) % TotalScenarios;
        RefreshPhaseSelectScreen();
    }

    private void EnterSelectedScenario()
    {
        CosmicScenarioPreset targetPreset = selectedPhaseIndex == 0
            ? CosmicScenarioPreset.Scenario1_SunEarthMoon
            : (selectedPhaseIndex == 1
                ? CosmicScenarioPreset.Scenario2_InnerSolarSystem
                : CosmicScenarioPreset.Scenario3_ExternalPerturbations);

        SetTheoryModalOpen(false);
        SetAppState(CosmicAppState.ActiveSimulation);

        try
        {
            if (CosmicNBodySimulator.Instance != null)
            {
                CosmicNBodySimulator.Instance.SetSimulationVisibility(true);
                CosmicNBodySimulator.Instance.LoadScenario(targetPreset);
            }
            RefreshSimulationHUD();
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[COSMOS VR] Erro ao iniciar cenário {targetPreset}: {ex}");
        }
    }

    // =========================================================================
    // TELA 4: HUD ULTRA-LIMPO E PADRONIZADO (75%+ DE ESPAÇO 3D LIVRE!)
    // =========================================================================
    private void BuildActiveSimulationHUD(Transform parent)
    {
        simulationHudRoot = CreateFullScreenLayer(parent, "Tela4_HUD_Simulacao_Limpo");
        simTopPillFallbacks.Clear();

        // 1. BARRA SUPERIOR PADRONIZADA (margem segura sem cortes em telas ultrawide!)
        GameObject topBar = CreateCleanCard(simulationHudRoot.transform, "Barra_Superior",
            new Vector2(0f, 486f), new Vector2(1872f, 56f),
            ColSurfaceGlass, ColBorder);
        topBar.GetComponent<Image>().raycastTarget = false;
        topBar.transform.parent.GetComponent<Image>().raycastTarget = false;

        simTopHeaderText = CreateShadowedText(topBar.transform, "TopHeader", "",
            new Vector2(-625f, 0f), new Vector2(586f, 42f), 18.5f, TextAlignmentOptions.Left, ColTextMain);

        // 9 Pílulas Uniformes na Barra Superior (incluindo [Z] Zoom Texto para leitura em VR!)
        simCameraBtnText = CreateTopBarPill(topBar.transform, "BtnCam", new Vector2(-248f, 0f), 146f,
            "[▲] Visão", out _, () => CosmicNBodySimulator.Instance?.CycleCameraMode());

        simForceBtnText = CreateTopBarPill(topBar.transform, "BtnForce", new Vector2(-104f, 0f), 130f,
            "[F] Forças", out simForceBtnBg, () => CosmicNBodySimulator.Instance?.ToggleVectorsVisibility());

        simHabZoneBtnText = CreateTopBarPill(topBar.transform, "BtnHZ", new Vector2(30f, 0f), 126f,
            "[H] Z.Hab", out simHabZoneBtnBg, () => CosmicNBodySimulator.Instance?.ToggleHabitableZone());

        simGravityBtnText = CreateTopBarPill(topBar.transform, "BtnGrav", new Vector2(160f, 0f), 122f,
            "[G] 1,00x", out simGravityBtnBg, () => CosmicNBodySimulator.Instance?.CycleGravityConstant(1));

        simMomentumBtnText = CreateTopBarPill(topBar.transform, "BtnMom", new Vector2(284f, 0f), 114f,
            "[M] p=mv", out simMomentumBtnBg, () => CosmicNBodySimulator.Instance?.ToggleMomentumConservationMode());

        simZoomBtnText = CreateTopBarPill(topBar.transform, "BtnZoom", new Vector2(404f, 0f), 114f,
            "[L3] Zoom", out simZoomBtnBg, CycleReadingZoom);

        simTheoryBtnText = CreateTopBarPill(topBar.transform, "BtnTheory", new Vector2(526f, 0f), 118f,
            "[▼] Teoria", out simTheoryBtnBg, ToggleTheoryModal);

        simPauseBtnText = CreateTopBarPill(topBar.transform, "BtnPause", new Vector2(644f, 0f), 106f,
            "[RT] Pausa", out simPauseBtnBg, () => CosmicNBodySimulator.Instance?.TogglePause());

        CreateTopBarPill(topBar.transform, "BtnReset", new Vector2(814f, 0f), 220f,
            "[LT] VOLTAR TUDO", out _, () => { CosmicNBodySimulator.Instance?.HandleScenarioButtonY_Reset(); MobileVRRig.Instance?.RecenterHeading(); }, ColAmberBorder);

        // 2. CARD COMPACTO DE TELEMETRIA NO CANTO SUPERIOR DIREITO (CLIMA + PERIÉLIO/AFÉLIO + ZONA HABITÁVEL!)
        GameObject teleCard = CreateCleanCard(simulationHudRoot.transform, "Card_Telemetria",
            new Vector2(636f, 374f), new Vector2(600f, 152f),
            ColSurfaceGlass, ColBorder);
        simTelemetryCardRect = teleCard.transform.parent.GetComponent<RectTransform>();
        simTelemetryCardRect.pivot = new Vector2(1f, 1f);
        simTelemetryCardRect.anchoredPosition = new Vector2(936f, 448f);
        teleCard.GetComponent<Image>().raycastTarget = false;
        teleCard.transform.parent.GetComponent<Image>().raycastTarget = false;

        simTelemetryText = CreateShadowedText(teleCard.transform, "TeleTxt", "",
            Vector2.zero, new Vector2(572f, 138f), 16.5f, TextAlignmentOptions.Left, ColTextMain);

        // 3. PÍLULA SUTIL DE INSPEÇÃO AO OLHAR (OCULTA QUANDO VAZIA!)
        GameObject gazePill = CreateCleanCard(simulationHudRoot.transform, "Pilula_Inspecao",
            new Vector2(0f, -258f), new Vector2(880f, 38f),
            ColSurfaceGlass, ColBorder);
        simGazePillRoot = gazePill.transform.parent.gameObject;
        gazePill.GetComponent<Image>().raycastTarget = false;
        gazePill.transform.parent.GetComponent<Image>().raycastTarget = false;
        simGazeTargetText = CreateShadowedText(gazePill.transform, "GazeTxt", "",
            Vector2.zero, new Vector2(850f, 32f), 18f, TextAlignmentOptions.Center, ColTextMain);
        simGazePillRoot.SetActive(false);

        // 4. FAIXA TEÓRICA INFERIOR (AMPLIÁVEL VIA ZOOM DE LEITURA!)
        GameObject theoryStrip = CreateCleanCard(simulationHudRoot.transform, "Faixa_Teoria_Ativa",
            new Vector2(0f, -334f), new Vector2(1872f, 88f),
            ColSurfaceGlass, ColBorder);
        simTheoryStripRect = theoryStrip.transform.parent.GetComponent<RectTransform>();
        simTheoryStripRect.pivot = new Vector2(0.5f, 0f);
        simTheoryStripRect.anchoredPosition = new Vector2(0f, -378f);
        theoryStrip.GetComponent<Image>().raycastTarget = false;
        theoryStrip.transform.parent.GetComponent<Image>().raycastTarget = false;

        simInfoHeadlineText = CreateShadowedText(theoryStrip.transform, "InfoHead", "",
            new Vector2(0f, 20f), new Vector2(1820f, 32f), 21.5f, TextAlignmentOptions.Left, ColBorderActive);
        simInfoBodyText = CreateShadowedText(theoryStrip.transform, "InfoBody", "",
            new Vector2(0f, -18f), new Vector2(1820f, 44f), 19f, TextAlignmentOptions.Left, ColTextMain);

        // 5. DOCK INFERIOR COM 6 CARDS UNIFORMES (INCLUINDO BOTÃO FIXO "VOLTAR TUDO" NOS 3 CENÁRIOS!)
        dockCardBackgrounds.Clear();
        dockCardRects.Clear();
        dockCardActionTexts.Clear();
        string[] badges = { "Y", "A", "X", "LB/RB", "LT", "B" };
        string[] subtitles = { "VARIÁVEL", "AUMENTAR (SEGURE)", "DIMINUIR (SEGURE)", "TEMPO", "VOLTAR TUDO (LT/START)", "CENÁRIOS" };
        float[] cardX = { -785f, -471f, -157f, 157f, 471f, 785f };

        for (int i = 0; i < 6; i++)
        {
            Color cardBorder = i == 4 ? ColAmberBorder : ColBorder;
            GameObject card = CreateCleanCard(simulationHudRoot.transform, $"DockBtn_{i}",
                new Vector2(cardX[i], -442f), new Vector2(300f, 102f),
                ColSurfaceGlass, cardBorder);
            dockCardBackgrounds.Add(card.GetComponent<Image>());
            dockCardRects.Add(card.transform.parent.GetComponent<RectTransform>());

            int cap = i;
            AttachCleanButton(card, () => ExecuteDockCardClick(cap), 0.14f);

            GameObject badgeObj = CreateCleanCard(card.transform, "KeyBadge",
                new Vector2(-106f, 0f), new Vector2(64f, 48f),
                ColAccentSoft, i == 4 ? ColAmberBorder : ColBorderActive);
            badgeObj.GetComponent<Image>().raycastTarget = false;
            badgeObj.transform.parent.GetComponent<Image>().raycastTarget = false;
            CreateShadowedText(badgeObj.transform, "KeyTxt", $"<b>{badges[i]}</b>",
                Vector2.zero, new Vector2(58f, 40f), badges[i].Length > 2 ? 15f : 24f, TextAlignmentOptions.Center, ColTextMain);

            CreateShadowedText(card.transform, "SubLbl", $"<b>{subtitles[i]}</b>",
                new Vector2(36f, 24f), new Vector2(204f, 24f), 13.8f, TextAlignmentOptions.Left, i == 4 ? ColAmberBorder : ColTextMuted);

            TextMeshProUGUI actTxt = CreateShadowedText(card.transform, "ActTxt", "",
                new Vector2(36f, -12f), new Vector2(204f, 52f), 18.2f, TextAlignmentOptions.Left, ColTextMain);
            dockCardActionTexts.Add(actTxt);
        }

        // 6. MODAL RECOLHÍVEL [T] TEORIA & LIMITES (INICIA FECHADO!)
        BuildTheoryAndLimitsModal(simulationHudRoot.transform);
    }

    private void BuildTheoryAndLimitsModal(Transform parent)
    {
        theoryModalRoot = CreateFullScreenLayer(parent, "Modal_Teoria_Limites");

        GameObject backdrop = new GameObject("ModalBackdrop");
        backdrop.transform.SetParent(theoryModalRoot.transform, false);
        StretchFull(backdrop.AddComponent<RectTransform>());
        backdrop.AddComponent<Image>().color = new Color(0.012f, 0.024f, 0.055f, 0.84f);
        AttachCleanButton(backdrop, () => SetTheoryModalOpen(false), 0.12f);

        // Card principal em layout 2 colunas limpo, espaçado e com ZOOM DE LEITURA!
        GameObject modalCard = CreateCleanCard(theoryModalRoot.transform, "ModalCard",
            new Vector2(0f, 10f), new Vector2(1540f, 780f),
            ColSurface, ColBorderActive);
        theoryModalCardRect = modalCard.transform.parent.GetComponent<RectTransform>();

        CreateShadowedText(modalCard.transform, "ModalTitle",
            "<b>FUNDAMENTAÇÃO TEÓRICA  ·  CLÁSSICA × RELATIVIDADE GERAL</b>",
            new Vector2(-230f, 344f), new Vector2(980f, 44f), 26f, TextAlignmentOptions.Left, ColTextMain);

        // Botão Zoom de Leitura direto no topo do Modal!
        GameObject zoomBtn = CreateCleanCard(modalCard.transform, "BtnZoomModal",
            new Vector2(416f, 344f), new Vector2(236f, 44f),
            ColSurfaceElev, ColBorderActive);
        AttachCleanButton(zoomBtn, CycleReadingZoom, 0.12f);
        theoryModalZoomBtnText = CreateShadowedText(zoomBtn.transform, "ZoomLbl", "<b>[A+/X-] Zoom: 100%</b>",
            Vector2.zero, new Vector2(226f, 36f), 17.5f, TextAlignmentOptions.Center, ColTextMain);

        GameObject closeBtn = CreateCleanCard(modalCard.transform, "BtnCloseModal",
            new Vector2(648f, 344f), new Vector2(190f, 44f),
            ColAccent, ColBorderActive);
        AttachCleanButton(closeBtn, () => SetTheoryModalOpen(false), 0.12f);
        CreateShadowedText(closeBtn.transform, "CloseLbl", "<b>X Fechar [▼ / B]</b>",
            Vector2.zero, new Vector2(180f, 36f), 18f, TextAlignmentOptions.Center, ColTextMain);

        // COLUNA ESQUERDA: Leis & Equações Nomeadas do Modelo Simulado (sem poluição de fórmulas cruas!)
        GameObject boxLeft = CreateCleanCard(modalCard.transform, "BoxModelLeft",
            new Vector2(-374f, 52f), new Vector2(728f, 504f),
            ColSurfaceElev, ColBorder);
        boxLeft.GetComponent<Image>().raycastTarget = false;
        boxLeft.transform.parent.GetComponent<Image>().raycastTarget = false;
        theoryModelSummaryText = CreateShadowedText(boxLeft.transform, "ModelTxt", "",
            Vector2.zero, new Vector2(676f, 464f), 20.5f, TextAlignmentOptions.TopLeft, ColTextMain);

        // COLUNA DIREITA: Fronteira Científica — Mecânica Clássica × Relatividade Geral
        GameObject boxRight = CreateCleanCard(modalCard.transform, "BoxClassicalVsGR",
            new Vector2(374f, 52f), new Vector2(728f, 504f),
            new Color(0.062f, 0.092f, 0.165f, 1.0f), ColAmberBorder);
        boxRight.GetComponent<Image>().raycastTarget = false;
        boxRight.transform.parent.GetComponent<Image>().raycastTarget = false;
        theoryClassicalVsGrText = CreateShadowedText(boxRight.transform, "GRTxt", "",
            Vector2.zero, new Vector2(676f, 464f), 20.5f, TextAlignmentOptions.TopLeft, ColTextMain);

        // FAIXA INFERIOR: Conservação Numérica + Mapa Completo do Controle de Videogame!
        GameObject boxCons = CreateCleanCard(modalCard.transform, "BoxConservation",
            new Vector2(0f, -292f), new Vector2(1476f, 148f),
            ColSpaceBg, ColBorder);
        boxCons.GetComponent<Image>().raycastTarget = false;
        boxCons.transform.parent.GetComponent<Image>().raycastTarget = false;
        theoryConservationText = CreateShadowedText(boxCons.transform, "ConsTxt", "",
            Vector2.zero, new Vector2(1428f, 128f), 18.5f, TextAlignmentOptions.Left, ColTextMain);

        theoryModalRoot.SetActive(false);
    }

    public void ToggleTheoryModal() => SetTheoryModalOpen(!IsTheoryModalOpen);

    public void SetTheoryModalOpen(bool open)
    {
        if (theoryModalRoot != null) theoryModalRoot.SetActive(open);
        if (open)
        {
            theoryModalZoom = hudReadZoomLevel == 0 ? 1.0f : (hudReadZoomLevel == 1 ? 1.32f : 1.60f);
            theoryModalPan = Vector2.zero;
            theoryFocusCol = 0;
            ApplyTheoryModalTransform();
            RefreshTheoryModalContent();
        }
    }

    /// <summary>
    /// Zoom de Leitura para VR: amplia os textos informativos do HUD (Telemetria + Barra Teórica)
    /// e do Modal de Teoria para leitura confortável dentro dos óculos VR!
    /// </summary>
    public void CycleReadingZoom()
    {
        hudReadZoomLevel = (hudReadZoomLevel + 1) % 3;
        ApplyHudReadingZoom();
        if (IsTheoryModalOpen)
        {
            theoryModalZoom = hudReadZoomLevel == 0 ? 1.0f : (hudReadZoomLevel == 1 ? 1.35f : 1.68f);
            theoryModalPan = Vector2.zero;
            ApplyTheoryModalTransform();
        }
    }

    public void AdjustTheoryModalZoom(float delta)
    {
        theoryModalZoom = Mathf.Clamp(theoryModalZoom + delta, 1.0f, 2.0f);
        if (theoryModalZoom <= 1.02f) { theoryModalPan = Vector2.zero; theoryFocusCol = 0; }
        ApplyTheoryModalTransform();
    }

    public void StepTheoryFocusColumn(int dir)
    {
        theoryFocusCol = Mathf.Clamp(theoryFocusCol + dir, -1, 1);
        if (theoryFocusCol == -1) { theoryModalZoom = Mathf.Max(theoryModalZoom, 1.48f); theoryModalPan = new Vector2(360f, -35f); }
        else if (theoryFocusCol == 1) { theoryModalZoom = Mathf.Max(theoryModalZoom, 1.48f); theoryModalPan = new Vector2(-360f, -35f); }
        else { theoryModalZoom = 1.0f; theoryModalPan = Vector2.zero; }
        ApplyTheoryModalTransform();
    }

    public void PanTheoryModal(Vector2 delta)
    {
        if (theoryModalZoom <= 1.02f) return;
        theoryModalPan.x = Mathf.Clamp(theoryModalPan.x - delta.x * 520f, -560f, 560f);
        theoryModalPan.y = Mathf.Clamp(theoryModalPan.y - delta.y * 420f, -340f, 340f);
        ApplyTheoryModalTransform();
    }

    private void ApplyTheoryModalTransform()
    {
        if (theoryModalCardRect != null)
        {
            theoryModalCardRect.localScale = Vector3.one * theoryModalZoom;
            theoryModalCardRect.anchoredPosition = new Vector2(theoryModalPan.x, 10f + theoryModalPan.y);
        }
        if (theoryModalZoomBtnText != null)
            theoryModalZoomBtnText.text = $"<b>[A+/X-] Zoom: {Mathf.RoundToInt(theoryModalZoom * 100f)}%</b>";
    }

    private void ApplyHudReadingZoom()
    {
        float teleScale = hudReadZoomLevel == 0 ? 1.0f : (hudReadZoomLevel == 1 ? 1.32f : 1.62f);
        if (simTelemetryCardRect != null) simTelemetryCardRect.localScale = Vector3.one * teleScale;

        // Na barra inferior, aumenta a altura/fonte para ficar super grande sem ultrapassar a largura 1920!
        if (simTheoryStripRect != null)
        {
            float stripH = hudReadZoomLevel == 0 ? 88f : (hudReadZoomLevel == 1 ? 128f : 168f);
            simTheoryStripRect.sizeDelta = new Vector2(1872f, stripH);
            if (simInfoHeadlineText != null)
            {
                simInfoHeadlineText.fontSize = hudReadZoomLevel == 0 ? 21.5f : (hudReadZoomLevel == 1 ? 27.5f : 33f);
                simInfoHeadlineText.rectTransform.anchoredPosition = new Vector2(0f, stripH * 0.26f);
                simInfoHeadlineText.rectTransform.sizeDelta = new Vector2(1816f, stripH * 0.36f);
            }
            if (simInfoBodyText != null)
            {
                simInfoBodyText.fontSize = hudReadZoomLevel == 0 ? 19f : (hudReadZoomLevel == 1 ? 25f : 30f);
                simInfoBodyText.rectTransform.anchoredPosition = new Vector2(0f, -stripH * 0.19f);
                simInfoBodyText.rectTransform.sizeDelta = new Vector2(1816f, stripH * 0.56f);
            }
        }
    }

    private void RefreshTheoryModalContent()
    {
        CosmicNBodySimulator sim = CosmicNBodySimulator.Instance;
        if (sim == null) return;
        if (theoryModelSummaryText != null) theoryModelSummaryText.text = sim.activeTheorySummary;
        if (theoryClassicalVsGrText != null) theoryClassicalVsGrText.text = sim.activeClassicalVsRelativityText;
        if (theoryConservationText != null)
        {
            string driftCol = sim.relativeEnergyDriftPct < 0.5 ? "#34D399" : (sim.relativeEnergyDriftPct < 3.0 ? "#60A5FA" : "#F59E0B");
            theoryConservationText.text =
                $"<color=#60A5FA><b>DIAGNÓSTICO VIVO:</b></color>  <b>Velocity Verlet</b>  ·  Deriva Energia: <color={driftCol}><b>{sim.relativeEnergyDriftPct:F3}%</b></color>  ·  Perturbados: <b>{sim.perturbedCount}</b>  ·  Escapes: <b>{sim.escapedCount}</b>  ·  Colisões: <b>{sim.collisionsCount}</b>\n\n" +
                $"<color=#F59E0B><b>ZOOM & CONTROLE:</b></color>  Aqui: <b>[A / X]</b> Zoom +/-  ·  <b>[◄ / ►]</b> Focar Coluna  ·  <b>[Analógico]</b> Mover  ·  <b>[▼ / B]</b> Fechar\n" +
                $"Na Simulação: <b>[▲]</b> Visão  ·  <b>[L3 / Z]</b> Zoom Texto  ·  <b>[◄ / ►]</b> Planeta  ·  <b>[Y]</b> Variável  ·  <b>[A / X]</b> +/-  ·  <b>[LT / Start]</b> Voltar Tudo  ·  <b>[RT]</b> Pausa";
        }
    }

    private TextMeshProUGUI CreateTopBarPill(Transform parent, string name, Vector2 pos, float width, string label, out Image bgImage, UnityEngine.Events.UnityAction onClick, Color? customBorder = null)
    {
        GameObject pill = CreateCleanCard(parent, name, pos, new Vector2(width, 40f), ColSurfaceElev, customBorder ?? ColBorder);
        bgImage = pill.GetComponent<Image>();
        AttachCleanButton(pill, onClick, 0.16f);
        RectTransform outerRt = pill.transform.parent.GetComponent<RectTransform>();
        if (outerRt != null && onClick != null)
            simTopPillFallbacks.Add((outerRt, () => onClick.Invoke()));
        return CreateShadowedText(pill.transform, "Lbl", $"<b>{label}</b>", Vector2.zero, new Vector2(width - 8f, 34f), 15.2f, TextAlignmentOptions.Center, ColTextMain);
    }

    private void ExecuteDockCardClick(int index)
    {
        CosmicNBodySimulator sim = CosmicNBodySimulator.Instance;
        if (sim == null) return;
        FlashButtonCard(index);
        if (index == 0) sim.HandleScenarioButtonY_CycleMode(1);
        else if (index == 1) sim.HandleScenarioButtonA(Vector3.zero, Vector3.forward);
        else if (index == 2) sim.HandleScenarioButtonX(Vector3.zero, Vector3.forward);
        else if (index == 3) sim.HandleScenarioShoulders(1);
        else if (index == 4) { sim.HandleScenarioButtonY_Reset(); MobileVRRig.Instance?.RecenterHeading(); }
        else if (index == 5) { SetTheoryModalOpen(false); SetAppState(CosmicAppState.PhaseSelectScreen); }
    }

    public void FlashButtonCard(int index)
    {
        if (index >= 0 && index < dockCardBackgrounds.Count && gameObject.activeInHierarchy)
            StartCoroutine(FlashCardCoroutine(index));
    }

    private IEnumerator FlashCardCoroutine(int index)
    {
        Image img = dockCardBackgrounds[index];
        if (img == null) yield break;
        img.color = ColAccent;
        yield return new WaitForSeconds(0.14f);
        if (img != null) img.color = ColSurfaceGlass;
    }

    // =========================================================================
    // TELA 5: QUIZ CIENTÍFICO (PALETA PADRONIZADA)
    // =========================================================================
    private void BuildFinalQuizScreen(Transform parent)
    {
        finalQuizScreenRoot = CreateFullScreenLayer(parent, "Tela5_QuizCientifico");
        GameObject bg = new GameObject("Bg");
        bg.transform.SetParent(finalQuizScreenRoot.transform, false);
        StretchFull(bg.AddComponent<RectTransform>());
        bg.AddComponent<Image>().color = ColSpaceBg;

        GameObject card = CreateCleanCard(finalQuizScreenRoot.transform, "Card_Quiz",
            Vector2.zero, new Vector2(1600f, 890f),
            ColSurface, ColBorder);

        quizHeaderText = CreateShadowedText(card.transform, "QuizHeader", "",
            new Vector2(0f, 372f), new Vector2(1500f, 52f), 26f, TextAlignmentOptions.Center, ColBorderActive);
        quizQuestionText = CreateShadowedText(card.transform, "QuizQuestion", "",
            new Vector2(0f, 250f), new Vector2(1460f, 140f), 31f, TextAlignmentOptions.Center, ColTextMain);

        quizOptBgs.Clear(); quizOptBorders.Clear(); quizOptTxts.Clear(); quizOptRects.Clear();
        for (int i = 0; i < 3; i++)
        {
            GameObject optCard = CreateCleanCard(card.transform, $"QuizOpt_{i}",
                new Vector2(0f, 54f - i * 128f), new Vector2(1420f, 104f),
                ColSurfaceElev, ColBorder);
            quizOptBgs.Add(optCard.GetComponent<Image>());
            quizOptBorders.Add(optCard.transform.parent.GetComponent<Image>());
            quizOptRects.Add(optCard.transform.parent.GetComponent<RectTransform>());
            int cap = i;
            AttachCleanButton(optCard, () => { quizSelectedOption = cap; RefreshQuizUI(); ConfirmQuizOption(); });
            quizOptTxts.Add(CreateShadowedText(optCard.transform, "OptTxt", "", Vector2.zero, new Vector2(1360f, 88f), 25f, TextAlignmentOptions.Left, ColTextMain));
        }

        quizFeedbackText = CreateShadowedText(card.transform, "QuizFeedback", "",
            new Vector2(0f, -326f), new Vector2(1460f, 96f), 24f, TextAlignmentOptions.Center, ColTextMain);

        CreateShadowedText(card.transform, "QuizFooter",
            "<color=#60A5FA><b>[Setas Cima / Baixo]</b></color> Escolher   ·   " +
            "<color=#F1F5F9><b>[Botão A / Toque]</b></color> Confirmar   ·   " +
            "<color=#94A3B8><b>[Botão B]</b></color> Voltar aos Cenários",
            new Vector2(0f, -404f), new Vector2(1400f, 42f), 21f, TextAlignmentOptions.Center, ColTextMuted);
    }

    public void StartFinalQuizFlow()
    {
        CosmicNBodySimulator.Instance?.ResetQuizResults();
        quizQuestionIndex = 0; quizSelectedOption = 0; quizShowingFeedback = false;
        SetAppState(CosmicAppState.FinalQuizScreen);
    }

    private void RefreshQuizUI()
    {
        var q = quizQuestions[quizQuestionIndex];
        int curScore = CosmicNBodySimulator.Instance != null ? CosmicNBodySimulator.Instance.quizScore : 0;
        quizHeaderText.text = $"<b>{q.tag}   ·   PONTUAÇÃO: <color=#34D399>{curScore}</color></b>";
        quizQuestionText.text = $"<b>{q.question}</b>";

        for (int i = 0; i < 3; i++)
        {
            bool sel = (i == quizSelectedOption);
            if (quizShowingFeedback)
            {
                if (i == q.correctIdx) { quizOptBgs[i].color = ColEmerald; quizOptBorders[i].color = new Color(0.20f, 0.82f, 0.56f, 1f); }
                else if (sel) { quizOptBgs[i].color = ColError; quizOptBorders[i].color = new Color(0.95f, 0.45f, 0.45f, 1f); }
                else { quizOptBgs[i].color = ColSurface; quizOptBorders[i].color = ColBorder; }
                quizOptRects[i].localScale = Vector3.one;
                quizOptTxts[i].text = $"<b>{q.options[i]}</b>";
            }
            else if (sel)
            {
                quizOptBgs[i].color = ColAccent;
                quizOptBorders[i].color = ColBorderActive;
                quizOptTxts[i].text = $"<b>›  {q.options[i]}</b>";
                quizOptRects[i].localScale = Vector3.one * 1.02f;
            }
            else
            {
                quizOptBgs[i].color = ColSurfaceElev;
                quizOptBorders[i].color = ColBorder;
                quizOptTxts[i].text = $"<b>{q.options[i]}</b>";
                quizOptRects[i].localScale = Vector3.one;
            }
        }
        if (!quizShowingFeedback)
            quizFeedbackText.text = "<color=#94A3B8>Selecione a alternativa fundamentada na física estudada e confirme com <b>[Botão A]</b> ou toque.</color>";
    }

    private void ConfirmQuizOption()
    {
        var q = quizQuestions[quizQuestionIndex];
        if (!quizShowingFeedback)
        {
            quizShowingFeedback = true;
            bool correct = (quizSelectedOption == q.correctIdx);
            CosmicNBodySimulator.Instance?.RecordQuizAnswer(correct, q.points);
            quizFeedbackText.text = correct
                ? $"<color=#34D399><b>CORRETO! +{q.points} PONTOS</b></color>\n{q.explanation}  <color=#60A5FA><b>[Avançar (A) ›]</b></color>"
                : $"<color=#F87171><b>INCORRETO</b></color>\n{q.explanation}  <color=#60A5FA><b>[Avançar (A) ›]</b></color>";
            RefreshQuizUI();
        }
        else
        {
            quizShowingFeedback = false; quizQuestionIndex++; quizSelectedOption = 0;
            if (quizQuestionIndex >= quizQuestions.Length)
            {
                CosmicNBodySimulator.Instance?.SaveQuizScoreToRanking();
                rankingSelectedAction = 0;
                SetAppState(CosmicAppState.GamifiedRankingScreen);
            }
            else RefreshQuizUI();
        }
    }

    // =========================================================================
    // TELA 6: RANKING CIENTÍFICO (PALETA PADRONIZADA)
    // =========================================================================
    private void BuildGamifiedRankingScreen(Transform parent)
    {
        gamifiedRankingScreenRoot = CreateFullScreenLayer(parent, "Tela6_Ranking_Cientifico");
        GameObject bg = new GameObject("Bg");
        bg.transform.SetParent(gamifiedRankingScreenRoot.transform, false);
        StretchFull(bg.AddComponent<RectTransform>());
        bg.AddComponent<Image>().color = ColSpaceBg;

        GameObject mainCard = CreateCleanCard(gamifiedRankingScreenRoot.transform, "Card_Ranking",
            Vector2.zero, new Vector2(1680f, 920f),
            ColSurface, ColBorder);

        CreateShadowedText(mainCard.transform, "RankTitle", "<b>DESEMPENHO & RANKING CIENTÍFICO — COSMO VR</b>",
            new Vector2(0f, 396f), new Vector2(1580f, 54f), 36f, TextAlignmentOptions.Center, ColTextMain);

        GameObject playerBanner = CreateCleanCard(mainCard.transform, "Banner_Jogador",
            new Vector2(0f, 306f), new Vector2(1500f, 82f),
            ColSurfaceElev, ColBorderActive);
        rankPlayerBannerText = CreateShadowedText(playerBanner.transform, "PlayerResultTxt", "",
            Vector2.zero, new Vector2(1440f, 70f), 26f, TextAlignmentOptions.Center, ColTextMain);

        BuildPodiumPillar(mainCard.transform, 1, new Vector2(-445f, -15f), new Vector2(400f, 320f), new Color(0.68f, 0.76f, 0.86f, 1f), "2º LUGAR");
        BuildPodiumPillar(mainCard.transform, 0, new Vector2(0f, 22f), new Vector2(436f, 392f), new Color(0.96f, 0.76f, 0.24f, 1f), "1º LUGAR");
        BuildPodiumPillar(mainCard.transform, 2, new Vector2(445f, -45f), new Vector2(400f, 260f), new Color(0.80f, 0.54f, 0.34f, 1f), "3º LUGAR");

        GameObject othersBar = CreateCleanCard(mainCard.transform, "Faixa_4e5",
            new Vector2(0f, -252f), new Vector2(1460f, 70f),
            ColSurfaceElev, ColBorder);
        rankOthersText = CreateShadowedText(othersBar.transform, "OthersTxt", "",
            Vector2.zero, new Vector2(1400f, 58f), 23f, TextAlignmentOptions.Center, ColTextMain);

        rankActionBgs.Clear(); rankActionBorders.Clear(); rankActionTxts.Clear(); rankActionRects.Clear();
        string[] actNames = { "CENÁRIOS INVESTIGATIVOS", "REFAZER QUIZ", "TELA INICIAL" };
        for (int i = 0; i < 3; i++)
        {
            GameObject btn = CreateCleanCard(mainCard.transform, $"RankBtn_{i}",
                new Vector2(-470f + i * 470f, -372f), new Vector2(420f, 82f),
                ColSurfaceElev, ColBorder);
            rankActionBgs.Add(btn.GetComponent<Image>());
            rankActionBorders.Add(btn.transform.parent.GetComponent<Image>());
            rankActionRects.Add(btn.transform.parent.GetComponent<RectTransform>());
            int cap = i;
            AttachCleanButton(btn, () => { rankingSelectedAction = cap; ExecuteRankingAction(cap); });
            rankActionTxts.Add(CreateShadowedText(btn.transform, "Txt", $"<b>{actNames[i]}</b>", Vector2.zero, new Vector2(390f, 68f), 23f, TextAlignmentOptions.Center, ColTextMain));
        }
    }

    private void BuildPodiumPillar(Transform parent, int slot, Vector2 pos, Vector2 size, Color medalCol, string rankLabel)
    {
        GameObject pillar = CreateCleanCard(parent, $"Podium_{slot}", pos, size, ColSurfaceElev, ColBorder);
        GameObject medal = new GameObject("Medal");
        medal.transform.SetParent(pillar.transform, false);
        RectTransform mRt = medal.AddComponent<RectTransform>();
        mRt.anchoredPosition = new Vector2(0f, size.y * 0.28f); mRt.sizeDelta = new Vector2(82f, 82f);
        Image mImg = medal.AddComponent<Image>();
        mImg.sprite = circleSprite; mImg.color = medalCol; mImg.raycastTarget = false;

        CreateShadowedText(medal.transform, "Num", $"<b>{slot + 1}º</b>", Vector2.zero, new Vector2(76f, 76f), 34f, TextAlignmentOptions.Center, ColSpaceBg);
        CreateShadowedText(pillar.transform, "RankLbl", $"<b>{rankLabel}</b>", new Vector2(0f, size.y * 0.03f), new Vector2(size.x - 24f, 38f), 22f, TextAlignmentOptions.Center, medalCol);
        podiumNameTexts[slot] = CreateShadowedText(pillar.transform, "Name", "", new Vector2(0f, -size.y * 0.16f), new Vector2(size.x - 24f, 48f), 27f, TextAlignmentOptions.Center, ColTextMain);
        podiumScoreTexts[slot] = CreateShadowedText(pillar.transform, "Score", "", new Vector2(0f, -size.y * 0.34f), new Vector2(size.x - 36f, 46f), 28f, TextAlignmentOptions.Center, new Color(0.20f, 0.82f, 0.56f, 1f));
    }

    private void RefreshGamifiedRankingScreen()
    {
        CosmicNBodySimulator sim = CosmicNBodySimulator.Instance;
        if (sim == null) return;
        string pName = string.IsNullOrWhiteSpace(playerName) ? "EXPLORADOR" : playerName;
        rankPlayerBannerText.text = $"<color=#60A5FA><b>{pName}</b></color>   ·   <color=#34D399><b>{sim.quizScore} PONTOS</b></color>   ·   <b>{sim.GetGamifiedRankTitle()}</b>";

        var lb = sim.GetGamifiedLeaderboard();
        for (int i = 0; i < 3 && i < lb.Count; i++)
        {
            bool isMe = lb[i].name.Equals(pName, System.StringComparison.OrdinalIgnoreCase);
            podiumNameTexts[i].text = isMe ? $"<color=#60A5FA><b>{lb[i].name} (VOCÊ)</b></color>" : $"<b>{lb[i].name}</b>";
            podiumScoreTexts[i].text = $"<b>{lb[i].score} PTS</b>";
        }
        string others = "";
        for (int i = 3; i < Mathf.Min(lb.Count, 5); i++)
        {
            bool isMe = lb[i].name.Equals(pName, System.StringComparison.OrdinalIgnoreCase);
            others += $"<b>{i + 1}º:</b> {lb[i].name}{(isMe ? " <color=#60A5FA>(VOCÊ)</color>" : "")} (<color=#34D399><b>{lb[i].score} PTS</b></color>)     ";
        }
        rankOthersText.text = others;
        RefreshRankingActionButtons();
    }

    private void RefreshRankingActionButtons()
    {
        string[] actNames = { "CENÁRIOS INVESTIGATIVOS", "REFAZER QUIZ", "TELA INICIAL" };
        for (int i = 0; i < rankActionBgs.Count; i++)
        {
            bool sel = (i == rankingSelectedAction);
            rankActionBgs[i].color = sel ? ColAccent : ColSurfaceElev;
            rankActionBorders[i].color = sel ? ColBorderActive : ColBorder;
            rankActionTxts[i].text = sel ? $"<b>› {actNames[i]} ‹</b>" : $"<b>{actNames[i]}</b>";
            rankActionRects[i].localScale = sel ? Vector3.one * 1.05f : Vector3.one;
        }
    }

    private void ExecuteRankingAction(int idx)
    {
        if (idx == 0) SetAppState(CosmicAppState.PhaseSelectScreen);
        else if (idx == 1) StartFinalQuizFlow();
        else SetAppState(CosmicAppState.WelcomeScreen);
    }

    // =========================================================================
    // TRANSIÇÕES E UPDATE DAS 6 TELAS
    // =========================================================================
    public void SetAppState(CosmicAppState newState)
    {
        appState = newState;

        if (welcomeScreenRoot != null) welcomeScreenRoot.SetActive(appState == CosmicAppState.WelcomeScreen);
        if (nameEntryScreenRoot != null) nameEntryScreenRoot.SetActive(appState == CosmicAppState.NameEntryScreen);
        if (phaseSelectScreenRoot != null) phaseSelectScreenRoot.SetActive(appState == CosmicAppState.PhaseSelectScreen);
        if (simulationHudRoot != null) simulationHudRoot.SetActive(appState == CosmicAppState.ActiveSimulation);
        if (finalQuizScreenRoot != null) finalQuizScreenRoot.SetActive(appState == CosmicAppState.FinalQuizScreen);
        if (gamifiedRankingScreenRoot != null) gamifiedRankingScreenRoot.SetActive(appState == CosmicAppState.GamifiedRankingScreen);

        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        CosmicNBodySimulator.Instance?.SetSimulationVisibility(appState == CosmicAppState.ActiveSimulation);

        if (appState == CosmicAppState.NameEntryScreen) RefreshNameKeyboardHighlight();
        else if (appState == CosmicAppState.PhaseSelectScreen) RefreshPhaseSelectScreen();
        else if (appState == CosmicAppState.ActiveSimulation) RefreshSimulationHUD();
        else if (appState == CosmicAppState.FinalQuizScreen) RefreshQuizUI();
        else if (appState == CosmicAppState.GamifiedRankingScreen) RefreshGamifiedRankingScreen();
    }

    private void Update()
    {
        if (Screen.width != lastScreenW || Screen.height != lastScreenH)
            ApplySafeCanvasScaling();

        if (appState == CosmicAppState.WelcomeScreen)
        {
            if (welcomePlayBtnRect != null)
                welcomePlayBtnRect.localScale = Vector3.one * (1.0f + Mathf.Sin(Time.time * 3.0f) * 0.018f);

            if (WasConfirmPressed()) { lastMenuActionTime = Time.unscaledTime; SetAppState(CosmicAppState.NameEntryScreen); }
            else if (TryGetDirectPointerDown(out Vector2 ptr) && welcomePlayBtnRect != null &&
                     IsPointInRect(welcomePlayBtnRect, ptr) &&
                     Time.unscaledTime - lastMenuActionTime >= 0.22f)
            {
                lastMenuActionTime = Time.unscaledTime;
                SetAppState(CosmicAppState.NameEntryScreen);
            }
        }
        else if (appState == CosmicAppState.NameEntryScreen)
        {
            ReadMenuNavigation(out int dCol, out int dRow);
            if (dRow != 0) { kbRow = (kbRow + dRow + 3) % 3; kbCol = Mathf.Clamp(kbCol, 0, GetRowLength(kbRow) - 1); RefreshNameKeyboardHighlight(); }
            else if (dCol != 0) { int len = GetRowLength(kbRow); kbCol = (kbCol + dCol + len) % len; RefreshNameKeyboardHighlight(); }

            if (WasConfirmPressed()) PressCurrentKeyboardKey();

            if ((Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame) ||
                Input.GetKeyDown(KeyCode.JoystickButton2) ||
                (Keyboard.current != null && Keyboard.current.backspaceKey.wasPressedThisFrame))
            {
                if (playerName.Length > 0) { playerName = playerName.Substring(0, playerName.Length - 1); RefreshNameKeyboardHighlight(); }
            }

            if ((Gamepad.current != null && (Gamepad.current.buttonNorth.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame)) ||
                Input.GetKeyDown(KeyCode.JoystickButton3) || Input.GetKeyDown(KeyCode.JoystickButton10))
            {
                if (string.IsNullOrWhiteSpace(playerName)) playerName = "EXPLORADOR";
                selectedPhaseIndex = 0;
                SetAppState(CosmicAppState.PhaseSelectScreen);
            }
        }
        else if (appState == CosmicAppState.PhaseSelectScreen)
        {
            if (phaseStartBtnRect != null)
                phaseStartBtnRect.localScale = Vector3.one * (1.01f + Mathf.Sin(Time.time * 3.2f) * 0.015f);

            // Troca de cenário por Setas / Analógico / LB-RB
            ReadMenuNavigation(out int dCol, out int dRow);
            if (dCol > 0) ChangeSelectedScenario(1);
            else if (dCol < 0) ChangeSelectedScenario(-1);

            if (Gamepad.current != null && Gamepad.current.rightShoulder.wasPressedThisFrame) ChangeSelectedScenario(1);
            if (Gamepad.current != null && Gamepad.current.leftShoulder.wasPressedThisFrame) ChangeSelectedScenario(-1);

            // Troca por Deslizar Horizontal (Swipe) + Toque Direto nas Abas / Iniciar / Quiz
            if (TryGetDirectPointerDown(out Vector2 downPos))
            {
                isSwipingScenario = true;
                swipeStartPos = downPos;

                if (Time.unscaledTime - lastMenuActionTime >= 0.20f)
                {
                    if (phaseStartBtnRect != null && IsPointInRect(phaseStartBtnRect, downPos))
                    { isSwipingScenario = false; lastMenuActionTime = Time.unscaledTime; EnterSelectedScenario(); return; }
                    if (phaseQuizBtnRect != null && IsPointInRect(phaseQuizBtnRect, downPos))
                    { isSwipingScenario = false; lastMenuActionTime = Time.unscaledTime; StartFinalQuizFlow(); return; }
                    for (int i = 0; i < phaseTabRects.Count; i++)
                    {
                        if (IsPointInRect(phaseTabRects[i], downPos))
                        { isSwipingScenario = false; lastMenuActionTime = Time.unscaledTime; selectedPhaseIndex = i; RefreshPhaseSelectScreen(); return; }
                    }
                }
            }
            if (isSwipingScenario && TryGetDirectPointerUp(out Vector2 upPos))
            {
                isSwipingScenario = false;
                float dx = upPos.x - swipeStartPos.x;
                float dy = Mathf.Abs(upPos.y - swipeStartPos.y);
                if (Mathf.Abs(dx) > 75f && Mathf.Abs(dx) > dy * 1.2f)
                {
                    ChangeSelectedScenario(dx < 0f ? 1 : -1);
                }
            }

            // [Botão Y] / [Botão X] / [Tecla Q] abrem o QUIZ CIENTÍFICO diretamente pelo controle de videogame!
            bool openQuiz = (Gamepad.current != null && (Gamepad.current.buttonNorth.wasPressedThisFrame || Gamepad.current.buttonWest.wasPressedThisFrame)) ||
                            Input.GetKeyDown(KeyCode.JoystickButton3) || Input.GetKeyDown(KeyCode.JoystickButton2) ||
                            (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame);
            if (openQuiz && Time.unscaledTime - lastMenuActionTime >= 0.20f)
            {
                lastMenuActionTime = Time.unscaledTime;
                StartFinalQuizFlow();
                return;
            }

            if (WasConfirmPressed() || (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame))
            {
                if (Time.unscaledTime - lastMenuActionTime >= 0.20f) { lastMenuActionTime = Time.unscaledTime; EnterSelectedScenario(); }
            }
            if (WasBackPressed()) SetAppState(CosmicAppState.NameEntryScreen);
        }
        else if (appState == CosmicAppState.ActiveSimulation)
        {
            // Fallback direto de toque/mouse para todos os botões da barra superior e os 6 cards inferiores (ambos os olhos VR!)
            if (!IsTheoryModalOpen && TryGetDirectPointerDown(out Vector2 simPtr) && Time.unscaledTime - lastMenuActionTime >= 0.18f)
            {
                bool handled = false;
                for (int i = 0; i < simTopPillFallbacks.Count; i++)
                {
                    if (simTopPillFallbacks[i].rect != null && IsPointInRect(simTopPillFallbacks[i].rect, simPtr))
                    {
                        lastMenuActionTime = Time.unscaledTime;
                        simTopPillFallbacks[i].action?.Invoke();
                        handled = true;
                        break;
                    }
                }
                if (!handled)
                {
                    for (int i = 0; i < dockCardRects.Count; i++)
                    {
                        if (dockCardRects[i] != null && IsPointInRect(dockCardRects[i], simPtr))
                        {
                            lastMenuActionTime = Time.unscaledTime;
                            ExecuteDockCardClick(i);
                            break;
                        }
                    }
                }
            }
            RefreshSimulationHUD();
        }
        else if (appState == CosmicAppState.FinalQuizScreen)
        {
            if (!quizShowingFeedback)
            {
                ReadMenuNavigation(out int dCol, out int dRow);
                int delta = dRow != 0 ? dRow : dCol;
                if (delta != 0) { quizSelectedOption = (quizSelectedOption + delta + 3) % 3; RefreshQuizUI(); }

                if (TryGetDirectPointerDown(out Vector2 qPtr) && Time.unscaledTime - lastMenuActionTime >= 0.20f)
                {
                    for (int i = 0; i < quizOptRects.Count; i++)
                    {
                        if (IsPointInRect(quizOptRects[i], qPtr))
                        {
                            lastMenuActionTime = Time.unscaledTime;
                            quizSelectedOption = i;
                            RefreshQuizUI();
                            ConfirmQuizOption();
                            return;
                        }
                    }
                }
            }
            else if (TryGetDirectPointerDown(out _) && Time.unscaledTime - lastMenuActionTime >= 0.24f)
            {
                lastMenuActionTime = Time.unscaledTime;
                ConfirmQuizOption();
                return;
            }
            if (WasConfirmPressed()) ConfirmQuizOption();
            if (WasBackPressed()) SetAppState(CosmicAppState.PhaseSelectScreen);
        }
        else if (appState == CosmicAppState.GamifiedRankingScreen)
        {
            ReadMenuNavigation(out int dCol, out int dRow);
            int delta = dCol != 0 ? dCol : dRow;
            if (delta != 0) { rankingSelectedAction = (rankingSelectedAction + delta + 3) % 3; RefreshRankingActionButtons(); }
            if (WasConfirmPressed()) ExecuteRankingAction(rankingSelectedAction);
            if (WasBackPressed()) SetAppState(CosmicAppState.PhaseSelectScreen);
        }
    }

    public void RefreshSimulationHUD()
    {
        CosmicNBodySimulator sim = CosmicNBodySimulator.Instance;
        if (sim == null) return;

        string pName = string.IsNullOrWhiteSpace(playerName) ? "EXPLORADOR" : playerName;
        string[] scenNames = {
            "01 · SOL–TERRA–LUA",
            "02 · SISTEMA SOLAR (NSSDC)",
            "03 · PERTURBAÇÕES EXTERNAS"
        };
        int idx = Mathf.Clamp((int)sim.currentScenario, 0, scenNames.Length - 1);

        if (simTopHeaderText != null)
        {
            string timeTag = sim.isPaused ? "<color=#F59E0B><b>PAUSA</b></color>" : $"<color=#34D399><b>{sim.timeScale:F2}x</b></color>";
            simTopHeaderText.text =
                $"  <color=#F1F5F9><b>{scenNames[idx]}</b></color>  ·  <color=#94A3B8>{pName}</color>  ·  {timeTag}";
        }

        if (simCameraBtnText != null) simCameraBtnText.text = $"<b>[▲] {sim.GetCameraModeLabel()}</b>";
        if (simForceBtnBg != null) simForceBtnBg.color = sim.vectorsVisible ? ColAccent : ColSurfaceElev;
        if (simForceBtnText != null) simForceBtnText.text = sim.vectorsVisible ? "<b>[F] Forças ON</b>" : "<b>[F] Forças OFF</b>";
        if (simHabZoneBtnBg != null) simHabZoneBtnBg.color = sim.showHabitableZone ? ColEmerald : ColSurfaceElev;
        if (simHabZoneBtnText != null) simHabZoneBtnText.text = sim.showHabitableZone ? "<b>[H] Z.Hab ON</b>" : "<b>[H] Zona Hab.</b>";
        if (simGravityBtnBg != null) simGravityBtnBg.color = Mathf.Abs(sim.gravityMultiplier - 1f) > 0.05f ? ColAccent : ColSurfaceElev;
        if (simGravityBtnText != null) simGravityBtnText.text = $"<b>[G] {CosmicNBodySimulator.FormatGravityMultiplier(sim.gravityMultiplier)}</b>";
        if (simMomentumBtnBg != null) simMomentumBtnBg.color = sim.conserveLinearMomentumOnMassChange ? ColAccent : ColSurfaceElev;
        if (simMomentumBtnText != null) simMomentumBtnText.text = sim.conserveLinearMomentumOnMassChange ? "<b>[M] p=mv ON</b>" : "<b>[M] p=mv OFF</b>";
        if (simZoomBtnBg != null) simZoomBtnBg.color = hudReadZoomLevel > 0 ? ColAccent : ColSurfaceElev;
        if (simZoomBtnText != null) simZoomBtnText.text = hudReadZoomLevel == 0 ? "<b>[L3] Zoom</b>" : (hudReadZoomLevel == 1 ? "<b>[L3] 1.3x</b>" : "<b>[L3] 1.6x</b>");
        if (simTheoryBtnBg != null) simTheoryBtnBg.color = IsTheoryModalOpen ? ColAccent : ColSurfaceElev;
        if (simTheoryBtnText != null) simTheoryBtnText.text = IsTheoryModalOpen ? "<b>[▼] Fechar</b>" : "<b>[▼] Teoria</b>";
        if (simPauseBtnBg != null) simPauseBtnBg.color = sim.isPaused ? ColAccent : ColSurfaceElev;
        if (simPauseBtnText != null) simPauseBtnText.text = sim.isPaused ? "<b>[RT] Play</b>" : "<b>[RT] Pausa</b>";

        if (simTelemetryText != null) simTelemetryText.text = sim.activeEquationFormula;
        if (simInfoHeadlineText != null) simInfoHeadlineText.text = $"<b>{sim.activeHeadline}</b>";
        if (simInfoBodyText != null) simInfoBodyText.text = sim.activeScientificExplanation;

        if (IsTheoryModalOpen) RefreshTheoryModalContent();

        if (dockCardActionTexts.Count == 6)
        {
            dockCardActionTexts[0].text = $"<b>{sim.btnY_ActionLabel}</b>";
            dockCardActionTexts[1].text = $"<b>{sim.btnA_ActionLabel}</b>";
            dockCardActionTexts[2].text = $"<b>{sim.btnX_ActionLabel}</b>";
            dockCardActionTexts[3].text = $"<b>{sim.btnTime_ActionLabel}</b>";
            dockCardActionTexts[4].text = "<b>Voltar Tudo</b>\n<size=74%><color=#94A3B8>Reiniciar cenário</color></size>";
            dockCardActionTexts[5].text = $"<b>{sim.btnB_ActionLabel}</b>";
        }
    }

    public void SetGazeTargetLabel(string label)
    {
        bool hasText = !string.IsNullOrEmpty(label);
        if (simGazePillRoot != null && simGazePillRoot.activeSelf != hasText)
            simGazePillRoot.SetActive(hasText);
        if (simGazeTargetText != null) simGazeTargetText.text = label;
    }

    public void NotifyInterferenceExplanation(string title, string physicsExplanation)
    {
        if (simInfoHeadlineText != null) simInfoHeadlineText.text = $"<b>{title}</b>";
        if (simInfoBodyText != null) simInfoBodyText.text = physicsExplanation;
    }

    // =========================================================================
    // UTILITÁRIOS DE UI E SPRITES PROCEDURAIS
    // =========================================================================
    private static GameObject CreateFullScreenLayer(Transform parent, string name)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        StretchFull(obj.AddComponent<RectTransform>());
        return obj;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    private static GameObject CreateCleanCard(Transform parent, string name, Vector2 pos, Vector2 size, Color bgCol, Color borderCol)
    {
        EnsureSpritesGenerated();
        GameObject borderObj = new GameObject(name);
        borderObj.transform.SetParent(parent, false);
        RectTransform brt = borderObj.AddComponent<RectTransform>();
        brt.anchoredPosition = pos; brt.sizeDelta = size;
        Image bImg = borderObj.AddComponent<Image>();
        bImg.sprite = panelSprite; bImg.type = Image.Type.Sliced; bImg.color = borderCol;

        GameObject innerObj = new GameObject("Inner");
        innerObj.transform.SetParent(borderObj.transform, false);
        RectTransform irt = innerObj.AddComponent<RectTransform>();
        irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
        irt.offsetMin = new Vector2(2.5f, 2.5f); irt.offsetMax = new Vector2(-2.5f, -2.5f);
        Image iImg = innerObj.AddComponent<Image>();
        iImg.sprite = panelSprite; iImg.type = Image.Type.Sliced; iImg.color = bgCol;
        return innerObj;
    }

    private static TextMeshProUGUI CreateShadowedText(Transform parent, string name, string content, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions align, Color color)
    {
        GameObject tObj = new GameObject(name);
        tObj.transform.SetParent(parent, false);
        RectTransform rt = tObj.AddComponent<RectTransform>();
        rt.anchoredPosition = pos; rt.sizeDelta = size;

        TextMeshProUGUI tmp = tObj.AddComponent<TextMeshProUGUI>();
        tmp.text = content; tmp.fontSize = fontSize; tmp.alignment = align; tmp.color = color;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.outlineWidth = 0.14f;
        tmp.outlineColor = new Color32(4, 8, 18, 220);

        Shadow sh = tObj.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.75f);
        sh.effectDistance = new Vector2(1.5f, -1.5f);
        return tmp;
    }

    private static Sprite GenerateCleanPanelSprite()
    {
        int size = 64; Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false); tex.filterMode = FilterMode.Bilinear;
        float r = 10f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(Mathf.Clamp(x, r, size - 1 - r), Mathf.Clamp(y, r, size - 1 - r)));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((r - d) * 1.4f)));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(12, 12, 12, 12));
    }

    private static Sprite GenerateRoundedPillSprite()
    {
        int size = 64; Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false); tex.filterMode = FilterMode.Bilinear;
        float r = 28f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(Mathf.Clamp(x, r, size - 1 - r), Mathf.Clamp(y, r, size - 1 - r)));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((r - d) * 1.4f)));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(28, 28, 28, 28));
    }

    private static Sprite GenerateCircleSprite()
    {
        int size = 64; Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false); tex.filterMode = FilterMode.Bilinear;
        Vector2 c = new Vector2(size * 0.5f, size * 0.5f); float maxR = size * 0.47f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((maxR - Vector2.Distance(new Vector2(x, y), c)) * 1.5f)));
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    private static Sprite GeneratePlayTriangleSprite()
    {
        int size = 64; Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false); tex.filterMode = FilterMode.Bilinear;
        Vector2 p0 = new Vector2(14f, 10f), p1 = new Vector2(14f, 54f), p2 = new Vector2(54f, 32f);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float d1 = Cross2D(p1 - p0, p - p0), d2 = Cross2D(p2 - p1, p - p1), d3 = Cross2D(p0 - p2, p - p2);
                bool inside = (d1 <= 0f && d2 <= 0f && d3 <= 0f) || (d1 >= 0f && d2 >= 0f && d3 >= 0f);
                tex.SetPixel(x, y, inside ? Color.white : Color.clear);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    private static float Cross2D(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

    private static Sprite GenerateTargetIconSprite()
    {
        int s = 64; Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false); Vector2 c = new Vector2(30f, 30f);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), c);
                bool ring = (Mathf.Abs(d - 24f) < 2.2f) || (Mathf.Abs(d - 15f) < 2.2f) || (d < 5.5f);
                bool arrow = (x >= 30 && y >= 30 && Mathf.Abs((x - 30) - (y - 30)) < 2.4f && x < 58);
                tex.SetPixel(x, y, (ring || arrow) ? Color.white : Color.clear);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
    }

    private static Sprite GenerateFlaskIconSprite()
    {
        int s = 64; Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                bool neck = (y >= 36 && y <= 56 && (Mathf.Abs(x - 25) < 2.2f || Mathf.Abs(x - 39) < 2.2f));
                bool rim = (y >= 54 && y <= 58 && x >= 22 && x <= 42);
                bool baseLine = (y >= 8 && y <= 12 && x >= 12 && x <= 52);
                float leftWall = Mathf.Lerp(12f, 25f, (y - 10f) / 26f), rightWall = Mathf.Lerp(52f, 39f, (y - 10f) / 26f);
                bool body = (y >= 10 && y <= 36 && (Mathf.Abs(x - leftWall) < 2.5f || Mathf.Abs(x - rightWall) < 2.5f));
                bool liquid = (y >= 16 && y <= 20 && x >= leftWall + 3 && x <= rightWall - 3);
                tex.SetPixel(x, y, (neck || rim || baseLine || body || liquid) ? Color.white : Color.clear);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
    }

    private static Sprite GenerateBulbIconSprite()
    {
        int s = 64; Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false); Vector2 c = new Vector2(32f, 38f);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), c);
                bool bulb = (Mathf.Abs(d - 16f) < 2.5f && y >= 24);
                bool basePlug = (y >= 10 && y <= 22 && x >= 24 && x <= 40 && (y % 4 < 2));
                bool rays = (d > 21f && d < 28f && (Mathf.Abs(x - 32) < 2 || Mathf.Abs(y - 38) < 2 || Mathf.Abs(Mathf.Abs(x - 32) - Mathf.Abs(y - 38)) < 2));
                tex.SetPixel(x, y, (bulb || basePlug || rays) ? Color.white : Color.clear);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
    }

    private static Sprite GenerateFallbackArtworkSprite()
    {
        int w = 260, h = 180; Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false); tex.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) tex.SetPixel(x, y, ColSpaceBg);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
    }
}
