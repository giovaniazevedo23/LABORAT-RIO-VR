using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class TacticalCombatManager : MonoBehaviour
{
    public static TacticalCombatManager Instance { get; private set; }

    [Header("Sistema de 3 Ondas de Combate")]
    [Tooltip("Onda atual (1 a 3)")]
    public int currentWave = 1;

    [Tooltip("Quantidade máxima de ondas")]
    public const int MaxWaves = 3;

    [Header("Status da Onda Atual")]
    public int aliveSoldiersInWave = 0;
    public int totalWaveSoldiers = 5;
    public bool isWaveTransitioning = false;
    public bool isGameOver = false;
    public float currentWaveTimeRemaining = 75f;

    [Header("Controle de Disparos Inimigos (Otimização PICO 4)")]
    public int maxShotsPerWave = 35;
    public int currentWaveShotsFired = 0;

    // Estatísticas da Partida
    public int sessionTotalKills = 0;
    public int sessionTotalHeadshots = 0;
    public int sessionTotalSilver = 0;
    public int sessionTotalScore = 0;

    public bool CanEnemyShoot()
    {
        return currentWaveShotsFired < maxShotsPerWave;
    }

    public void RegisterEnemyShot()
    {
        currentWaveShotsFired++;
    }

    // Posições dos 3 Portões de Entrada Táticos (Alfa, Bravo, Charlie)
    private static readonly Vector3 GateAlfa = new Vector3(-10.0f, 0f, 32.0f);
    private static readonly Vector3 GateBravo = new Vector3(0.0f, 0f, 38.0f);
    private static readonly Vector3 GateCharlie = new Vector3(10.0f, 0f, 30.0f);

    // Posições táticas na Torre de Observação
    public static readonly Vector3 TowerSniperPos1 = new Vector3(11.5f, 5.6f, 24.0f);
    public static readonly Vector3 TowerSniperPos2 = new Vector3(10.2f, 5.6f, 25.5f);

    // 15 Posições táticas organizadas nas 3 pistas balísticas do laboratório
    private static readonly Vector3[] spawnLocations = new Vector3[]
    {
        // 0-4: Posições da Onda 1 (5 soldados)
        new Vector3(0.0f, 0f, 13.5f),    // 0: Pista Central (13.5m)
        new Vector3(-5.5f, 0f, 12.0f),   // 1: Pista Esquerda (12m)
        new Vector3(5.5f, 0f, 12.0f),    // 2: Pista Direita (12m)
        new Vector3(-2.0f, 0f, 18.0f),   // 3: Pista Centro-Esquerda (18m)
        new Vector3(2.0f, 0f, 18.0f),    // 4: Pista Centro-Direita (18m)

        // 5-9: Reforços da Onda 2 (duplicando para 10 soldados)
        new Vector3(-5.5f, 0f, 22.0f),   // 5: Pista Esquerda (22m)
        new Vector3(0.0f, 0f, 24.0f),    // 6: Pista Central (24m)
        new Vector3(5.5f, 0f, 22.0f),    // 7: Pista Direita (22m)
        new Vector3(-3.5f, 0f, 26.0f),   // 8: Pista Centro-Esquerda recuada (26m)
        new Vector3(3.5f, 0f, 26.0f),    // 9: Pista Centro-Direita recuada (26m)

        // 10-14: Ataque massivo da Onda 3 (triplicando para 15 soldados)
        new Vector3(0.0f, 0f, 11.0f),    // 10: Incursão rápida frontal centro (11m)
        new Vector3(-4.5f, 0f, 14.0f),   // 11: Incursão frontal esquerda (14m)
        new Vector3(4.5f, 0f, 14.0f),    // 12: Incursão frontal direita (14m)
        new Vector3(-6.5f, 0f, 28.0f),   // 13: Retaguarda esquerda (28m)
        new Vector3(6.5f, 0f, 28.0f)     // 14: Retaguarda direita (28m)
    };

    private void Awake()
    {
        Destroy(gameObject);
    }

    private void Start()
    {
        Destroy(gameObject);
    }

    private void Update()
    {
        if (!Application.isPlaying || isGameOver || isWaveTransitioning) return;

        if (currentWaveTimeRemaining > 0f)
        {
            currentWaveTimeRemaining -= Time.deltaTime;
            if (currentWaveTimeRemaining <= 0f)
            {
                currentWaveTimeRemaining = 0f;
                OnWaveTimerExpired();
            }
        }
    }

    private void OnEnable()
    {
        TacticalSoldier.OnSoldierKilled += HandleSoldierKilled;
    }

    private void OnDisable()
    {
        TacticalSoldier.OnSoldierKilled -= HandleSoldierKilled;
    }

    public void StartNewGame()
    {
        currentWave = 1;
        sessionTotalKills = 0;
        sessionTotalHeadshots = 0;
        sessionTotalSilver = 0;
        sessionTotalScore = 0;
        isGameOver = false;
        isWaveTransitioning = false;

        ProjectileLauncher.TotalShotsFired = 0;

        StartCoroutine(LaunchWaveRoutine(1));
    }

    public void StartWave(int wave)
    {
        StartCoroutine(LaunchWaveRoutine(wave));
    }

    private IEnumerator LaunchWaveRoutine(int wave)
    {
        isWaveTransitioning = true;
        currentWave = wave;

        // Limpa soldados existentes apenas no início do jogo (Onda 1)
        if (wave == 1)
        {
            ClearAllSoldiers();
        }

        int soldierCount;
        float waveDuration;
        string bannerTitle;
        string bannerSub;

        if (wave == 1)
        {
            soldierCount = 5;
            maxShotsPerWave = 30;
            currentWaveShotsFired = 0;
            waveDuration = 75f;
            bannerTitle = "⚔ ONDA 1 DE 3: ESQUADRÃO DE RECONHECIMENTO";
            bannerSub = "5 SOLDADOS INIMIGOS DETECTADOS - ABRA FOGO!";
            totalWaveSoldiers = soldierCount;
            aliveSoldiersInWave = soldierCount;
        }
        else if (wave == 2)
        {
            soldierCount = 10; // DUPLICADO!
            soldierCount = 10;
            maxShotsPerWave = 35;
            currentWaveShotsFired = 0;
            waveDuration = 90f;
            bannerTitle = "⭐ ONDA 2 DE 3: REFORÇOS DUPLICADOS (+10)";
            bannerSub = "10 NOVOS SOLDADOS AVANÇANDO! OS RESTANTES CONTINUAM NO CAMPO!";
            bannerTitle = "⭐ ONDA 2 DE 3: INTENSIFICAÇÃO & ATIRADOR NA TORRE";
            bannerSub = "10 NOVOS SOLDADOS AVANÇANDO (INCLUINDO SNIPER NA TORRE ELEVADA)!";
            totalWaveSoldiers += soldierCount;
            aliveSoldiersInWave += soldierCount;
        }
        else
        {
            soldierCount = 15; // TRIPLICADO!
            soldierCount = 15;
            maxShotsPerWave = 40;
            currentWaveShotsFired = 0;
            waveDuration = 120f;
            bannerTitle = "🚨 ONDA 3 DE 3: ASSALTO MASSIVO TRIPLICADO (+15)";
            bannerSub = "15 SOLDADOS TÁTICOS EM ATAQUE TOTAL - SOBREVIVA E VENÇA!";
            bannerTitle = "🚨 ONDA 3 DE 3: BATALHA FINAL & ASSALTO AEROTRANSPORTADO";
            bannerSub = "15 SOLDADOS TÁTICOS (SOLO, TORRE E PARAQUEDAS)! SOBREVIVA E VENÇA!";
            totalWaveSoldiers += soldierCount;
            aliveSoldiersInWave += soldierCount;
        }

        currentWaveTimeRemaining = waveDuration;

        // Notifica HUD sobre a nova onda
        if (TacticalVisorHUD.Instance != null)
        {
            TacticalVisorHUD.Instance.NotifyWaveStarted(wave, aliveSoldiersInWave, waveDuration);
            TacticalVisorHUD.Instance.ShowCombatBanner(bannerTitle, bannerSub, 3.8f);
        }

        yield return new WaitForSeconds(1.0f);

        // Instancia os soldados estrategicamente conforme o design da onda
        if (wave == 1)
        {
            // Onda 1: 5 soldados no solo avançando pelos 3 portões
            Vector3[] wave1Positions = {
                GateAlfa + new Vector3(1f, 0f, -4f),
                GateBravo + new Vector3(0f, 0f, -6f),
                GateCharlie + new Vector3(-1f, 0f, -5f),
                new Vector3(-3.5f, 0f, 16.0f),
                new Vector3(3.5f, 0f, 16.0f)
            };

            for (int i = 0; i < 5; i++)
            {
                SpawnSoldier(gameObject, $"Soldado_Onda1_{i + 1}", wave1Positions[i], 100f, 100, true, i % 2, false, false);
                yield return new WaitForSeconds(0.12f);
            }
        }
        else if (wave == 2)
        {
            // Onda 2: 9 soldados no solo + 1 Atirador de Elite na Torre de Observação
            Vector3[] wave2Ground = {
                GateAlfa + new Vector3(0f, 0f, -2f),
                GateAlfa + new Vector3(2f, 0f, -4f),
                GateBravo + new Vector3(-2f, 0f, -3f),
                GateBravo + new Vector3(2f, 0f, -3f),
                GateCharlie + new Vector3(-1f, 0f, -3f),
                new Vector3(-5.5f, 0f, 18.0f),
                new Vector3(0.0f, 0f, 20.0f),
                new Vector3(5.5f, 0f, 18.0f),
                new Vector3(-2.0f, 0f, 23.0f)
            };

            for (int i = 0; i < 9; i++)
            {
                SpawnSoldier(gameObject, $"Soldado_Onda2_{i + 1}", wave2Ground[i], 100f, 120, true, i % 2, false, false);
                yield return new WaitForSeconds(0.10f);
            }

            // Atirador de Elite na Torre de Observação (+5.6m)
            SpawnSoldier(gameObject, "Sniper_Torre_Onda2", TowerSniperPos1, 100f, 250, false, 0, true, false);
        }
        else
        {
            // Onda 3: 9 soldados no solo + 2 atiradores na Torre + 4 paraquedistas descendo dos céus!
            Vector3[] wave3Ground = {
                GateAlfa + new Vector3(1f, 0f, -1f),
                GateAlfa + new Vector3(-1f, 0f, -3f),
                GateBravo + new Vector3(0f, 0f, -2f),
                GateBravo + new Vector3(-2.5f, 0f, -4f),
                GateBravo + new Vector3(2.5f, 0f, -4f),
                GateCharlie + new Vector3(0f, 0f, -2f),
                new Vector3(-6.0f, 0f, 15.0f),
                new Vector3(0.0f, 0f, 16.0f),
                new Vector3(6.0f, 0f, 15.0f)
            };

            for (int i = 0; i < 9; i++)
            {
                SpawnSoldier(gameObject, $"Soldado_Onda3_{i + 1}", wave3Ground[i], 100f, 150, true, i % 2, false, false);
                yield return new WaitForSeconds(0.08f);
            }

            // 2 Atiradores na Torre de Observação
            SpawnSoldier(gameObject, "Sniper_Torre_Onda3_Alfa", TowerSniperPos1, 100f, 300, false, 0, true, false);
            SpawnSoldier(gameObject, "Sniper_Torre_Onda3_Bravo", TowerSniperPos2, 100f, 300, false, 1, true, false);

            // 4 Soldados Aerotransportados (Descendo de Paraquedas!)
            Vector3[] airDrops = {
                new Vector3(-4.5f, 16.0f, 18.0f),
                new Vector3(4.5f, 16.0f, 19.5f),
                new Vector3(-1.8f, 16.0f, 23.0f),
                new Vector3(1.8f, 16.0f, 24.5f)
            };

            for (int p = 0; p < 4; p++)
            {
                SpawnSoldier(gameObject, $"Paraquedista_Onda3_{p + 1}", airDrops[p], 120f, 250, true, p % 2, false, true);
                yield return new WaitForSeconds(0.15f);
            }
        }

        isWaveTransitioning = false;
        Debug.Log($"[TacticalCombatManager] Onda {wave} implantada! Total de inimigos ativos: {aliveSoldiersInWave}");
    }

    public void OnWaveTimerExpired()
    {
        if (isGameOver || isWaveTransitioning) return;

        if (currentWave < MaxWaves)
        {
            StartCoroutine(WaveTimeoutTransitionRoutine());
        }
        else
        {
            // Fim da Onda 3
            TriggerEndGame(aliveSoldiersInWave == 0);
        }
    }

    private IEnumerator WaveTimeoutTransitionRoutine()
    {
        isWaveTransitioning = true;
        int nextWave = currentWave + 1;
        int newCount = (nextWave == 2) ? 10 : 15;

        string title = $"⚠️ TEMPO DA ONDA {currentWave} ESGOTADO!";
        string sub = $"REFORÇOS DA ONDA {nextWave} CHEGANDO (+{newCount} SOLDADOS)! OS RESTANTES CONTINUAM AVANÇANDO!";

        if (TacticalVisorHUD.Instance != null)
        {
            TacticalVisorHUD.Instance.ShowCombatBanner(title, sub, 3.8f);
        }

        yield return new WaitForSeconds(4.0f);
        StartCoroutine(LaunchWaveRoutine(nextWave));
    }

    private void HandleSoldierKilled(string soldierId, int score, bool isHeadshot)
    {
        if (!Application.isPlaying || isGameOver) return;

        sessionTotalKills++;
        if (isHeadshot) sessionTotalHeadshots++;
        int silverGain = isHeadshot ? 100 : 50;
        sessionTotalSilver += silverGain;
        sessionTotalScore += score;

        aliveSoldiersInWave = Mathf.Max(0, aliveSoldiersInWave - 1);

        if (TacticalVisorHUD.Instance != null)
        {
            TacticalVisorHUD.Instance.UpdateWaveProgress(aliveSoldiersInWave, totalWaveSoldiers);
        }

        // Verifica se todos os soldados da onda atual foram eliminados
        if (aliveSoldiersInWave <= 0 && !isWaveTransitioning)
        {
            if (currentWave < MaxWaves)
            {
                StartCoroutine(WaveCompletedTransitionRoutine());
            }
            else
            {
                // Concluiu com sucesso as 3 ondas!
                TriggerEndGame(true);
            }
        }
    }

    private IEnumerator WaveCompletedTransitionRoutine()
    {
        isWaveTransitioning = true;
        int completedWave = currentWave;
        int nextWave = completedWave + 1;
        int nextCount = (nextWave == 2) ? 10 : 15;

        string title = $"🏆 ONDA {completedWave} CONCLUÍDA COM SUCESSO!";
        string sub = $"PREPARE-SE PARA A ONDA {nextWave} ({nextCount} SOLDADOS INIMIGOS)!";

        if (TacticalVisorHUD.Instance != null)
        {
            TacticalVisorHUD.Instance.ShowCombatBanner(title, sub, 4.0f);
        }

        yield return new WaitForSeconds(4.2f);

        StartCoroutine(LaunchWaveRoutine(nextWave));
    }

    public void TriggerEndGame(bool victory)
    {
        if (isGameOver) return;
        isGameOver = true;

        if (TacticalVisorHUD.Instance != null)
        {
            TacticalVisorHUD.Instance.ShowEndGamePanel(victory, sessionTotalKills, sessionTotalHeadshots, sessionTotalSilver, sessionTotalScore);
        }
    }

    public void ClearAllSoldiers()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var child = transform.GetChild(i);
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
    }

    [ContextMenu("Construir Esquadrão Inicial (Onda 1)")]
    public void BuildSquadMenu()
    {
        BuildCombatSquad();
    }

    public static GameObject BuildCombatSquad()
    {
        GameObject root = GameObject.Find("Esquadrao_Soldados_Inimigos");
        if (root == null)
        {
            root = new GameObject("Esquadrao_Soldados_Inimigos");
            root.transform.position = Vector3.zero;
        }

        var mgr = root.GetComponent<TacticalCombatManager>();
        if (mgr == null) mgr = root.AddComponent<TacticalCombatManager>();

        mgr.ClearAllSoldiers();

        // 1. Soldado 1 (Centro frontal avançando)
        SpawnSoldier(root, "Soldado_Frontal_Centro", new Vector3(0.5f, 0f, 13.5f), 100f, 100, true, 0);
        // 5 Soldados da Onda 1 distribuídos pelas entradas táticas
        SpawnSoldier(root, "Soldado_Frontal_Centro", new Vector3(0.0f, 0f, 13.5f), 100f, 100, true, 0, false, false);
        SpawnSoldier(root, "Soldado_Flanco_Esquerdo", new Vector3(-5.5f, 0f, 12.0f), 100f, 100, true, 1, false, false);
        SpawnSoldier(root, "Soldado_Flanco_Direito", new Vector3(5.5f, 0f, 12.0f), 100f, 100, true, 0, false, false);
        SpawnSoldier(root, "Soldado_Apoio_Esq", new Vector3(-2.5f, 0f, 18.0f), 100f, 150, true, 1, false, false);
        SpawnSoldier(root, "Soldado_Apoio_Dir", new Vector3(2.5f, 0f, 18.0f), 100f, 150, true, 0, false, false);

        // 2. Soldado 2 (Flanco Esquerdo)
        SpawnSoldier(root, "Soldado_Flanco_Esquerdo", new Vector3(-5.8f, 0f, 11.5f), 100f, 100, false, 1);

        // 3. Soldado 3 (Flanco Direito)
        SpawnSoldier(root, "Soldado_Flanco_Direito", new Vector3(6.2f, 0f, 13.0f), 100f, 100, true, 0);

        // 4. Soldado 4 (Fundo Ruínas)
        SpawnSoldier(root, "Soldado_Fundo_Apoio", new Vector3(-1.8f, 0f, 21.0f), 100f, 150, true, 1);

        // 5. Atirador de Elite na Torre (+8m)
        SpawnSoldier(root, "Atirador_Torre_Observacao", new Vector3(12.5f, 8.0f, 28.0f), 100f, 250, false, 0);

        Debug.Log("[TacticalCombatManager] Onda 1 implantada com sucesso no editor!");
        return root;
    }

    private static GameObject SpawnSoldier(GameObject parent, string name, Vector3 pos, float hp, int score, bool advance, int faceVar, bool isSniper = false, bool isParatrooper = false)
    {
        GameObject soldierObj = new GameObject(name);
        soldierObj.transform.SetParent(parent.transform, false);
        soldierObj.transform.position = pos;
        soldierObj.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

        TacticalSoldier ts = soldierObj.AddComponent<TacticalSoldier>();
        ts.soldierId = name;
        ts.maxHealth = hp;
        ts.currentHealth = hp;
        ts.scoreReward = score;
        ts.isAdvancing = advance;
        ts.faceVariant = faceVar;
        ts.isTowerSniper = isSniper;

        if (isParatrooper)
        {
            ts.DeployWithParachute(pos);
        }

        return soldierObj;
    }
}
