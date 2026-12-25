using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

[InitializeOnLoad]
public class LabVR_AutoSetup
{
    static LabVR_AutoSetup()
    {
        EditorApplication.delayCall += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
            {
                ExecuteSetup();
            }
        };
    }

    [MenuItem("Laboratório VR/Montar Sandbox de Astronomia & Astrofísica N-Corpos")]
    [MenuItem("Laboratório VR/Configurar Óculos VR Smartphone (RK3PLUS Split-Screen)")]
    public static void ExecuteSetup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        var scene = EditorSceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(scene.path) || !scene.path.Contains("ArenaPrincipal"))
        {
            scene = EditorSceneManager.OpenScene("Assets/Scenes/ArenaPrincipal.unity");
        }

        Debug.Log("[LabVR_AutoSetup] Purgando elementos antigos e montando o COSMOS VR puro...");

        // 1. Limpeza total de qualquer objeto, painel, arma, linha ou estrutura do jogo antigo
        PurgeAllNonCosmosObjectsInScene(scene);

        // 2. Corrige EventSystem
        FixEventSystem();

        // 3. Configura Viajante Espacial VR (RK3PLUS Split-Screen + Giroscópio 360° + Voo 3D Gamepad)
        MobileVRRig mobileRig = SetupSpaceTravelerVRRig();

        // 4. Constrói a Esfera Celeste 360° com Estrelas e 9 Constelações Reais de Alta Visibilidade
        CosmicSkyConstellations.BuildCosmicSky();

        // 5. Constrói o Simulador Gravitacional Newtoniano de N-Corpos com Sol, Terra, Lua, todos os Planetas e Planetas Anões
        SetupCosmicNBodySimulator();

        // 6. Constrói o Sistema de Explicação Implícita por Interferência (sem painéis fixos bloqueando a tela!)
        Transform headTarget = (mobileRig != null && mobileRig.headPivot != null)
            ? mobileRig.headPivot
            : (Camera.main != null ? Camera.main.transform : null);
        CosmicSandboxHUD.BuildCosmicHUD(headTarget);

        // 7. Segunda varredura para garantir 0 objetos órfãos
        PurgeAllNonCosmosObjectsInScene(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[LabVR_AutoSetup] COSMOS VR configurado com visão 100% limpa, constelações nítidas e Sistema Solar com planetas anões!");
    }

    private static void PurgeAllNonCosmosObjectsInScene(UnityEngine.SceneManagement.Scene scene)
    {
        string[] allowedRootNames = {
            "MobileVR_Rig",
            "XR Origin (XR Rig)",
            "Domo_Celeste_360",
            "Simulador_Astrofisico_NCorpos",
            "Visor_Cosmico_Astronomia",
            "EventSystem",
            "Directional Light"
        };

        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = roots.Length - 1; i >= 0; i--)
        {
            GameObject r = roots[i];
            if (r == null) continue;

            bool isAllowed = false;
            foreach (var allowed in allowedRootNames)
            {
                if (r.name.Equals(allowed, System.StringComparison.OrdinalIgnoreCase))
                {
                    isAllowed = true;
                    break;
                }
            }

            if (!isAllowed)
            {
                Object.DestroyImmediate(r);
            }
        }

        // Limpa filhos antigos dentro do MobileVR_Rig (controladores de tiro, armas, linhas de trajetória, canvases antigos)
        GameObject rigObj = GameObject.Find("MobileVR_Rig");
        if (rigObj == null) rigObj = GameObject.Find("XR Origin (XR Rig)");
        if (rigObj != null)
        {
            // Remove componentes do jogo antigo que possam estar presos no objeto raiz
            var oldBuilder = rigObj.GetComponent<LabVR_HUDBuilder>();
            if (oldBuilder != null) Object.DestroyImmediate(oldBuilder);
            var oldLauncher = rigObj.GetComponent<ProjectileLauncher>();
            if (oldLauncher != null) Object.DestroyImmediate(oldLauncher);
            var oldPred = rigObj.GetComponent<TrajectoryPredictor>();
            if (oldPred != null) Object.DestroyImmediate(oldPred);
            var oldLr = rigObj.GetComponent<LineRenderer>();
            if (oldLr != null) Object.DestroyImmediate(oldLr);

            var allChildren = rigObj.GetComponentsInChildren<Transform>(true);
            for (int i = allChildren.Length - 1; i >= 0; i--)
            {
                Transform child = allChildren[i];
                if (child == null || child == rigObj.transform) continue;

                string n = child.name;
                bool keep = n == "MobileVR_Head" ||
                            n == "Camera_LeftEye" ||
                            n == "Camera_RightEye" ||
                            n == "Main Camera" ||
                            n == "GazeReticle_3D" ||
                            n == "Ring" ||
                            n == "CenterDot" ||
                            n == "Visor_Cosmico_Astronomia" ||
                            n == "Legenda_Olhar_Astro" ||
                            n == "Explicacao_Contextual_Interferencia" ||
                            n == "Barra_Inferior_UniverseSandbox";

                if (!keep)
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }
        }
    }

    private static void FixEventSystem()
    {
        var eventSystem = Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
        if (eventSystem != null)
        {
            var inputSystemModule = eventSystem.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            if (inputSystemModule != null)
            {
                inputSystemModule.enabled = true;
            }

            var xrModule = eventSystem.GetComponent<XRUIInputModule>();
            if (xrModule != null)
            {
                xrModule.enabled = false;
            }
        }
    }

    private static MobileVRRig SetupSpaceTravelerVRRig()
    {
        GameObject rigObj = GameObject.Find("MobileVR_Rig");
        if (rigObj == null)
        {
            var oldOrigin = GameObject.Find("XR Origin (XR Rig)");
            if (oldOrigin != null)
            {
                rigObj = oldOrigin;
                rigObj.name = "MobileVR_Rig";
            }
            else
            {
                rigObj = new GameObject("MobileVR_Rig");
            }
        }

        // Posiciona o viajante para enquadrar o Sol em escala imponente e os planetas com nitidez
        rigObj.transform.position = new Vector3(0f, 13.5f, -33.0f);
        rigObj.transform.rotation = Quaternion.identity;

        var mobileRig = rigObj.GetComponent<MobileVRRig>();
        if (mobileRig == null) mobileRig = rigObj.AddComponent<MobileVRRig>();

        mobileRig.SetupRigHierarchy();
        mobileRig.ApplyStereoMode(true); // Tela Dividida Estereoscópica VR (2 Olhos) por padrão!

        Camera cam = Camera.main;
        if (cam != null)
        {
            var ph = cam.GetComponent<PlayerHealth>();
            if (ph != null) Object.DestroyImmediate(ph);
            var aim = cam.GetComponent<PCAimController>();
            if (aim != null) Object.DestroyImmediate(aim);
            var pred = cam.GetComponent<TrajectoryPredictor>();
            if (pred != null) Object.DestroyImmediate(pred);
            var lr = cam.GetComponent<LineRenderer>();
            if (lr != null) Object.DestroyImmediate(lr);
        }

        return mobileRig;
    }

    private static void SetupCosmicNBodySimulator()
    {
        GameObject simObj = GameObject.Find("Simulador_Astrofisico_NCorpos");
        if (simObj != null)
        {
            Object.DestroyImmediate(simObj);
        }

        simObj = new GameObject("Simulador_Astrofisico_NCorpos");
        var sim = simObj.AddComponent<CosmicNBodySimulator>();
        sim.LoadScenario(CosmicScenarioPreset.Scenario1_SunEarthMoon);
    }
}
