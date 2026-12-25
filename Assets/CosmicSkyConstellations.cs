using UnityEngine;

/// <summary>
/// Constrói o fundo espacial profundo e limpo em 360° (esfera celeste ampla de raio 320u
/// compatível com o Sistema Solar em escala proporcional real, com estrelas espectrais nítidas).
/// </summary>
public class CosmicSkyConstellations : MonoBehaviour
{
    public static CosmicSkyConstellations Instance { get; private set; }

    public bool constellationsVisible = false;
    public Transform constellationsRoot;
    public Transform starfieldRoot;

    private const float CelestialSphereRadius = 320f;

    private void Awake()
    {
        Instance = this;
        PurgeConstellationsIfPresent();
    }

    private void Start()
    {
        PurgeConstellationsIfPresent();
    }

    private void PurgeConstellationsIfPresent()
    {
        if (constellationsRoot != null)
        {
            if (Application.isPlaying) Destroy(constellationsRoot.gameObject);
            else DestroyImmediate(constellationsRoot.gameObject);
        }

        Transform oldConst = transform.Find("Constelacoes_Reais_3D");
        if (oldConst != null)
        {
            if (Application.isPlaying) Destroy(oldConst.gameObject);
            else DestroyImmediate(oldConst.gameObject);
        }
    }

    public static CosmicSkyConstellations BuildCosmicSky()
    {
        GameObject skyRoot = GameObject.Find("Domo_Celeste_360");
        if (skyRoot != null)
        {
            DestroyImmediate(skyRoot);
        }

        skyRoot = new GameObject("Domo_Celeste_360");
        var sky = skyRoot.AddComponent<CosmicSkyConstellations>();
        sky.GenerateDeepSpaceEnvironment();
        sky.GenerateBackgroundStarfield(520);
        return sky;
    }

    public void GenerateDeepSpaceEnvironment()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.16f, 0.18f, 0.25f);
        RenderSettings.fog = false;

        Color deepCosmos = new Color(0.008f, 0.012f, 0.032f, 1f);
        Camera[] allCams = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var cam in allCams)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = deepCosmos;
            cam.farClipPlane = 950f;
        }

        Light[] lights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var l in lights)
        {
            if (l.type == LightType.Directional)
            {
                l.intensity = 0.28f;
                l.color = new Color(0.76f, 0.84f, 1.0f);
            }
        }
    }

    private void GenerateBackgroundStarfield(int starCount)
    {
        GameObject sfObj = new GameObject("Campo_Estelar_360");
        sfObj.transform.SetParent(transform, false);
        starfieldRoot = sfObj.transform;

        Shader s = Shader.Find("Universal Render Pipeline/Unlit");
        if (s == null) s = Shader.Find("Sprites/Default");

        Color[] spectralColors = new Color[]
        {
            new Color(0.68f, 0.84f, 1.0f),
            new Color(0.96f, 0.96f, 0.94f),
            new Color(1.0f, 0.90f, 0.70f),
            new Color(1.0f, 0.74f, 0.52f),
            new Color(0.80f, 0.88f, 1.0f)
        };

        Material[] mats = new Material[spectralColors.Length];
        for (int i = 0; i < spectralColors.Length; i++)
        {
            mats[i] = new Material(s);
            mats[i].color = spectralColors[i];
            if (mats[i].HasProperty("_BaseColor")) mats[i].SetColor("_BaseColor", spectralColors[i]);
        }

        Random.InitState(42);
        for (int i = 0; i < starCount; i++)
        {
            Vector3 dir = Random.onUnitSphere;
            float dist = (CelestialSphereRadius + 40f) + Random.Range(-15f, 35f);
            float size = Random.Range(0.32f, 0.92f);

            GameObject star = GameObject.CreatePrimitive(PrimitiveType.Quad);
            star.name = $"BgStar_{i}";
            star.transform.SetParent(starfieldRoot, false);
            star.transform.position = dir * dist;
            star.transform.rotation = Quaternion.LookRotation(dir);
            star.transform.localScale = Vector3.one * size;

            var col = star.GetComponent<Collider>();
            if (col != null) DestroyImmediate(col);

            star.GetComponent<MeshRenderer>().sharedMaterial = mats[i % mats.Length];
        }
    }

    public void GenerateAllConstellations()
    {
        PurgeConstellationsIfPresent();
    }

    public void ToggleConstellations()
    {
        PurgeConstellationsIfPresent();
    }
}
