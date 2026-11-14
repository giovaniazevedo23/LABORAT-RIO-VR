using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

[ExecuteAlways]
public class LabVR_HUDBuilder : MonoBehaviour
{
    private static LabVR_HUDBuilder instance;

    [Header("Configurações Visuais")]
    public Font uiFont;
    public Material fontMaterial;

    private readonly Color colBg = new Color(0.04f, 0.08f, 0.16f, 0.94f); // Azul escuro translúcido
    private readonly Color colBorder = new Color(0f, 0.85f, 1f, 1f);       // Ciano Neon
    private readonly Color colCyan = new Color(0f, 0.9f, 1f, 1f);
    private readonly Color colGreenBtn = new Color(0f, 0.88f, 0.42f, 1f);  // Verde Neon
    private readonly Color colTextMuted = new Color(0.7f, 0.82f, 0.95f, 0.9f);
    private readonly Color colCardBg = new Color(0.06f, 0.12f, 0.22f, 0.88f);

    private void Awake()
    {
        InitializeFont();
        BuildCompleteHUD();
    }

    private void Start()
    {
        InitializeFont();
        // Garante que o HUD esteja construído se não estiver presente
        if (GameObject.Find("PainelEsquerdo_Controles") == null)
        {
            BuildCompleteHUD();
        }
    }

    private void InitializeFont()
    {
        if (uiFont == null)
        {
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (uiFont == null)
            {
                uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            if (uiFont == null)
            {
                uiFont = Font.CreateDynamicFontFromOSFont(new string[] { "Arial", "Segoe UI", "Tahoma", "Liberation Sans" }, 16);
            }
        }
    }

    [ContextMenu("Reconstruir HUD")]
    public void BuildCompleteHUD()
    {
        InitializeFont();

        // Remove painéis anteriores para não duplicar
        DestroyOldPanels();

        // Remove Canvas provisório antigo se existir
        var oldCanvas = GameObject.Find("Canvas");
        if (oldCanvas != null && oldCanvas != gameObject)
        {
            oldCanvas.SetActive(false);
        }

        // Obtém referências
        ProjectileLauncher launcher = FindAnyObjectByType<ProjectileLauncher>();
        PhysicsPanelUI panelUI = GetComponent<PhysicsPanelUI>();
        if (panelUI == null)
        {
            panelUI = gameObject.AddComponent<PhysicsPanelUI>();
        }
        panelUI.launcher = launcher;

        // 1. Constrói Painel Esquerdo ("Controle do Lançamento")
        BuildLeftPanel(panelUI, launcher);

        // 2. Constrói Painel Direito ("Resultados")
        BuildRightPanel(panelUI);

        // 3. Constrói Banner da Parede de Fundo ("Laboratório VR")
        BuildWallBanner();

        // 4. Constrói Marcação Circular no Chão
        BuildFloorMarking();

        // Inicializa cálculos da física
        panelUI.UpdateCalculations();
    }

    private void DestroyOldPanels()
    {
        string[] panelNames = { "PainelEsquerdo_Controles", "PainelDireito_Resultados", "Banner_Parede_Fundo", "Marcacao_Chao_Jogador" };
        foreach (var p in panelNames)
        {
            var existing = GameObject.Find(p);
            if (existing != null)
            {
                if (Application.isPlaying)
                    Destroy(existing);
                else
                    DestroyImmediate(existing);
            }
        }
    }

    private void BuildLeftPanel(PhysicsPanelUI panelUI, ProjectileLauncher launcher)
    {
        GameObject panelObj = new GameObject("PainelEsquerdo_Controles");
        // Posicionado a -1.55m para ficar visível e enquadrado confortavelmente em 16:9
        panelObj.transform.position = new Vector3(-1.55f, 1.30f, 2.2f);
        panelObj.transform.rotation = Quaternion.Euler(0f, 26f, 0f);

        Canvas canvas = panelObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        panelObj.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 3f;
        panelObj.AddComponent<GraphicRaycaster>();
        panelObj.AddComponent<TrackedDeviceGraphicRaycaster>();

        RectTransform rt = panelObj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(460f, 540f);
        panelObj.transform.localScale = Vector3.one * 0.0022f;

        // Fundo do Painel
        Image bg = panelObj.AddComponent<Image>();
        bg.color = colBg;

        // Borda Brilhante
        CreateOutline(panelObj, colBorder, 3f);

        // Topo: Ícone + Título
        CreateHeader(panelObj, "⚙", "Controle do Lançamento", 22);

        // --- Seção 1: Velocidade Inicial ---
        float yPos = -65f;
        CreateLabel(panelObj, "Velocidade Inicial", 15, colTextMuted, new Vector2(0f, yPos), new Vector2(400f, 24f));
        yPos -= 28f;
        Text vText = CreateLabel(panelObj, "20 m/s", 24, colCyan, new Vector2(0f, yPos), new Vector2(400f, 32f), FontStyle.Bold);
        panelUI.velocityText = vText;

        yPos -= 36f;
        Slider vSlider = CreateSliderWithButtons(panelObj, 5f, 30f, 20f, new Vector2(0f, yPos),
            () => panelUI.IncrementVelocity(-1f),
            () => panelUI.IncrementVelocity(1f)
        );
        panelUI.velocitySlider = vSlider;

        // --- Seção 2: Ângulo de Lançamento ---
        yPos -= 50f;
        CreateLabel(panelObj, "Ângulo de Lançamento", 15, colTextMuted, new Vector2(0f, yPos), new Vector2(400f, 24f));
        yPos -= 28f;
        Text aText = CreateLabel(panelObj, "45°", 24, colCyan, new Vector2(0f, yPos), new Vector2(400f, 32f), FontStyle.Bold);
        panelUI.angleText = aText;

        yPos -= 36f;
        Slider aSlider = CreateSliderWithButtons(panelObj, 10f, 80f, 45f, new Vector2(0f, yPos),
            () => panelUI.IncrementAngle(-5f),
            () => panelUI.IncrementAngle(5f)
        );
        panelUI.angleSlider = aSlider;

        // --- Botão Disparar (Verde Neon) ---
        yPos -= 65f;
        Button btnFire = CreateSciFiButton(panelObj, "▶  Disparar", colGreenBtn, Color.black, new Vector2(0f, yPos), new Vector2(380f, 52f), 22);
        panelUI.fireButton = btnFire;
        if (launcher != null)
        {
            btnFire.onClick.AddListener(launcher.Launch);
        }

        // --- Botão Reiniciar Experimento ---
        yPos -= 58f;
        Button btnReset = CreateSciFiButton(panelObj, "↺  Reiniciar Experimento", colCardBg, Color.white, new Vector2(0f, yPos), new Vector2(380f, 42f), 16);
        panelUI.resetButton = btnReset;
        btnReset.onClick.AddListener(panelUI.ResetExperiment);

        // --- Card de Instruções Inferior (PICO 4) ---
        yPos -= 58f;
        GameObject hintCard = new GameObject("DicaControles");
        hintCard.transform.SetParent(panelObj.transform, false);
        RectTransform hintRT = hintCard.AddComponent<RectTransform>();
        hintRT.anchoredPosition = new Vector2(0f, yPos);
        hintRT.sizeDelta = new Vector2(420f, 44f);
        Image hintBg = hintCard.AddComponent<Image>();
        hintBg.color = new Color(0f, 0.3f, 0.6f, 0.35f);
        CreateOutline(hintCard, new Color(0f, 0.75f, 1f, 0.6f), 1.5f);

        CreateLabel(hintCard, "💡 Controle esquerdo: ajusta sliders | Controle direito: dispara", 13, Color.white, Vector2.zero, new Vector2(410f, 40f));
    }

    private void BuildRightPanel(PhysicsPanelUI panelUI)
    {
        GameObject panelObj = new GameObject("PainelDireito_Resultados");
        // Posicionado a +1.55m para enquadrar confortavelmente em 16:9
        panelObj.transform.position = new Vector3(1.55f, 1.30f, 2.2f);
        panelObj.transform.rotation = Quaternion.Euler(0f, -26f, 0f);

        Canvas canvas = panelObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        panelObj.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 3f;
        panelObj.AddComponent<GraphicRaycaster>();
        panelObj.AddComponent<TrackedDeviceGraphicRaycaster>();

        RectTransform rt = panelObj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(460f, 540f);
        panelObj.transform.localScale = Vector3.one * 0.0022f;

        // Fundo do Painel
        Image bg = panelObj.AddComponent<Image>();
        bg.color = colBg;

        // Borda Brilhante
        CreateOutline(panelObj, colBorder, 3f);

        // Badge Superior Flutuante: "🎓 Aprenda Explorando!"
        GameObject badge = new GameObject("BadgeSuperior");
        badge.transform.SetParent(panelObj.transform, false);
        RectTransform badgeRT = badge.AddComponent<RectTransform>();
        badgeRT.anchoredPosition = new Vector2(100f, 290f);
        badgeRT.sizeDelta = new Vector2(220f, 42f);
        Image badgeBg = badge.AddComponent<Image>();
        badgeBg.color = new Color(0.05f, 0.25f, 0.5f, 0.95f);
        CreateOutline(badge, new Color(1f, 0.8f, 0.2f, 1f), 2f);
        CreateLabel(badge, "🎓 Aprenda Explorando!", 14, new Color(1f, 0.9f, 0.4f, 1f), Vector2.zero, new Vector2(210f, 38f), FontStyle.Bold);

        // Topo: Ícone + Título
        CreateHeader(panelObj, "📊", "Resultados", 22);

        // --- Linha 1: Alcance Horizontal ---
        float yPos = -65f;
        CreateMetricRow(panelObj, "🎯 Alcance Horizontal:", "14.8 m", yPos, out Text rangeTxt);
        panelUI.theoreticalRangeText = rangeTxt;

        // --- Linha 2: Altura Máxima ---
        yPos -= 42f;
        CreateMetricRow(panelObj, "⬆  Altura Máxima:", "5.2 m", yPos, out Text heightTxt);
        panelUI.maxHeightText = heightTxt;

        // --- Linha 3: Tempo de Voo ---
        yPos -= 42f;
        CreateMetricRow(panelObj, "⏱  Tempo de Voo:", "1.2 s", yPos, out Text timeTxt);
        panelUI.flightTimeText = timeTxt;

        // Linha divisória
        yPos -= 28f;
        GameObject div = new GameObject("Divisoria");
        div.transform.SetParent(panelObj.transform, false);
        RectTransform divRT = div.AddComponent<RectTransform>();
        divRT.anchoredPosition = new Vector2(0f, yPos);
        divRT.sizeDelta = new Vector2(400f, 2f);
        div.AddComponent<Image>().color = new Color(0.15f, 0.4f, 0.65f, 0.5f);

        // --- Seção do Gráfico 2D da Trajetória ---
        yPos -= 22f;
        CreateLabel(panelObj, "Trajetória do Lançamento", 16, colCyan, new Vector2(0f, yPos), new Vector2(400f, 24f), FontStyle.Bold);

        yPos -= 110f;
        GameObject graphObj = new GameObject("GraficoTrajetoria");
        graphObj.transform.SetParent(panelObj.transform, false);
        RectTransform graphRT = graphObj.AddComponent<RectTransform>();
        graphRT.anchoredPosition = new Vector2(0f, yPos);
        graphRT.sizeDelta = new Vector2(400f, 180f);

        // Fundo do gráfico
        Image graphBg = graphObj.AddComponent<Image>();
        graphBg.color = new Color(0.02f, 0.05f, 0.10f, 0.85f);
        CreateOutline(graphObj, new Color(0.15f, 0.4f, 0.7f, 0.6f), 1.5f);

        // Componente Procedural de Plotagem da Parábola
        GameObject curveObj = new GameObject("CurvaParabolica");
        curveObj.transform.SetParent(graphObj.transform, false);
        RectTransform curveRT = curveObj.AddComponent<RectTransform>();
        curveRT.anchorMin = Vector2.zero;
        curveRT.anchorMax = Vector2.one;
        curveRT.sizeDelta = Vector2.zero;
        TrajectoryGraphUI graphUI = curveObj.AddComponent<TrajectoryGraphUI>();
        panelUI.trajectoryGraph = graphUI;

        // Rótulos dos eixos no gráfico
        CreateLabel(graphObj, "h (m)", 12, colTextMuted, new Vector2(-170f, 75f), new Vector2(50f, 20f));
        CreateLabel(graphObj, "d (m)", 12, colTextMuted, new Vector2(170f, -75f), new Vector2(50f, 20f));
    }

    private void BuildWallBanner()
    {
        GameObject bannerObj = new GameObject("Banner_Parede_Fundo");
        bannerObj.transform.position = new Vector3(0f, 4.4f, 13.45f);
        bannerObj.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

        Canvas canvas = bannerObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        bannerObj.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;

        RectTransform rt = bannerObj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(1000f, 260f);
        bannerObj.transform.localScale = Vector3.one * 0.007f;

        // Fundo do banner
        Image bg = bannerObj.AddComponent<Image>();
        bg.color = new Color(0.03f, 0.06f, 0.12f, 0.88f);
        CreateOutline(bannerObj, colBorder, 4f);

        // Ícone Atômico + Título
        CreateLabel(bannerObj, "⚛  Laboratório VR", 52, Color.white, new Vector2(0f, 40f), new Vector2(900f, 80f), FontStyle.Bold);
        CreateLabel(bannerObj, "Física em Ação", 32, colCyan, new Vector2(0f, -35f), new Vector2(900f, 50f), FontStyle.Italic);
    }

    private void BuildFloorMarking()
    {
        GameObject floorCircle = new GameObject("Marcacao_Chao_Jogador");
        floorCircle.transform.position = new Vector3(0f, 0.02f, 0f);
        floorCircle.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        LineRenderer lr = floorCircle.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.startWidth = 0.04f;
        lr.endWidth = 0.04f;
        
        Material lineMat = Resources.Load<Material>("MAT_Line_NeonCyan");
        if (lineMat != null)
        {
            lr.sharedMaterial = lineMat;
        }

        int segments = 48;
        float radius = 1.3f;
        lr.positionCount = segments;
        for (int i = 0; i < segments; i++)
        {
            float rad = (float)i / segments * Mathf.PI * 2f;
            lr.SetPosition(i, new Vector3(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius, 0f));
        }
    }

    private void CreateHeader(GameObject parent, string icon, string title, int fontSize)
    {
        GameObject header = new GameObject("Header");
        header.transform.SetParent(parent.transform, false);
        RectTransform rt = header.AddComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(0f, -22f);
        rt.sizeDelta = new Vector2(420f, 36f);

        CreateLabel(header, $"{icon}  {title}", fontSize, Color.white, Vector2.zero, rt.sizeDelta, FontStyle.Bold);
    }

    private Text CreateLabel(GameObject parent, string text, int fontSize, Color color, Vector2 pos, Vector2 size, FontStyle style = FontStyle.Normal)
    {
        GameObject labelObj = new GameObject("Label_" + text.Replace(" ", "_"));
        labelObj.transform.SetParent(parent.transform, false);

        RectTransform rt = labelObj.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Text t = labelObj.AddComponent<Text>();
        t.font = uiFont;
        t.fontSize = fontSize;
        t.fontStyle = style;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    private void CreateMetricRow(GameObject parent, string label, string defaultValue, float yPos, out Text valueText)
    {
        GameObject row = new GameObject("Row_" + label.Replace(" ", "_"));
        row.transform.SetParent(parent.transform, false);
        RectTransform rt = row.AddComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(0f, yPos);
        rt.sizeDelta = new Vector2(400f, 32f);

        GameObject lblObj = new GameObject("Label");
        lblObj.transform.SetParent(row.transform, false);
        RectTransform lblRT = lblObj.AddComponent<RectTransform>();
        lblRT.anchorMin = new Vector2(0f, 0.5f);
        lblRT.anchorMax = new Vector2(0f, 0.5f);
        lblRT.pivot = new Vector2(0f, 0.5f);
        lblRT.anchoredPosition = new Vector2(10f, 0f);
        lblRT.sizeDelta = new Vector2(250f, 30f);
        Text lblTxt = lblObj.AddComponent<Text>();
        lblTxt.font = uiFont;
        lblTxt.fontSize = 17;
        lblTxt.color = colTextMuted;
        lblTxt.alignment = TextAnchor.MiddleLeft;
        lblTxt.text = label;

        GameObject valObj = new GameObject("Valor");
        valObj.transform.SetParent(row.transform, false);
        RectTransform valRT = valObj.AddComponent<RectTransform>();
        valRT.anchorMin = new Vector2(1f, 0.5f);
        valRT.anchorMax = new Vector2(1f, 0.5f);
        valRT.pivot = new Vector2(1f, 0.5f);
        valRT.anchoredPosition = new Vector2(-10f, 0f);
        valRT.sizeDelta = new Vector2(120f, 30f);
        valueText = valObj.AddComponent<Text>();
        valueText.font = uiFont;
        valueText.fontSize = 20;
        valueText.fontStyle = FontStyle.Bold;
        valueText.color = Color.white;
        valueText.alignment = TextAnchor.MiddleRight;
        valueText.text = defaultValue;
    }

    private Slider CreateSliderWithButtons(GameObject parent, float min, float max, float def, Vector2 pos, UnityEngine.Events.UnityAction onDec, UnityEngine.Events.UnityAction onInc)
    {
        GameObject row = new GameObject("SliderRow");
        row.transform.SetParent(parent.transform, false);
        RectTransform rt = row.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(400f, 34f);

        Button btnDec = CreateSciFiButton(row, "-", colCardBg, colCyan, new Vector2(-175f, 0f), new Vector2(34f, 34f), 22);
        btnDec.onClick.AddListener(onDec);

        Button btnInc = CreateSciFiButton(row, "+", colCardBg, colCyan, new Vector2(175f, 0f), new Vector2(34f, 34f), 20);
        btnInc.onClick.AddListener(onInc);

        GameObject sliderObj = new GameObject("Slider");
        sliderObj.transform.SetParent(row.transform, false);
        RectTransform sRT = sliderObj.AddComponent<RectTransform>();
        sRT.anchoredPosition = Vector2.zero;
        sRT.sizeDelta = new Vector2(280f, 20f);

        Slider slider = sliderObj.AddComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.value = def;

        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(sliderObj.transform, false);
        RectTransform bgRT = bgObj.AddComponent<RectTransform>();
        bgRT.anchorMin = new Vector2(0f, 0.25f);
        bgRT.anchorMax = new Vector2(1f, 0.75f);
        bgRT.sizeDelta = Vector2.zero;
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0.1f, 0.2f, 0.35f, 0.8f);

        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderObj.transform, false);
        RectTransform faRT = fillArea.AddComponent<RectTransform>();
        faRT.anchorMin = new Vector2(0f, 0.25f);
        faRT.anchorMax = new Vector2(1f, 0.75f);
        faRT.sizeDelta = Vector2.zero;

        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);
        RectTransform fillRT = fill.AddComponent<RectTransform>();
        fillRT.sizeDelta = Vector2.zero;
        Image fillImg = fill.AddComponent<Image>();
        fillImg.color = colCyan;

        GameObject handleArea = new GameObject("Handle Slide Area");
        handleArea.transform.SetParent(sliderObj.transform, false);
        RectTransform haRT = handleArea.AddComponent<RectTransform>();
        haRT.anchorMin = Vector2.zero;
        haRT.anchorMax = Vector2.one;
        haRT.sizeDelta = Vector2.zero;

        GameObject handle = new GameObject("Handle");
        handle.transform.SetParent(handleArea.transform, false);
        RectTransform hRT = handle.AddComponent<RectTransform>();
        hRT.sizeDelta = new Vector2(24f, 24f);
        Image hImg = handle.AddComponent<Image>();
        hImg.color = Color.white;

        slider.fillRect = fillRT;
        slider.handleRect = hRT;
        slider.targetGraphic = hImg;

        return slider;
    }

    private Button CreateSciFiButton(GameObject parent, string text, Color bgColor, Color textColor, Vector2 pos, Vector2 size, int fontSize)
    {
        GameObject btnObj = new GameObject("Button_" + text.Replace(" ", "_"));
        btnObj.transform.SetParent(parent.transform, false);

        RectTransform rt = btnObj.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = btnObj.AddComponent<Image>();
        img.color = bgColor;
        CreateOutline(btnObj, colBorder, 1.8f);

        Button btn = btnObj.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.highlightedColor = bgColor * 1.25f;
        cb.pressedColor = bgColor * 0.8f;
        btn.colors = cb;

        CreateLabel(btnObj, text, fontSize, textColor, Vector2.zero, size, FontStyle.Bold);
        return btn;
    }

    private void CreateOutline(GameObject target, Color color, float width)
    {
        Outline outline = target.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(width, width);
    }
}
