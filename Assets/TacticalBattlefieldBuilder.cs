using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public class TacticalBattlefieldBuilder : MonoBehaviour
{
    [ContextMenu("Construir Laboratório Balístico e Campo de Testes")]
    public void BuildBattlefieldMenu()
    {
        BuildBattlefield();
    }

    public static GameObject BuildBattlefield()
    {
        GameObject root = GameObject.Find("Campo_Batalha_Tatico");
        if (root == null)
        {
            root = new GameObject("Campo_Batalha_Tatico");
            root.transform.position = Vector3.zero;
        }

        // 1. Limpeza segura de filhos e objetos obsoletos
        for (int i = root.transform.childCount - 1; i >= 0; i--)
        {
            var child = root.transform.GetChild(i);
            if (Application.isPlaying)
            {
                child.SetParent(null);
                Destroy(child.gameObject);
            }
            else
            {
                DestroyImmediate(child.gameObject);
            }
        }

        RemoveOldDebrisAndBanners();

        // 2. Materiais PBR de Laboratório de Alta Tecnologia
        Material matFloor = CreateLitMaterial("MAT_Lab_Floor", new Color(0.20f, 0.22f, 0.25f), 0.25f, 0.50f);
        Material matWallLight = CreateLitMaterial("MAT_Lab_WallLight", new Color(0.88f, 0.90f, 0.93f), 0.10f, 0.35f);
        Material matWallDark = CreateLitMaterial("MAT_Lab_WallDark", new Color(0.18f, 0.20f, 0.24f), 0.30f, 0.40f);
        Material matBackstop = CreateLitMaterial("MAT_Lab_Backstop", new Color(0.11f, 0.12f, 0.14f), 0.40f, 0.25f);
        Material matBarrier = CreateLitMaterial("MAT_Lab_Barrier", new Color(0.28f, 0.32f, 0.38f), 0.35f, 0.45f);
        Material matBoothTrim = CreateLitMaterial("MAT_Lab_BoothTrim", new Color(0.08f, 0.45f, 0.85f), 0.60f, 0.65f);

        // Materiais Emissivos Neon URP
        Material matCyanNeon = CreateUnlitMaterial("MAT_Lab_CyanNeon", new Color(0f, 0.95f, 1f, 1f));
        Material matWhiteNeon = CreateUnlitMaterial("MAT_Lab_WhiteNeon", new Color(1f, 1f, 1f, 1f));
        Material matYellowNeon = CreateUnlitMaterial("MAT_Lab_YellowNeon", new Color(1f, 0.85f, 0.20f, 1f));

        // Materiais dos Alvos Concêntricos (Bullseye)
        Material matTargetOuter = CreateLitMaterial("MAT_Target_Outer", new Color(0.06f, 0.22f, 0.50f), 0.2f, 0.5f);
        Material matTargetMid = CreateLitMaterial("MAT_Target_Mid", new Color(0.95f, 0.95f, 0.95f), 0.1f, 0.6f);
        Material matTargetBullseye = CreateLitMaterial("MAT_Target_Bullseye", new Color(0.92f, 0.18f, 0.18f), 0.3f, 0.7f);

        // =========================================================================
        // 3. PISO DO LABORATÓRIO BALÍSTICO
        // =========================================================================
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Piso_Laboratorio_Balistico";
        floor.transform.SetParent(root.transform, false);
        floor.transform.position = new Vector3(0f, -0.15f, 32f);
        floor.transform.localScale = new Vector3(30f, 0.30f, 72f); // 30m x 72m
        floor.GetComponent<MeshRenderer>().sharedMaterial = matFloor;

        // Desativa chão antigo se houver
        var oldFloor = GameObject.Find("Chao_Arena");
        if (oldFloor != null && oldFloor != floor) oldFloor.SetActive(false);

        // Guia Longitudinal Central (Eixo Z = 0)
        GameObject centerLine = GameObject.CreatePrimitive(PrimitiveType.Cube);
        centerLine.name = "Linha_Eixo_Balistico_Central";
        centerLine.transform.SetParent(root.transform, false);
        centerLine.transform.position = new Vector3(0f, 0.005f, 32f);
        centerLine.transform.localScale = new Vector3(0.08f, 0.01f, 68f);
        centerLine.GetComponent<MeshRenderer>().sharedMaterial = matCyanNeon;
        DestroyImmediate(centerLine.GetComponent<Collider>());

        // =========================================================================
        // 4. FAIXAS MÉTRICAS CALIBRADAS NO PISO (10m, 20m, 30m, 40m, 50m, 60m)
        // =========================================================================
        int[] distanceMarks = { 10, 20, 30, 40, 50, 60 };
        foreach (int dist in distanceMarks)
        {
            CreateDistanceMarkerLine(root, dist, matCyanNeon, matWhiteNeon, matYellowNeon, matWallDark);
        }

        // Sub-marcas a cada 5 metros pontilhadas
        int[] subMarks = { 5, 15, 25, 35, 45, 55 };
        foreach (int sub in subMarks)
        {
            CreateSubDistanceMarker(root, sub, matCyanNeon);
        }

        // =========================================================================
        // 5. PAREDES MODULARES DO LABORATÓRIO COM RÉGUAS DE ALTURA (H_máx)
        // =========================================================================
        CreateLabWallWithHeightRuler(root, "Parede_Esquerda", new Vector3(-15f, 4.5f, 32f), new Vector3(1.2f, 9.2f, 72f), true, matWallLight, matWallDark, matCyanNeon);
        CreateLabWallWithHeightRuler(root, "Parede_Direita", new Vector3(15f, 4.5f, 32f), new Vector3(1.2f, 9.2f, 72f), false, matWallLight, matWallDark, matCyanNeon);

        // =========================================================================
        // 6. PAREDE DE FUNDO (BACKSTOP BALÍSTICO) E GRANDE PAINEL CIENTÍFICO
        // =========================================================================
        GameObject backstop = GameObject.CreatePrimitive(PrimitiveType.Cube);
        backstop.name = "Backstop_Balistico_Fundo";
        backstop.transform.SetParent(root.transform, false);
        backstop.transform.position = new Vector3(0f, 5.0f, 67.5f);
        backstop.transform.localScale = new Vector3(31.2f, 10.2f, 1.8f);
        backstop.GetComponent<MeshRenderer>().sharedMaterial = matBackstop;

        // Grande Painel de Identificação Científica no Fundo
        CreateScienceHeaderBanner(root, matWallDark, matCyanNeon, matWhiteNeon);

        // =========================================================================
        // 7. BAIA DE DISPARO DEDICADA DO ATIRADOR (Área do Jogador)
        // =========================================================================
        CreateFiringBayBooth(root, matFloor, matBoothTrim, matWallDark, matBarrier, matCyanNeon, matYellowNeon);

        // =========================================================================
        // 8. ALVOS DE PRECISÃO BALÍSTICA CIRCULARES (BULLSEYE TARGETS)
        // =========================================================================
        // Alvo 1 (20m - Centro da pista)
        CreateBullseyeTargetStation(root, "Alvo_01_20m", "ALVO #01 — 20 METROS", 20f, new Vector3(0f, 2.0f, 20f), 100, matTargetOuter, matTargetMid, matTargetBullseye, matWallDark, matCyanNeon);

        // Alvo 2 (35m - Pista Esquerda)
        CreateBullseyeTargetStation(root, "Alvo_02_35m", "ALVO #02 — 35 METROS", 35f, new Vector3(-5.5f, 2.2f, 35f), 150, matTargetOuter, matTargetMid, matTargetBullseye, matWallDark, matCyanNeon);

        // Alvo 3 (50m - Pista Direita)
        CreateBullseyeTargetStation(root, "Alvo_03_50m", "ALVO #03 — 50 METROS", 50f, new Vector3(5.5f, 2.4f, 50f), 250, matTargetOuter, matTargetMid, matTargetBullseye, matWallDark, matCyanNeon);

        // =========================================================================
        // 9. BARREIRAS BALÍSTICAS MODULARES DE ENSAIO (Pistas Organizadas)
        // =========================================================================
        GameObject barriersGroup = new GameObject("Barreiras_Balisticas_Ensaio");
        barriersGroup.transform.SetParent(root.transform, false);

        // Pista Esquerda (x ≈ -5.5m)
        CreateModularTestBarrier(barriersGroup, "Barreira_Esq_1", new Vector3(-5.5f, 0.65f, 12f), "TEST-01", matBarrier, matWallDark, matCyanNeon);
        CreateModularTestBarrier(barriersGroup, "Barreira_Esq_2", new Vector3(-7.5f, 0.65f, 26f), "TEST-04", matBarrier, matWallDark, matCyanNeon);

        // Pista Central (x ≈ 0m)
        CreateModularTestBarrier(barriersGroup, "Barreira_Centro_1", new Vector3(0f, 0.65f, 14.5f), "TEST-02", matBarrier, matWallDark, matCyanNeon);
        CreateModularTestBarrier(barriersGroup, "Barreira_Centro_2", new Vector3(0f, 0.65f, 28f), "TEST-05", matBarrier, matWallDark, matCyanNeon);

        // Pista Direita (x ≈ +5.5m)
        CreateModularTestBarrier(barriersGroup, "Barreira_Dir_1", new Vector3(5.5f, 0.65f, 12f), "TEST-03", matBarrier, matWallDark, matCyanNeon);
        CreateModularTestBarrier(barriersGroup, "Barreira_Dir_2", new Vector3(7.5f, 0.65f, 26f), "TEST-06", matBarrier, matWallDark, matCyanNeon);

        // Caixas de munição táticas decorativas junto às coberturas
        CreateAmmoCrate(barriersGroup, "Caixa_Municao_1", new Vector3(-6.8f, 0.45f, 12.5f), new Vector3(0.9f, 0.85f, 0.9f), matWallDark);
        CreateAmmoCrate(barriersGroup, "Caixa_Municao_2", new Vector3(6.8f, 0.45f, 12.5f), new Vector3(0.9f, 0.85f, 0.9f), matWallDark);

        // =========================================================================
        // 10. TORRE DE OBSERVAÇÃO MILITAR ELEVADA (SNIPER NEST)
        // =========================================================================
        CreateObservationTower(root, matWallDark, matFloor, matBoothTrim, matCyanNeon);

        // =========================================================================
        // 11. PORTÕES DE INCURSÃO DOS INIMIGOS (PORTÃO ALFA, BRAVO, CHARLIE)
        // =========================================================================
        CreateEnemyEntranceGates(root, matWallDark, matBoothTrim, matYellowNeon, matCyanNeon);

        // Bancada do Arsenal de Armas (ao lado da baia do jogador)
        TacticalArmoryManager.BuildArmoryBench(root.transform);

        // =========================================================================
        // 12. ILUMINAÇÃO LIMPA E UNIFORME DE LABORATÓRIO MODERNO
        // =========================================================================
        SetupLaboratoryLighting(root);

        Debug.Log("[TacticalBattlefieldBuilder] Laboratório de Balística e Pista Experimental construídos com sucesso!");
        return root;
    }

    private static void RemoveOldDebrisAndBanners()
    {
        string[] oldNames = {
            "Alvo 1", "Alvo 2", "Alvo 3", "Alvo", "Target", "Parede de alvos",
            "Banner_Zona_De_Guerra", "Estrutura_Fundo_Banner", "Torre_Observacao_Militar",
            "Bandeira_Caveira", "Coberturas_Taticas", "Fumaca_Batalha_1", "Fumaca_Batalha_2",
            "Ourico_Antitanque_1", "Ourico_Antitanque_2", "Sacos_Areia_Esq", "Sacos_Areia_Centro",
            "Sacos_Areia_Dir", "Trincheira_Jogador_Centro", "Barreira_Jogador_Esq", "Barreira_Jogador_Dir",
            "Barril_Vermelho_1", "Barril_Vermelho_2", "Barril_Dir_1", "Barril_Dir_2",
            "Caixa_Esq_1", "Caixa_Esq_2", "Caixa_Esq_3", "Caixa_Centro_1", "Caixa_Centro_2",
            "Caixa_Dir_1", "Caixa_Dir_2", "Muralha_Esquerda", "Muralha_Direita", "Muralha_Fundo",
            "Zona_Combate_Tatico", "Combatentes", "Plataforma_Bravo", "Bunker_Charlie", "Divisoria_Setor_A_B"
        };

        var allTransforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var t in allTransforms)
        {
            if (t == null) continue;
            foreach (var n in oldNames)
            {
                if (t.name.Equals(n, System.StringComparison.OrdinalIgnoreCase))
                {
                    if (Application.isPlaying) Destroy(t.gameObject);
                    else DestroyImmediate(t.gameObject);
                    break;
                }
            }
        }
    }

    private static void CreateDistanceMarkerLine(GameObject parent, int distMeters, Material matCyan, Material matWhite, Material matYellow, Material matPlate)
    {
        GameObject markerObj = new GameObject($"Marcador_Distancia_{distMeters}m");
        markerObj.transform.SetParent(parent.transform, false);
        markerObj.transform.position = new Vector3(0f, 0.01f, distMeters);

        // Faixa de LED contínua no piso
        GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
        line.name = "Linha_LED";
        line.transform.SetParent(markerObj.transform, false);
        line.transform.localPosition = Vector3.zero;
        line.transform.localScale = new Vector3(26.5f, 0.015f, 0.22f);
        line.GetComponent<MeshRenderer>().sharedMaterial = distMeters == 60 ? matYellow : matCyan;
        DestroyImmediate(line.GetComponent<Collider>());

        // Placas no Piso com Texto Indicador
        CreateFloorTextPlate(markerObj, $"[ {distMeters} METROS ]", new Vector3(-8.5f, 0.018f, 0f), distMeters == 60 ? matYellow : matWhite, matPlate);
        CreateFloorTextPlate(markerObj, $"[ {distMeters} METROS ]", new Vector3(8.5f, 0.018f, 0f), distMeters == 60 ? matYellow : matWhite, matPlate);
        CreateFloorTextPlate(markerObj, $"{distMeters}m", new Vector3(0f, 0.018f, 0f), distMeters == 60 ? matYellow : matCyan, matPlate);
    }

    private static void CreateSubDistanceMarker(GameObject parent, int distMeters, Material matCyan)
    {
        GameObject subObj = new GameObject($"SubMarcador_{distMeters}m");
        subObj.transform.SetParent(parent.transform, false);
        subObj.transform.position = new Vector3(0f, 0.008f, distMeters);

        for (int x = -10; x <= 10; x += 4)
        {
            GameObject dash = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dash.name = $"Ponto_{x}";
            dash.transform.SetParent(subObj.transform, false);
            dash.transform.localPosition = new Vector3(x, 0f, 0f);
            dash.transform.localScale = new Vector3(0.70f, 0.01f, 0.08f);
            dash.GetComponent<MeshRenderer>().sharedMaterial = matCyan;
            DestroyImmediate(dash.GetComponent<Collider>());
        }
    }

    private static void CreateFloorTextPlate(GameObject parent, string text, Vector3 pos, Material textMat, Material plateMat)
    {
        GameObject plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        plate.name = "Placa_" + text;
        plate.transform.SetParent(parent.transform, false);
        plate.transform.localPosition = pos;
        plate.transform.localScale = new Vector3(2.6f, 0.015f, 0.45f);
        plate.GetComponent<MeshRenderer>().sharedMaterial = plateMat;
        DestroyImmediate(plate.GetComponent<Collider>());

        // Texto 3D sobre a placa
        GameObject txtObj = new GameObject("Texto");
        txtObj.transform.SetParent(plate.transform, false);
        txtObj.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        txtObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        txtObj.transform.localScale = Vector3.one * 0.075f;

        TextMesh tm = txtObj.AddComponent<TextMesh>();
        tm.text = text;
        tm.fontSize = 28;
        tm.fontStyle = FontStyle.Bold;
        tm.alignment = TextAlignment.Center;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = textMat.color;
    }

    private static void CreateLabWallWithHeightRuler(GameObject parent, string name, Vector3 pos, Vector3 size, bool isLeftWall, Material wallMat, Material darkMat, Material cyanMat)
    {
        GameObject wallGroup = new GameObject(name);
        wallGroup.transform.SetParent(parent.transform, false);
        wallGroup.transform.position = pos;

        // Painel Principal da Parede
        GameObject mainPanel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        mainPanel.name = "Painel_Parede";
        mainPanel.transform.SetParent(wallGroup.transform, false);
        mainPanel.transform.localPosition = Vector3.zero;
        mainPanel.transform.localScale = size;
        mainPanel.GetComponent<MeshRenderer>().sharedMaterial = wallMat;

        // Frisos Horizontais de Iluminação LED
        float[] stripHeights = { -1.5f, 1.5f };
        foreach (float yOffset in stripHeights)
        {
            GameObject ledStrip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ledStrip.name = "LED_Friso";
            ledStrip.transform.SetParent(wallGroup.transform, false);
            ledStrip.transform.localPosition = new Vector3(isLeftWall ? 0.61f : -0.61f, yOffset, 0f);
            ledStrip.transform.localScale = new Vector3(0.04f, 0.06f, size.z * 0.96f);
            ledStrip.GetComponent<MeshRenderer>().sharedMaterial = cyanMat;
            DestroyImmediate(ledStrip.GetComponent<Collider>());
        }

        // Régua Vertical de Altura (1m a 8m) para visualização de H_máx
        GameObject rulerGroup = new GameObject("Regua_Vertical_Altura");
        rulerGroup.transform.SetParent(wallGroup.transform, false);
        rulerGroup.transform.localPosition = new Vector3(isLeftWall ? 0.62f : -0.62f, -pos.y, 0f);

        for (int h = 1; h <= 8; h++)
        {
            // Linha horizontal na parede marcando a altura
            GameObject hLine = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hLine.name = $"Linha_Altura_{h}m";
            hLine.transform.SetParent(rulerGroup.transform, false);
            hLine.transform.localPosition = new Vector3(0f, (float)h, 0f);
            hLine.transform.localScale = new Vector3(0.02f, 0.025f, size.z * 0.90f);
            hLine.GetComponent<MeshRenderer>().sharedMaterial = cyanMat;
            DestroyImmediate(hLine.GetComponent<Collider>());

            // Marcadores numéricos a cada 15m na parede
            for (float zMark = -25f; zMark <= 25f; zMark += 15f)
            {
                GameObject numObj = new GameObject($"Marca_{h}m_Z{zMark}");
                numObj.transform.SetParent(rulerGroup.transform, false);
                numObj.transform.localPosition = new Vector3(isLeftWall ? 0.02f : -0.02f, (float)h + 0.12f, zMark);
                numObj.transform.localRotation = Quaternion.Euler(0f, isLeftWall ? 90f : -90f, 0f);
                numObj.transform.localScale = Vector3.one * 0.045f;

                TextMesh tm = numObj.AddComponent<TextMesh>();
                tm.text = $"▲ {h}.0m";
                tm.fontSize = 26;
                tm.fontStyle = FontStyle.Bold;
                tm.alignment = TextAlignment.Center;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.color = new Color(0f, 0.85f, 1f, 0.9f);
            }
        }
    }

    private static void CreateScienceHeaderBanner(GameObject parent, Material bgMat, Material cyanMat, Material whiteMat)
    {
        GameObject bannerObj = new GameObject("Painel_Cientifico_Topo_Fundo");
        bannerObj.transform.SetParent(parent.transform, false);
        bannerObj.transform.position = new Vector3(0f, 7.2f, 66.5f);

        // Moldura Traseira
        GameObject backing = GameObject.CreatePrimitive(PrimitiveType.Cube);
        backing.name = "Moldura";
        backing.transform.SetParent(bannerObj.transform, false);
        backing.transform.localScale = new Vector3(20f, 2.6f, 0.15f);
        backing.GetComponent<MeshRenderer>().sharedMaterial = bgMat;

        // Friso Neon Superior e Inferior
        GameObject topNeon = GameObject.CreatePrimitive(PrimitiveType.Cube);
        topNeon.name = "Neon_Top";
        topNeon.transform.SetParent(bannerObj.transform, false);
        topNeon.transform.localPosition = new Vector3(0f, 1.32f, -0.09f);
        topNeon.transform.localScale = new Vector3(20.1f, 0.05f, 0.06f);
        topNeon.GetComponent<MeshRenderer>().sharedMaterial = cyanMat;
        DestroyImmediate(topNeon.GetComponent<Collider>());

        GameObject botNeon = GameObject.CreatePrimitive(PrimitiveType.Cube);
        botNeon.name = "Neon_Bottom";
        botNeon.transform.SetParent(bannerObj.transform, false);
        botNeon.transform.localPosition = new Vector3(0f, -1.32f, -0.09f);
        botNeon.transform.localScale = new Vector3(20.1f, 0.05f, 0.06f);
        botNeon.GetComponent<MeshRenderer>().sharedMaterial = cyanMat;
        DestroyImmediate(botNeon.GetComponent<Collider>());

        // Texto do Título Principal
        GameObject titleObj = new GameObject("Titulo_Laboratorio");
        titleObj.transform.SetParent(bannerObj.transform, false);
        titleObj.transform.localPosition = new Vector3(0f, 0.45f, -0.10f);
        titleObj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        titleObj.transform.localScale = Vector3.one * 0.10f;

        TextMesh tmTitle = titleObj.AddComponent<TextMesh>();
        tmTitle.text = "🔬 COMPLEXO EXPERIMENTAL DE BALÍSTICA & FÍSICA APLICADA";
        tmTitle.fontSize = 32;
        tmTitle.fontStyle = FontStyle.Bold;
        tmTitle.alignment = TextAlignment.Center;
        tmTitle.anchor = TextAnchor.MiddleCenter;
        tmTitle.color = cyanMat.color;

        // Texto do Subtítulo Científico
        GameObject subObj = new GameObject("Subtitulo_Parametros");
        subObj.transform.SetParent(bannerObj.transform, false);
        subObj.transform.localPosition = new Vector3(0f, -0.45f, -0.10f);
        subObj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        subObj.transform.localScale = Vector3.one * 0.07f;

        TextMesh tmSub = subObj.AddComponent<TextMesh>();
        tmSub.text = "LANÇAMENTO OBLÍQUO EM AMBIENTE CONTROLADO // g = 9.80 m/s² // ρ = 1.225 kg/m³ // ARRASTO F_d = ½·ρ·Cd·A·v²";
        tmSub.fontSize = 24;
        tmSub.fontStyle = FontStyle.Normal;
        tmSub.alignment = TextAlignment.Center;
        tmSub.anchor = TextAnchor.MiddleCenter;
        tmSub.color = whiteMat.color;
    }

    private static void CreateFiringBayBooth(GameObject parent, Material floorMat, Material trimMat, Material wallDark, Material barrierMat, Material cyanMat, Material yellowMat)
    {
        GameObject booth = new GameObject("Baia_De_Disparo_Jogador");
        booth.transform.SetParent(parent.transform, false);
        booth.transform.position = new Vector3(0f, 0f, 0.5f);

        // Plataforma Elevada da Baia (3m largura x 4m profundidade)
        GameObject platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
        platform.name = "Piso_Elevado_Baia";
        platform.transform.SetParent(booth.transform, false);
        platform.transform.localPosition = new Vector3(0f, 0.02f, 0f);
        platform.transform.localScale = new Vector3(4.5f, 0.04f, 4.0f);
        platform.GetComponent<MeshRenderer>().sharedMaterial = wallDark;

        // Faixa de Limite de Tiro Frontal (Linha Z = 0)
        GameObject fireLine = GameObject.CreatePrimitive(PrimitiveType.Cube);
        fireLine.name = "Linha_De_Disparo_Seguranca";
        fireLine.transform.SetParent(booth.transform, false);
        fireLine.transform.localPosition = new Vector3(0f, 0.045f, 2.0f);
        fireLine.transform.localScale = new Vector3(4.5f, 0.015f, 0.15f);
        fireLine.GetComponent<MeshRenderer>().sharedMaterial = yellowMat;
        DestroyImmediate(fireLine.GetComponent<Collider>());

        // Placa no chão: BAIA DE TIRO #01
        CreateFloorTextPlate(booth, "BAIA DE DISPARO #01 // Z = 0.00m", new Vector3(0f, 0.05f, 1.7f), yellowMat, wallDark);

        // Mureta Balística Baixa Frontal (Suporte seguro para o atirador, mas altura de apenas 0.58m para não tapar visão!)
        GameObject frontWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        frontWall.name = "Mureta_Protecao_Frontal";
        frontWall.transform.SetParent(booth.transform, false);
        frontWall.transform.localPosition = new Vector3(0f, 0.29f, 2.2f);
        frontWall.transform.localScale = new Vector3(3.2f, 0.58f, 0.28f);
        frontWall.GetComponent<MeshRenderer>().sharedMaterial = barrierMat;

        // Friso no topo da mureta
        GameObject frontTrim = GameObject.CreatePrimitive(PrimitiveType.Cube);
        frontTrim.name = "Friso_Mureta";
        frontTrim.transform.SetParent(frontWall.transform, false);
        frontTrim.transform.localPosition = new Vector3(0f, 0.51f, 0f);
        frontTrim.transform.localScale = new Vector3(1.02f, 0.06f, 1.05f);
        frontTrim.GetComponent<MeshRenderer>().sharedMaterial = trimMat;

        // Divisórias Laterais da Cabine (Estilo Firing Booth com moldura elegante)
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject divider = new GameObject(side == -1 ? "Divisoria_Esq" : "Divisoria_Dir");
            divider.transform.SetParent(booth.transform, false);
            divider.transform.localPosition = new Vector3(side * 2.25f, 1.15f, 0.5f);

            // Moldura metálica da divisória
            GameObject frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
            frame.name = "Moldura";
            frame.transform.SetParent(divider.transform, false);
            frame.transform.localScale = new Vector3(0.08f, 2.2f, 3.2f);
            frame.GetComponent<MeshRenderer>().sharedMaterial = wallDark;

            // Friso de LED na moldura
            GameObject dLed = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dLed.name = "LED_Divisoria";
            dLed.transform.SetParent(divider.transform, false);
            dLed.transform.localPosition = new Vector3(side * 0.045f, 0f, 0f);
            dLed.transform.localScale = new Vector3(0.02f, 2.15f, 0.05f);
            dLed.GetComponent<MeshRenderer>().sharedMaterial = cyanMat;
            DestroyImmediate(dLed.GetComponent<Collider>());
        }
    }

    private static void CreateBullseyeTargetStation(GameObject parent, string id, string label, float distMeters, Vector3 pos, int points, Material matOuter, Material matMid, Material matCenter, Material matDark, Material matCyan)
    {
        GameObject station = new GameObject(id);
        station.transform.SetParent(parent.transform, false);
        station.transform.position = pos;

        // 1. Base e Pedestal Metálico no Solo
        GameObject basePillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        basePillar.name = "Base_Pedestal";
        basePillar.transform.SetParent(station.transform, false);
        basePillar.transform.localPosition = new Vector3(0f, -pos.y * 0.5f, 0f);
        basePillar.transform.localScale = new Vector3(0.25f, pos.y, 0.25f);
        basePillar.GetComponent<MeshRenderer>().sharedMaterial = matDark;

        // 2. Disco Balístico Concêntrico Frontal (Virado para o jogador, z para frente)
        GameObject targetDisk = new GameObject("Disco_Alvo");
        targetDisk.transform.SetParent(station.transform, false);
        targetDisk.transform.localPosition = Vector3.zero;
        targetDisk.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        // Anel Externo (Diâmetro 1.6m - 25% dos pontos)
        GameObject outerRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        outerRing.name = "Anel_Externo";
        outerRing.transform.SetParent(targetDisk.transform, false);
        outerRing.transform.localPosition = Vector3.zero;
        outerRing.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        outerRing.transform.localScale = new Vector3(1.60f, 0.035f, 1.60f);
        outerRing.GetComponent<MeshRenderer>().sharedMaterial = matOuter;

        // Anel Intermediário (Diâmetro 0.95m - 50% dos pontos)
        GameObject midRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        midRing.name = "Anel_Intermediario";
        midRing.transform.SetParent(targetDisk.transform, false);
        midRing.transform.localPosition = new Vector3(0f, 0f, -0.015f);
        midRing.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        midRing.transform.localScale = new Vector3(0.95f, 0.036f, 0.95f);
        midRing.GetComponent<MeshRenderer>().sharedMaterial = matMid;
        DestroyImmediate(midRing.GetComponent<Collider>());

        // Centro Bullseye (Diâmetro 0.40m - 100% dos pontos)
        GameObject bullseye = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        bullseye.name = "Centro_Bullseye";
        bullseye.transform.SetParent(targetDisk.transform, false);
        bullseye.transform.localPosition = new Vector3(0f, 0f, -0.030f);
        bullseye.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        bullseye.transform.localScale = new Vector3(0.40f, 0.038f, 0.40f);
        bullseye.GetComponent<MeshRenderer>().sharedMaterial = matCenter;
        DestroyImmediate(bullseye.GetComponent<Collider>());

        // Componente Target e Collider Principal no Disco
        var targetComp = outerRing.AddComponent<Target>();
        targetComp.targetName = label;
        targetComp.scoreValue = points;
        targetComp.targetDistanceMeters = distMeters;

        // 3. Placa Superior de Identificação da Distância
        GameObject signPlate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        signPlate.name = "Placa_Distancia";
        signPlate.transform.SetParent(station.transform, false);
        signPlate.transform.localPosition = new Vector3(0f, 1.15f, 0f);
        signPlate.transform.localScale = new Vector3(1.8f, 0.35f, 0.08f);
        signPlate.GetComponent<MeshRenderer>().sharedMaterial = matDark;

        GameObject txtObj = new GameObject("Texto");
        txtObj.transform.SetParent(signPlate.transform, false);
        txtObj.transform.localPosition = new Vector3(0f, 0f, -0.06f);
        txtObj.transform.localRotation = Quaternion.identity;
        txtObj.transform.localScale = Vector3.one * 0.045f;

        TextMesh tm = txtObj.AddComponent<TextMesh>();
        tm.text = label;
        tm.fontSize = 24;
        tm.fontStyle = FontStyle.Bold;
        tm.alignment = TextAlignment.Center;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = matCyan.color;
    }

    private static void CreateModularTestBarrier(GameObject parent, string name, Vector3 pos, string label, Material barrierMat, Material darkMat, Material cyanMat)
    {
        GameObject bObj = new GameObject(name);
        bObj.transform.SetParent(parent.transform, false);
        bObj.transform.position = pos;

        // Bloco Principal de Concreto Balístico
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = "Bloco_Principal";
        block.transform.SetParent(bObj.transform, false);
        block.transform.localPosition = Vector3.zero;
        block.transform.localScale = new Vector3(2.6f, 0.90f, 0.45f);
        block.GetComponent<MeshRenderer>().sharedMaterial = barrierMat;

        // Topo Protetor
        GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cap.name = "Topo_Barreira";
        cap.transform.SetParent(bObj.transform, false);
        cap.transform.localPosition = new Vector3(0f, 0.47f, 0f);
        cap.transform.localScale = new Vector3(2.68f, 0.08f, 0.48f);
        cap.GetComponent<MeshRenderer>().sharedMaterial = darkMat;

        // Código de Identificação de Teste
        GameObject lbl = new GameObject("Label");
        lbl.transform.SetParent(bObj.transform, false);
        lbl.transform.localPosition = new Vector3(0f, 0.10f, -0.24f);
        lbl.transform.localScale = Vector3.one * 0.04f;

        TextMesh tm = lbl.AddComponent<TextMesh>();
        tm.text = $"[ {label} ]";
        tm.fontSize = 22;
        tm.fontStyle = FontStyle.Bold;
        tm.alignment = TextAlignment.Center;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = cyanMat.color;
    }

    private static void SetupLaboratoryLighting(GameObject root)
    {
        // 1. Luz Solar Direcional Suave e Neutra
        var dirLight = GameObject.Find("Directional Light");
        if (dirLight != null)
        {
            var l = dirLight.GetComponent<Light>();
            if (l != null)
            {
                l.intensity = 1.35f;
                l.color = new Color(0.98f, 0.99f, 1.0f); // Luz branca limpa
                dirLight.transform.rotation = Quaternion.Euler(52f, -28f, 0f);
            }
        }

        // 2. Fileira de Luminárias Lineares no Teto (Soft Light Fixtures)
        GameObject ceilingLightsGroup = new GameObject("Luminarias_Teto_Laboratorio");
        ceilingLightsGroup.transform.SetParent(root.transform, false);

        Material matFixture = CreateLitMaterial("MAT_LightFixture_Metal", new Color(0.20f, 0.22f, 0.25f), 0.5f, 0.5f);
        Material matTube = CreateUnlitMaterial("MAT_LightTube_Emissive", new Color(1f, 1f, 1f, 1f));

        for (float z = 8f; z <= 56f; z += 9.5f)
        {
            GameObject fixture = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fixture.name = $"Luminaria_Z{z:F0}";
            fixture.transform.SetParent(ceilingLightsGroup.transform, false);
            fixture.transform.localPosition = new Vector3(0f, 8.8f, z);
            fixture.transform.localScale = new Vector3(16f, 0.18f, 0.85f);
            fixture.GetComponent<MeshRenderer>().sharedMaterial = matFixture;
            DestroyImmediate(fixture.GetComponent<Collider>());

            // Tubo Emissivo Inferior
            GameObject tube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tube.name = "Tubo_Emissivo";
            tube.transform.SetParent(fixture.transform, false);
            tube.transform.localPosition = new Vector3(0f, -0.52f, 0f);
            tube.transform.localScale = new Vector3(0.95f, 0.15f, 0.70f);
            tube.GetComponent<MeshRenderer>().sharedMaterial = matTube;
            DestroyImmediate(tube.GetComponent<Collider>());
        }
    }

    private static void CreateObservationTower(GameObject parent, Material darkMat, Material floorMat, Material trimMat, Material cyanMat)
    {
        GameObject tower = new GameObject("Torre_Observacao_Militar");
        tower.transform.SetParent(parent.transform, false);
        tower.transform.position = new Vector3(11.5f, 0f, 24.0f);

        // 4 Colunas Principais de Aço
        float halfW = 1.6f;
        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                GameObject leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                leg.name = $"Pilar_{x}_{z}";
                leg.transform.SetParent(tower.transform, false);
                leg.transform.localPosition = new Vector3(x * halfW, 2.8f, z * halfW);
                leg.transform.localScale = new Vector3(0.24f, 5.6f, 0.24f);
                leg.GetComponent<MeshRenderer>().sharedMaterial = darkMat;
            }
        }

        // Plataforma Elevada do Piso (y = 5.6m)
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Piso_Plataforma";
        floor.transform.SetParent(tower.transform, false);
        floor.transform.localPosition = new Vector3(0f, 5.6f, 0f);
        floor.transform.localScale = new Vector3(3.6f, 0.22f, 3.6f);
        floor.GetComponent<MeshRenderer>().sharedMaterial = floorMat;

        // Guarda-corpos / Muretas de proteção no perímetro
        GameObject parapetFront = GameObject.CreatePrimitive(PrimitiveType.Cube);
        parapetFront.name = "Parapeito_Frontal";
        parapetFront.transform.SetParent(tower.transform, false);
        parapetFront.transform.localPosition = new Vector3(0f, 6.15f, -1.72f);
        parapetFront.transform.localScale = new Vector3(3.6f, 0.90f, 0.15f);
        parapetFront.GetComponent<MeshRenderer>().sharedMaterial = darkMat;

        GameObject parapetBack = GameObject.CreatePrimitive(PrimitiveType.Cube);
        parapetBack.name = "Parapeito_Traseiro";
        parapetBack.transform.SetParent(tower.transform, false);
        parapetBack.transform.localPosition = new Vector3(0f, 6.15f, 1.72f);
        parapetBack.transform.localScale = new Vector3(3.6f, 0.90f, 0.15f);
        parapetBack.GetComponent<MeshRenderer>().sharedMaterial = darkMat;

        GameObject parapetLeft = GameObject.CreatePrimitive(PrimitiveType.Cube);
        parapetLeft.name = "Parapeito_Esquerdo";
        parapetLeft.transform.SetParent(tower.transform, false);
        parapetLeft.transform.localPosition = new Vector3(-1.72f, 6.15f, 0f);
        parapetLeft.transform.localScale = new Vector3(0.15f, 0.90f, 3.4f);
        parapetLeft.GetComponent<MeshRenderer>().sharedMaterial = darkMat;

        // Friso de LED na frente do parapeito
        GameObject pTrim = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pTrim.name = "LED_Parapeito";
        pTrim.transform.SetParent(parapetFront.transform, false);
        pTrim.transform.localPosition = new Vector3(0f, 0.46f, -0.09f);
        pTrim.transform.localScale = new Vector3(1.02f, 0.08f, 0.12f);
        pTrim.GetComponent<MeshRenderer>().sharedMaterial = cyanMat;
        DestroyImmediate(pTrim.GetComponent<Collider>());

        // Placa Indicadora na Torre
        GameObject signObj = new GameObject("Placa_Torre");
        signObj.transform.SetParent(parapetFront.transform, false);
        signObj.transform.localPosition = new Vector3(0f, 0.05f, -0.10f);
        signObj.transform.localScale = Vector3.one * 0.045f;

        TextMesh tm = signObj.AddComponent<TextMesh>();
        tm.text = "[ TORRE DE OBSERVAÇÃO // SNIPER NEST ]";
        tm.fontSize = 22;
        tm.fontStyle = FontStyle.Bold;
        tm.alignment = TextAlignment.Center;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = cyanMat.color;

        // Cobertura Tática Superior
        GameObject roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
        roof.name = "Teto_Torre";
        roof.transform.SetParent(tower.transform, false);
        roof.transform.localPosition = new Vector3(0f, 8.4f, 0f);
        roof.transform.localScale = new Vector3(4.0f, 0.18f, 4.0f);
        roof.GetComponent<MeshRenderer>().sharedMaterial = darkMat;
    }

    private static void CreateEnemyEntranceGates(GameObject parent, Material darkMat, Material trimMat, Material yellowMat, Material cyanMat)
    {
        GameObject gatesGroup = new GameObject("Portoes_Incursao_Inimiga");
        gatesGroup.transform.SetParent(parent.transform, false);

        // Portão Alfa (Flanco Esquerdo)
        CreateSingleGate(gatesGroup, "Portao_Alfa", new Vector3(-10.0f, 0f, 32.0f), "PORTÃO ALFA // INCURSÃO", darkMat, trimMat, yellowMat);

        // Portão Bravo (Centro-Fundo)
        CreateSingleGate(gatesGroup, "Portao_Bravo", new Vector3(0.0f, 0f, 38.0f), "PORTÃO BRAVO // EIXO CENTRAL", darkMat, trimMat, yellowMat);

        // Portão Charlie (Flanco Leste perto da Torre)
        CreateSingleGate(gatesGroup, "Portao_Charlie", new Vector3(10.0f, 0f, 30.0f), "PORTÃO CHARLIE // FLANCO LESTE", darkMat, trimMat, yellowMat);
    }

    private static void CreateSingleGate(GameObject parent, string name, Vector3 pos, string label, Material darkMat, Material trimMat, Material yellowMat)
    {
        GameObject gate = new GameObject(name);
        gate.transform.SetParent(parent.transform, false);
        gate.transform.position = pos;

        // Coluna Esquerda
        GameObject colL = GameObject.CreatePrimitive(PrimitiveType.Cube);
        colL.name = "Pilar_Esq";
        colL.transform.SetParent(gate.transform, false);
        colL.transform.localPosition = new Vector3(-2.2f, 2.0f, 0f);
        colL.transform.localScale = new Vector3(0.40f, 4.0f, 0.40f);
        colL.GetComponent<MeshRenderer>().sharedMaterial = darkMat;

        // Coluna Direita
        GameObject colR = GameObject.CreatePrimitive(PrimitiveType.Cube);
        colR.name = "Pilar_Dir";
        colR.transform.SetParent(gate.transform, false);
        colR.transform.localPosition = new Vector3(2.2f, 2.0f, 0f);
        colR.transform.localScale = new Vector3(0.40f, 4.0f, 0.40f);
        colR.GetComponent<MeshRenderer>().sharedMaterial = darkMat;

        // Viga Superior (Lintel)
        GameObject lintel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        lintel.name = "Viga_Superior";
        lintel.transform.SetParent(gate.transform, false);
        lintel.transform.localPosition = new Vector3(0f, 4.0f, 0f);
        lintel.transform.localScale = new Vector3(4.8f, 0.45f, 0.45f);
        lintel.GetComponent<MeshRenderer>().sharedMaterial = trimMat;

        // Letreiro Luminoso do Portão
        GameObject signObj = new GameObject("Placa_Texto");
        signObj.transform.SetParent(lintel.transform, false);
        signObj.transform.localPosition = new Vector3(0f, 0.05f, -0.24f);
        signObj.transform.localScale = Vector3.one * 0.045f;

        TextMesh tm = signObj.AddComponent<TextMesh>();
        tm.text = $"[ {label} ]";
        tm.fontSize = 24;
        tm.fontStyle = FontStyle.Bold;
        tm.alignment = TextAlignment.Center;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = yellowMat.color;
    }

    private static void CreateAmmoCrate(GameObject parent, string name, Vector3 pos, Vector3 size, Material mat)
    {
        GameObject crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        crate.name = name;
        crate.transform.SetParent(parent.transform, false);
        crate.transform.position = pos;
        crate.transform.localScale = size;
        crate.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    private static Material CreateLitMaterial(string name, Color baseColor, float metallic, float smoothness)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material mat = new Material(shader);
        mat.name = name;
        mat.SetColor("_BaseColor", baseColor);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        return mat;
    }

    private static Material CreateUnlitMaterial(string name, Color emitColor)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");

        Material mat = new Material(shader);
        mat.name = name;
        mat.SetColor("_BaseColor", emitColor);
        return mat;
    }
}
