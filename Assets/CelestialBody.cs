using System.Collections.Generic;
using UnityEngine;
using TMPro;

public enum CelestialBodyType
{
    Star,
    RockyPlanet,
    DwarfPlanet,
    IceGiant,
    GasGiant,
    Moon,
    NeutronStar,
    BlackHole,
    SupernovaNebula,
    Debris
}

public enum MassEvolutionRegime
{
    Nominal = 0,
    ModerateIncrease = 1,
    SevereChaos = 2,
    ExtremeMass = 3,
    DegenerateRocky = 4,
    BrownDwarf = 5,
    RedDwarfStar = 6
}

public struct PlanetMassEvolutionSpec
{
    public string compositionClass;
    public float severeChaosMult;
    public bool canIgniteWithHHe;
    public float brownDwarfMult;
    public float redDwarfMult;
    public string msgModerate;
    public string msgSevere;
    public string msgExtreme;
}

public enum PlanetVisualProfile
{
    Generic,
    Sun,
    Mercury,
    Venus,
    Earth,
    Mars,
    Jupiter,
    Saturn,
    Uranus,
    Neptune,
    Pluto,
    NeutronStar,
    BlackHole,
    WhiteDwarf,
    RedGiant,
    BlueSupergiant,
    RedDwarf,
    Moon,
    Asteroid,
    Comet,
    RoguePlanet
}

public enum ClimateState
{
    NotApplicable,
    FrozenSnowball,
    ColdTundra,
    HabitableLiquid,
    WarmArid,
    RunawayGreenhouse,
    MoltenMagma
}

/// <summary>
/// Corpo Celeste Científico do COSMOS VR (Tabela 3.3 NSSDC):
/// - Textura Blue Marble 512x256 realista para a Terra (continentes reconhecíveis, oceanos profundos, nuvens suaves e zero "bola d'água").
/// - Sem anel de seleção artificial ao redor de planetas (evita confusão visual com anéis planetários).
/// - Modelo Climático e de Habitabilidade em tempo real (Temperatura °C/K, Efeito Estufa ajustável, Zona Habitável e análise de Vida).
/// - Vetores 3D de Atração Gravitacional (Fg com ponta de seta 3D laranja) + Velocidade Orbital (v verde) + Feixe de Atração Gravitacional direta.
/// </summary>
public class CelestialBody : MonoBehaviour
{
    [Header("Identificação & Dados Reais (NSSDC — Tabela 3.3)")]
    public string bodyName = "Terra";
    public CelestialBodyType bodyType = CelestialBodyType.RockyPlanet;
    public PlanetVisualProfile visualProfile = PlanetVisualProfile.Generic;
    public string astronomicalInfo = "3º planeta do Sistema Solar.";
    public string chemicalComposition = "Silicatos, Ferro-Níquel, Água (H2O) e Atmosfera de Nitrogênio/Oxigênio.";
    public CelestialBody parentOrbitBody;

    public float nssdcMassEarth = 1.0f;
    public float nssdcRadiusEarth = 1.0f;
    public float nssdcFlattening = 0.0034f;
    public float baseVisualRadius = 0.72f;
    public float initialMass = 1.0f;
    public float baselineTempK = 288f;

    [Header("Física Newtoniana")]
    public float mass = 1.0f;
    public float radius = 0.72f;
    public Vector3 velocity = Vector3.zero;
    public Vector3 acceleration = Vector3.zero;
    public float netGravitationalForce = 0f;

    [Header("Diagnóstico Gravitacional N-Corpos (Tempo Real)")]
    public CelestialBody dominantAttractor;
    public float dominantForceMag = 0f;
    public float totalPairwiseForceMag = 0f;
    public float dominanceRatio = 1f;
    public bool isPerturbed = false;
    public bool isEscapingSystem = false;
    public bool isMultiBodyUnstable = false;
    public bool isCapturedByNonSun = false;
    public float perturbationSeverity = 0f;
    public string dynamicalStateLabel = "Ligada Estável";

    [Header("Rotação e Órbita")]
    [Range(0f, 180f)]
    public float axialTilt = 23.5f;
    public float rotationSpeed = 16f;
    public float initialOrbitRadius = 21.5f;
    public float orbitalInclinationDeg = 0f;
    public bool isEscapingAfterSupernova = false;

    [Header("Propriedades Estelares")]
    [Range(0.05f, 20f)]
    public float stellarLuminosity = 1.0f;
    public float starTemperatureK = 5778f;
    public bool isUnstableSupergiant = false;

    [Header("Clima Planetário, Efeito Estufa & Habitabilidade (Vida)")]
    [Range(0f, 100f)]
    public float waterPercentage = 71f;
    public float surfaceTempK = 288f;
    public float equilibriumTempK = 288f;
    public float greenhouseOffsetK = 0f; // Ajuste experimental do efeito estufa (-80 K a +360 K)
    public float albedo = 0.30f;
    public float incidentSolarFlux = 1361f;
    public float cataclysmicHeatBonusK = 0f;
    public ClimateState climateState = ClimateState.HabitableLiquid;
    public bool isHabitableForLife = true;
    public string habitabilityStatusLabel = "Vida Favorável (Água Líquida)";

    [Header("Referências Visuais")]
    public Transform tiltPivotTransform;
    public Transform visualMeshTransform;
    public MeshRenderer surfaceRenderer;
    public Transform atmosphereTransform;
    public Transform ringTransform;
    public Transform coronaRootTransform;
    public Transform einsteinLensTransform;
    public Transform habitableZoneTransform;
    public TextMeshPro habitableZoneLabel;
    public Transform cometTailTransform;
    public Transform accretionDiskTransform;
    public Transform relativisticJetsTransform;
    public Light starLight;
    public LineRenderer orbitTrail;
    public LineRenderer fullOrbitGuideRing;

    // Vetores 3D de Força Gravitacional (Fg) e Velocidade (v) + Pontas de Seta 3D + Feixe de Atração
    public LineRenderer forceVectorLine;
    public Transform forceArrowHead;
    public LineRenderer velocityVectorLine;
    public Transform velocityArrowHead;
    public LineRenderer attractionTetherLine;
    public bool showVectors = true;
    public TextMeshPro floatingLabel;
    public int massEvolutionTier = 0;

    private readonly List<Vector3> trailPoints = new List<Vector3>(180);
    private float nextTrailRecordTime = 0f;
    private const int MaxTrailPoints = 160;

    private Texture2D dynamicSurfaceTex;
    private Material surfaceMat;
    private Color baseDryColor = new Color(0.55f, 0.42f, 0.28f);
    private Color baseSecondaryColor = new Color(0.22f, 0.52f, 0.24f);
    private Color orbitGuideTint = new Color(0.45f, 0.72f, 0.95f, 0.26f);
    private int lastClimateVisualMode = 0; // -2=Snowball, -1=Cold, 0=Habitable, 1=Arid, 2=Greenhouse, 3=Magma
    private float lastRenderedLuminosity = -1f;
    private float nextAllowedTextureRefreshTime = 0f;
    private float noiseSeedOffset = 0f;

    private static Material cachedDebrisMaterial;
    private static Material cachedForceArrowMat;
    private static Material cachedVelArrowMat;
    private static Texture2D cachedCoronaTexture;
    private static Texture2D cachedAccretionTexture;
    private static Texture2D cachedHabitableZoneTexture;
    private static Mesh cachedRingMesh;
    private static Mesh cachedAccretionMesh;
    private static Mesh cachedHabitableZoneMesh;
    private static Mesh cachedArrowConeMesh;

    public float SurfaceTempCelsius => surfaceTempK - 273.15f;

    public static float ComputeProportionalVisualRadius(float nssdcRadiusEarth, CelestialBodyType type, bool isSinglePlanetFocus = false)
    {
        if (type == CelestialBodyType.Star)
            return isSinglePlanetFocus ? 5.2f : 7.0f;
        if (type == CelestialBodyType.NeutronStar)
            return 0.78f;
        if (type == CelestialBodyType.BlackHole)
            return isSinglePlanetFocus ? 1.8f : 2.3f;
        if (type == CelestialBodyType.SupernovaNebula)
            return 6.5f;
        if (type == CelestialBodyType.Debris)
            return 0.16f;
        if (type == CelestialBodyType.Moon)
            return Mathf.Clamp(0.44f * Mathf.Pow(Mathf.Max(nssdcRadiusEarth, 0.10f), 0.72f), 0.24f, 0.45f);

        float earthBase = isSinglePlanetFocus ? 1.10f : 0.78f;
        float r = earthBase * Mathf.Pow(Mathf.Max(nssdcRadiusEarth, 0.08f), 0.68f);
        return Mathf.Clamp(r, 0.24f, 4.1f);
    }

    public void InitializeVisuals(Color primaryColor, Color secondaryColor, bool hasRings = false, Color? customOrbitTint = null)
    {
        baseDryColor = primaryColor;
        baseSecondaryColor = secondaryColor;
        if (customOrbitTint.HasValue) orbitGuideTint = customOrbitTint.Value;
        noiseSeedOffset = (Mathf.Abs(bodyName.GetHashCode()) % 197) * 0.41f;
        initialMass = Mathf.Max(mass, 0.0001f);
        baselineTempK = surfaceTempK;

        if (visualProfile == PlanetVisualProfile.Generic)
            visualProfile = InferVisualProfile(bodyName, bodyType);

        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            if (Application.isPlaying) Destroy(transform.GetChild(i).gameObject);
            else DestroyImmediate(transform.GetChild(i).gameObject);
        }

        Shader urpLit = ResolveSafeLitShader();
        Shader urpUnlit = ResolveSafeUnlitShader();

        if (bodyType == CelestialBodyType.SupernovaNebula)
        {
            SphereCollider oldCol = GetComponent<SphereCollider>();
            if (oldCol != null) { if (Application.isPlaying) Destroy(oldCol); else DestroyImmediate(oldCol); }
            radius = 6.5f; baseVisualRadius = 6.5f;
            BuildOpenNebulaFilaments();
            BuildFloatingLabel();
            return;
        }

        if (bodyType == CelestialBodyType.Debris)
        {
            SphereCollider oldCol = GetComponent<SphereCollider>();
            if (oldCol != null) { if (Application.isPlaying) Destroy(oldCol); else DestroyImmediate(oldCol); }

            GameObject debSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            debSphere.name = "DebrisMesh";
            debSphere.transform.SetParent(transform, false);
            visualMeshTransform = debSphere.transform;
            radius = 0.16f; baseVisualRadius = 0.16f;
            visualMeshTransform.localScale = new Vector3(0.32f, 0.24f, 0.28f);
            var childCol = debSphere.GetComponent<Collider>();
            if (childCol != null) { if (Application.isPlaying) Destroy(childCol); else DestroyImmediate(childCol); }

            if (cachedDebrisMaterial == null)
            {
                cachedDebrisMaterial = new Material(urpUnlit);
                Color ember = new Color(1.0f, 0.58f, 0.18f, 1.0f);
                cachedDebrisMaterial.color = ember;
                if (cachedDebrisMaterial.HasProperty("_BaseColor")) cachedDebrisMaterial.SetColor("_BaseColor", ember);
            }
            debSphere.GetComponent<MeshRenderer>().sharedMaterial = cachedDebrisMaterial;
            return;
        }

        GameObject pivotObj = new GameObject("AxialTiltPivot");
        pivotObj.transform.SetParent(transform, false);
        tiltPivotTransform = pivotObj.transform;

        GameObject sphereObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphereObj.name = "VisualBody";
        sphereObj.transform.SetParent(tiltPivotTransform, false);
        visualMeshTransform = sphereObj.transform;

        var cCol = sphereObj.GetComponent<Collider>();
        if (cCol != null) { if (Application.isPlaying) Destroy(cCol); else DestroyImmediate(cCol); }

        surfaceRenderer = sphereObj.GetComponent<MeshRenderer>();

        if (bodyType == CelestialBodyType.Star || bodyType == CelestialBodyType.NeutronStar)
        {
            surfaceMat = new Material(urpUnlit);
            Color starCol = bodyType == CelestialBodyType.NeutronStar
                ? new Color(0.58f, 0.90f, 1.0f)
                : GetStarColorFromTemperature(starTemperatureK);

            dynamicSurfaceTex = GenerateRealisticStarTexture(starCol);
            surfaceMat.mainTexture = dynamicSurfaceTex;
            if (surfaceMat.HasProperty("_BaseMap")) surfaceMat.SetTexture("_BaseMap", dynamicSurfaceTex);
            if (surfaceMat.HasProperty("_BaseColor")) surfaceMat.SetColor("_BaseColor", Color.white);
            surfaceRenderer.sharedMaterial = surfaceMat;

            BuildSolarCoronaAndFlares(starCol);
            if (bodyType == CelestialBodyType.Star) BuildHabitableZoneRing();

            GameObject lightObj = new GameObject("StarPointLight");
            lightObj.transform.SetParent(transform, false);
            starLight = lightObj.AddComponent<Light>();
            starLight.type = LightType.Point;
            starLight.range = 850f;
            starLight.intensity = bodyType == CelestialBodyType.NeutronStar ? 5.5f : Mathf.Clamp(stellarLuminosity * 6.8f, 2.0f, 34f);
            starLight.color = Color.Lerp(starCol, Color.white, 0.45f);
            starLight.shadows = LightShadows.None;

            if (bodyType == CelestialBodyType.NeutronStar)
                BuildRelativisticJets(new Color(0.45f, 0.92f, 1.0f, 0.72f), 9.5f);
        }
        else if (bodyType == CelestialBodyType.BlackHole)
        {
            surfaceMat = new Material(urpUnlit);
            surfaceMat.color = Color.black;
            if (surfaceMat.HasProperty("_BaseColor")) surfaceMat.SetColor("_BaseColor", Color.black);
            surfaceRenderer.sharedMaterial = surfaceMat;

            BuildPhotonRingGlow();
            BuildAccretionDisk();
            BuildRelativisticJets(new Color(0.45f, 0.80f, 1.0f, 0.55f), 7.0f);
        }
        else
        {
            surfaceMat = new Material(urpLit);
            float smoothness = visualProfile == PlanetVisualProfile.Earth ? 0.22f
                             : (visualProfile == PlanetVisualProfile.Neptune || visualProfile == PlanetVisualProfile.Uranus ? 0.24f : 0.12f);
            if (surfaceMat.HasProperty("_Smoothness")) surfaceMat.SetFloat("_Smoothness", smoothness);
            if (surfaceMat.HasProperty("_Metallic")) surfaceMat.SetFloat("_Metallic", visualProfile == PlanetVisualProfile.Asteroid ? 0.22f : 0.02f);

            surfaceMat.EnableKeyword("_EMISSION");

            // Terra usa textura 512x256 nítida de continentes reconhecíveis!
            int texW = visualProfile == PlanetVisualProfile.Earth ? 512 : 320;
            int texH = visualProfile == PlanetVisualProfile.Earth ? 256 : 160;
            dynamicSurfaceTex = new Texture2D(texW, texH, TextureFormat.RGBA32, false);
            dynamicSurfaceTex.wrapMode = TextureWrapMode.Repeat;
            dynamicSurfaceTex.filterMode = FilterMode.Bilinear;
            UpdatePlanetTexture(0);

            surfaceMat.mainTexture = dynamicSurfaceTex;
            if (surfaceMat.HasProperty("_BaseMap")) surfaceMat.SetTexture("_BaseMap", dynamicSurfaceTex);
            if (surfaceMat.HasProperty("_BaseColor")) surfaceMat.SetColor("_BaseColor", Color.white);
            if (surfaceMat.HasProperty("_EmissionMap")) surfaceMat.SetTexture("_EmissionMap", dynamicSurfaceTex);
            if (surfaceMat.HasProperty("_EmissionColor")) surfaceMat.SetColor("_EmissionColor", new Color(0.36f, 0.36f, 0.38f, 1f));
            surfaceRenderer.sharedMaterial = surfaceMat;

            BuildAtmosphereHaloIfApplicable();
            if (visualProfile == PlanetVisualProfile.Comet) BuildCometTail();
        }

        if (hasRings || visualProfile == PlanetVisualProfile.Saturn || visualProfile == PlanetVisualProfile.Uranus)
            BuildPlanetaryRings();

        UpdateRadiusFromMass();

        SphereCollider rootCol = GetComponent<SphereCollider>();
        if (rootCol == null) rootCol = gameObject.AddComponent<SphereCollider>();
        rootCol.radius = Mathf.Max(radius * 1.55f, 0.95f);
        rootCol.isTrigger = true;

        SetupOrbitTrail(orbitGuideTint);
        if (bodyType != CelestialBodyType.Star && bodyType != CelestialBodyType.BlackHole &&
            bodyType != CelestialBodyType.NeutronStar && bodyType != CelestialBodyType.SupernovaNebula &&
            bodyType != CelestialBodyType.Debris)
        {
            SetupFullOrbitGuideRing();
        }

        BuildFloatingLabel();
        SetupPhysicsVectors();
        ApplyAxialTilt();
        EvaluateHabitabilityStatus();
    }

    private static PlanetVisualProfile InferVisualProfile(string name, CelestialBodyType type)
    {
        if (type == CelestialBodyType.BlackHole) return PlanetVisualProfile.BlackHole;
        if (type == CelestialBodyType.NeutronStar) return PlanetVisualProfile.NeutronStar;
        if (type == CelestialBodyType.Star) return PlanetVisualProfile.Sun;

        string n = (name ?? "").ToLowerInvariant();
        if (n.Contains("mercur")) return PlanetVisualProfile.Mercury;
        if (n.Contains("venus") || n.Contains("vênus")) return PlanetVisualProfile.Venus;
        if (n.Contains("terra") || n.Contains("earth")) return PlanetVisualProfile.Earth;
        if (n.Contains("marte") || n.Contains("mars")) return PlanetVisualProfile.Mars;
        if (n.Contains("jupit") || n.Contains("júpit")) return PlanetVisualProfile.Jupiter;
        if (n.Contains("saturn")) return PlanetVisualProfile.Saturn;
        if (n.Contains("uran")) return PlanetVisualProfile.Uranus;
        if (n.Contains("netun") || n.Contains("neptun")) return PlanetVisualProfile.Neptune;
        if (n.Contains("plut")) return PlanetVisualProfile.Pluto;
        if (n.Contains("lua") || n.Contains("moon")) return PlanetVisualProfile.Moon;
        if (n.Contains("cometa")) return PlanetVisualProfile.Comet;
        if (n.Contains("aster")) return PlanetVisualProfile.Asteroid;
        if (n.Contains("errante")) return PlanetVisualProfile.RoguePlanet;
        return PlanetVisualProfile.Generic;
    }

    // =========================================================================
    // SHADERS SEGUROS, MATERIAIS TRANSPARENTES URP & MALHAS 3D
    // =========================================================================
    public static Shader ResolveSafeLitShader()
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s != null) return s;
        Material resLit = Resources.Load<Material>("MAT_SciFi_Floor");
        if (resLit != null && resLit.shader != null) return resLit.shader;
        s = Shader.Find("Standard");
        if (s != null) return s;
        return ResolveSafeUnlitShader();
    }

    public static Shader ResolveSafeUnlitShader()
    {
        Shader s = Shader.Find("Universal Render Pipeline/Unlit");
        if (s != null) return s;
        Material resUnlit = Resources.Load<Material>("MAT_Line_NeonCyan");
        if (resUnlit != null && resUnlit.shader != null) return resUnlit.shader;
        s = Shader.Find("Sprites/Default");
        if (s != null) return s;
        return Shader.Find("Hidden/InternalErrorShader");
    }

    public static Material CreateURPTransparentMaterial(Color tint, Texture2D tex, bool additive)
    {
        Shader s = ResolveSafeUnlitShader();
        Material mat = new Material(s);

        if (tex != null)
        {
            mat.mainTexture = tex;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        }
        mat.color = tint;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);

        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        if (mat.HasProperty("_SrcBlendAlpha")) mat.SetInt("_SrcBlendAlpha", (int)UnityEngine.Rendering.BlendMode.One);
        if (mat.HasProperty("_DstBlendAlpha")) mat.SetInt("_DstBlendAlpha", (int)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);

        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        return mat;
    }

    private static Mesh BuildAnnularRingMesh(float innerRadius, float outerRadius, int segments)
    {
        Mesh mesh = new Mesh { name = "AnnularRingMesh" };
        int vertCount = (segments + 1) * 2;
        Vector3[] verts = new Vector3[vertCount];
        Vector2[] uvs = new Vector2[vertCount];
        Vector3[] normals = new Vector3[vertCount];
        int[] tris = new int[segments * 6];

        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            float ang = t * Mathf.PI * 2f;
            float ca = Mathf.Cos(ang);
            float sa = Mathf.Sin(ang);

            int idx = i * 2;
            verts[idx] = new Vector3(ca * innerRadius, 0f, sa * innerRadius);
            verts[idx + 1] = new Vector3(ca * outerRadius, 0f, sa * outerRadius);
            uvs[idx] = new Vector2(0f, t);
            uvs[idx + 1] = new Vector2(1f, t);
            normals[idx] = Vector3.up;
            normals[idx + 1] = Vector3.up;

            if (i < segments)
            {
                int ti = i * 6;
                tris[ti] = idx; tris[ti + 1] = idx + 1; tris[ti + 2] = idx + 2;
                tris[ti + 3] = idx + 2; tris[ti + 4] = idx + 1; tris[ti + 5] = idx + 3;
            }
        }

        mesh.vertices = verts; mesh.uv = uvs; mesh.normals = normals; mesh.triangles = tris;
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>
    /// Cone 3D apontando ao longo do eixo +Z para pontas de setas de Vetor Força (Fg) e Velocidade (v).
    /// </summary>
    private static Mesh GetOrBuildArrowConeMesh()
    {
        if (cachedArrowConeMesh != null) return cachedArrowConeMesh;
        Mesh m = new Mesh { name = "VectorArrowCone" };
        int segs = 12;
        Vector3[] verts = new Vector3[segs + 2];
        int[] tris = new int[segs * 6];
        verts[0] = new Vector3(0f, 0f, 1.0f);  // Ponta (+Z)
        verts[1] = new Vector3(0f, 0f, 0.0f);  // Centro base
        for (int i = 0; i < segs; i++)
        {
            float ang = (i / (float)segs) * Mathf.PI * 2f;
            verts[i + 2] = new Vector3(Mathf.Cos(ang) * 0.42f, Mathf.Sin(ang) * 0.42f, 0f);
        }
        for (int i = 0; i < segs; i++)
        {
            int cur = i + 2;
            int nxt = ((i + 1) % segs) + 2;
            int ti = i * 6;
            tris[ti] = 0; tris[ti + 1] = nxt; tris[ti + 2] = cur;
            tris[ti + 3] = 1; tris[ti + 4] = cur; tris[ti + 5] = nxt;
        }
        m.vertices = verts; m.triangles = tris; m.RecalculateNormals(); m.RecalculateBounds();
        cachedArrowConeMesh = m;
        return cachedArrowConeMesh;
    }

    private void BuildHabitableZoneRing()
    {
        if (cachedHabitableZoneMesh == null)
            cachedHabitableZoneMesh = BuildAnnularRingMesh(17.5f, 26.5f, 80); // Centrada na Terra em 21,5 u!
        if (cachedHabitableZoneTexture == null)
            cachedHabitableZoneTexture = GenerateHabitableZoneStripTexture();

        GameObject hzObj = new GameObject("HabitableZone_GoldilocksRing");
        hzObj.transform.SetParent(transform, false);
        hzObj.transform.localPosition = new Vector3(0f, -0.06f, 0f);
        hzObj.AddComponent<MeshFilter>().sharedMesh = cachedHabitableZoneMesh;
        MeshRenderer mr = hzObj.AddComponent<MeshRenderer>();
        mr.sharedMaterial = CreateURPTransparentMaterial(new Color(0.18f, 0.96f, 0.52f, 0.30f), cachedHabitableZoneTexture, true);
        habitableZoneTransform = hzObj.transform;

        // Rótulo 3D flutuante identificando claramente a Zona Habitável no espaço!
        GameObject hzLblObj = new GameObject("HabitableZone_Label_3D");
        hzLblObj.transform.SetParent(hzObj.transform, false);
        hzLblObj.transform.localPosition = new Vector3(0f, 0.65f, 22.0f);
        habitableZoneLabel = hzLblObj.AddComponent<TextMeshPro>();
        habitableZoneLabel.text = "<color=#34D399><b>ZONA HABITÁVEL</b></color>\n<size=72%><color=#CBE6FF>Água Líquida (0°C a 50°C)</color></size>";
        habitableZoneLabel.fontSize = 6.2f;
        habitableZoneLabel.alignment = TextAlignmentOptions.Center;
        habitableZoneLabel.textWrappingMode = TextWrappingModes.NoWrap;
        if (Application.isPlaying)
        {
            try { habitableZoneLabel.outlineWidth = 0.22f; habitableZoneLabel.outlineColor = new Color32(0, 0, 0, 235); }
            catch { }
        }

        UpdateHabitableZoneVisual();
    }

    public void UpdateHabitableZoneVisual()
    {
        if (habitableZoneTransform == null) return;
        bool visible = CosmicNBodySimulator.Instance != null && CosmicNBodySimulator.Instance.showHabitableZone;
        if (habitableZoneTransform.gameObject.activeSelf != visible)
            habitableZoneTransform.gameObject.SetActive(visible);

        if (visible)
        {
            float lumScale = Mathf.Clamp(Mathf.Sqrt(Mathf.Max(stellarLuminosity, 0.04f)), 0.35f, 4.5f);
            habitableZoneTransform.localScale = new Vector3(lumScale, 1f, lumScale);

            if (habitableZoneLabel != null && Camera.main != null)
            {
                Vector3 dirToCam = habitableZoneLabel.transform.position - Camera.main.transform.position;
                float camDist = dirToCam.magnitude;
                if (camDist > 0.01f)
                {
                    habitableZoneLabel.transform.rotation = Quaternion.LookRotation(dirToCam / camDist);
                    float s = Mathf.Clamp(camDist * 0.020f, 0.45f, 2.0f) / Mathf.Max(lumScale, 0.35f);
                    habitableZoneLabel.transform.localScale = Vector3.one * s;
                }
            }
        }
    }

    /// <summary>
    /// Estima a temperatura superficial (°C) de um planeta a uma distância d de uma estrela
    /// usando a mesma equação de balanço radiativo + efeito estufa da simulação (para Periélio e Afélio).
    /// </summary>
    public static float EstimateSurfaceTempCelsiusAtDistance(CelestialBody planet, CelestialBody star, float distance)
    {
        if (planet == null || star == null) return 15f;
        const float EarthRefDistance = 21.5f;
        float safeD = Mathf.Max(distance, 2.0f);
        float normD = safeD / EarthRefDistance;
        float relFlux = star.stellarLuminosity / (normD * normD);
        float absorbedFactor = Mathf.Max(relFlux * (1f - planet.albedo) / 0.70f, 0.0001f);
        float baseEqK = 255.0f * Mathf.Pow(absorbedFactor, 0.25f);
        float naturalGreenhouseK = planet.visualProfile == PlanetVisualProfile.Venus ? 410f : (33.0f * (planet.waterPercentage / 71.0f));
        float totalGreenhouseK = Mathf.Max(0f, naturalGreenhouseK + planet.greenhouseOffsetK);
        return Mathf.Max(baseEqK + totalGreenhouseK, 15.0f) - 273.15f;
    }

    private void BuildCometTail()
    {
        if (cachedCoronaTexture == null)
            cachedCoronaTexture = GenerateSoftRadialGlowTexture(128, 2.2f);

        GameObject tailRoot = new GameObject("CometIonTail");
        tailRoot.transform.SetParent(transform, false);
        cometTailTransform = tailRoot.transform;

        GameObject cone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cone.name = "IonStream";
        cone.transform.SetParent(tailRoot.transform, false);
        cone.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        cone.transform.localPosition = new Vector3(0f, 0f, 2.6f);
        cone.transform.localScale = new Vector3(0.45f, 2.6f, 0.45f);
        var col = cone.GetComponent<Collider>();
        if (col != null) { if (Application.isPlaying) Destroy(col); else DestroyImmediate(col); }
        cone.GetComponent<MeshRenderer>().sharedMaterial = CreateURPTransparentMaterial(new Color(0.42f, 0.92f, 1.0f, 0.42f), cachedCoronaTexture, true);
    }

    private void BuildSolarCoronaAndFlares(Color starCol)
    {
        if (cachedCoronaTexture == null)
            cachedCoronaTexture = GenerateSoftRadialGlowTexture(128, 2.2f);

        GameObject coronaRoot = new GameObject("SolarCorona_Glow");
        coronaRoot.transform.SetParent(transform, false);
        coronaRootTransform = coronaRoot.transform;

        GameObject innerHalo = GameObject.CreatePrimitive(PrimitiveType.Quad);
        innerHalo.name = "CoronaInner";
        innerHalo.transform.SetParent(coronaRootTransform, false);
        var c1 = innerHalo.GetComponent<Collider>();
        if (c1 != null) { if (Application.isPlaying) Destroy(c1); else DestroyImmediate(c1); }
        Color innerCol = Color.Lerp(starCol, Color.white, 0.50f);
        innerCol.a = 0.68f;
        innerHalo.GetComponent<MeshRenderer>().sharedMaterial = CreateURPTransparentMaterial(innerCol, cachedCoronaTexture, true);
        innerHalo.transform.localScale = Vector3.one * 2.85f;

        GameObject outerHalo = GameObject.CreatePrimitive(PrimitiveType.Quad);
        outerHalo.name = "CoronaOuter";
        outerHalo.transform.SetParent(coronaRootTransform, false);
        outerHalo.transform.localPosition = new Vector3(0f, 0f, 0.03f);
        var c2 = outerHalo.GetComponent<Collider>();
        if (c2 != null) { if (Application.isPlaying) Destroy(c2); else DestroyImmediate(c2); }
        Color outerCol = starCol;
        outerCol.a = 0.36f;
        outerHalo.GetComponent<MeshRenderer>().sharedMaterial = CreateURPTransparentMaterial(outerCol, cachedCoronaTexture, true);
        outerHalo.transform.localScale = Vector3.one * 4.10f;
    }

    private void BuildPhotonRingGlow()
    {
        if (cachedCoronaTexture == null)
            cachedCoronaTexture = GenerateSoftRadialGlowTexture(128, 2.2f);

        GameObject haloRoot = new GameObject("PhotonRing_Glow");
        haloRoot.transform.SetParent(transform, false);
        coronaRootTransform = haloRoot.transform;

        GameObject glow = GameObject.CreatePrimitive(PrimitiveType.Quad);
        glow.name = "PhotonAura";
        glow.transform.SetParent(coronaRootTransform, false);
        var c = glow.GetComponent<Collider>();
        if (c != null) { if (Application.isPlaying) Destroy(c); else DestroyImmediate(c); }
        glow.GetComponent<MeshRenderer>().sharedMaterial = CreateURPTransparentMaterial(new Color(1.0f, 0.62f, 0.20f, 0.50f), cachedCoronaTexture, true);
        glow.transform.localScale = Vector3.one * 3.1f;

        GameObject lensRoot = new GameObject("EinsteinLensRing_Root");
        lensRoot.transform.SetParent(coronaRootTransform, false);
        einsteinLensTransform = lensRoot.transform;

        CreateLensingArc(lensRoot.transform, "EinsteinRing_Inner", 1.16f, 0.085f, new Color(1.0f, 0.92f, 0.65f, 0.92f), 0f, 360f);
        CreateLensingArc(lensRoot.transform, "EinsteinArc_Top", 1.62f, 0.055f, new Color(0.55f, 0.88f, 1.0f, 0.75f), 25f, 155f);
        CreateLensingArc(lensRoot.transform, "EinsteinArc_Bottom", 1.62f, 0.055f, new Color(0.55f, 0.88f, 1.0f, 0.75f), 205f, 335f);
    }

    private void CreateLensingArc(Transform parent, string name, float ringRad, float width, Color col, float startDeg, float endDeg)
    {
        GameObject arcObj = new GameObject(name);
        arcObj.transform.SetParent(parent, false);
        LineRenderer lr = arcObj.AddComponent<LineRenderer>();
        lr.sharedMaterial = CreateURPTransparentMaterial(col, null, true);
        lr.useWorldSpace = false;
        lr.loop = Mathf.Abs((endDeg - startDeg) - 360f) < 1f;
        lr.startWidth = width;
        lr.endWidth = width;

        int segs = lr.loop ? 64 : 32;
        lr.positionCount = segs;
        for (int i = 0; i < segs; i++)
        {
            float t = lr.loop ? (i / (float)segs) : (i / (float)(segs - 1));
            float ang = Mathf.Lerp(startDeg, endDeg, t) * Mathf.Deg2Rad;
            lr.SetPosition(i, new Vector3(Mathf.Cos(ang) * ringRad, Mathf.Sin(ang) * ringRad, -0.05f));
        }
    }

    public const float BrownDwarfMassEarth = 4132f;  // ~13 M_Júpiter (fusão de deutério)
    public const float RedDwarfMassEarth   = 25426f; // ~80 M_Júpiter (fusão de hidrogênio)
    public const float DegenerateRockyMassEarth = 1000f; // Regime de matéria degenerada em rochosos (raio diminui!)

    public static PlanetMassEvolutionSpec GetMassEvolutionSpec(PlanetVisualProfile profile)
    {
        switch (profile)
        {
            case PlanetVisualProfile.Mercury:
                return new PlanetMassEvolutionSpec {
                    compositionClass = "Rochoso (Silicatos/Metais)",
                    severeChaosMult = 10f, canIgniteWithHHe = false, brownDwarfMult = 0f, redDwarfMult = 0f,
                    msgModerate = "Mercúrio (2x–10x): aproxima-se da massa de Marte; gravidade superficial sobe, mas segue sem atmosfera densa devido à radiação solar.",
                    msgSevere = "Mercúrio (>10x — Caos Severo): vira uma 'Super-Terra' metálica e perturba fortemente Vênus, gerando ressonâncias no Sistema Solar interno.",
                    msgExtreme = "Mercúrio (>100x): exerce efeito de maré mensurável sobre o próprio Sol e pode ejetar Vênus ou Marte (rochoso: não vira estrela)."
                };
            case PlanetVisualProfile.Venus:
                return new PlanetMassEvolutionSpec {
                    compositionClass = "Rochoso (Silicatos/CO2)",
                    severeChaosMult = 5f, canIgniteWithHHe = false, brownDwarfMult = 0f, redDwarfMult = 0f,
                    msgModerate = "Vênus (2x–5x): atmosfera de CO2 sofre compressão brutal (fluido supercrítico ainda mais quente); órbita da Terra começa a alongar.",
                    msgSevere = "Vênus (>5x — Caos Severo): entra em choque gravitacional direto com a Terra, provocando colisão catastrófica ou ejeção da Terra!",
                    msgExtreme = "Vênus (>100x): núcleo rochoso superdenso (massa de Saturno em raio compacto) que desloca o baricentro do Sistema Solar interno."
                };
            case PlanetVisualProfile.Earth:
                return new PlanetMassEvolutionSpec {
                    compositionClass = "Rochoso (Silicatos/Ferro)",
                    severeChaosMult = 5f, canIgniteWithHHe = false, brownDwarfMult = 0f, redDwarfMult = 0f,
                    msgModerate = "Terra (2x–5x): gravidade superficial multiplica, atmosfera fica superdensa, vulcanismo global dispara e a Lua encolhe órbita rumo ao Limite de Roche.",
                    msgSevere = "Terra (>5x — Caos Severo): limpa a vizinhança interna, engolindo ou ejetando Mercúrio, Vênus e Marte para fora de suas órbitas!",
                    msgExtreme = "Terra (>100x): planeta rochoso ultramassivo — sem envelope de H/He não vira estrela; acima de 1.000 M_Terra entra em matéria degenerada!"
                };
            case PlanetVisualProfile.Mars:
                return new PlanetMassEvolutionSpec {
                    compositionClass = "Rochoso (Silicatos/Ferro)",
                    severeChaosMult = 10f, canIgniteWithHHe = false, brownDwarfMult = 0f, redDwarfMult = 0f,
                    msgModerate = "Marte (2x–10x): atinge porte terrestre (reteria atmosfera se tivesse voláteis) e desestabiliza o Cinturão de Asteroides rumo à Terra e Vênus.",
                    msgSevere = "Marte (>10x — Caos Severo): atua como barreira gravitacional entre Júpiter e os planetas internos, destruindo as órbitas circulares da Terra e Vênus.",
                    msgExtreme = "Marte (>100x): disputa o domínio gravitacional com Júpiter, podendo ejetar um dos dois para o espaço interestelar (rochoso: sem ignição estelar)."
                };
            case PlanetVisualProfile.Jupiter:
                return new PlanetMassEvolutionSpec {
                    compositionClass = "Gigante Gasoso (H/He)",
                    severeChaosMult = 2f, canIgniteWithHHe = true, brownDwarfMult = 13f, redDwarfMult = 80f,
                    msgModerate = "Júpiter (>2x — Destruidor de Órbitas): caos severo imediato! Ejeta Saturno/Urano/Netuno ou força migração e limpa o sistema interno por ressonância.",
                    msgSevere = "Júpiter (>2x–13x): compressão gravitacional mantém raio semelhante ao atual enquanto sua gravidade desintegra a estabilidade do Sistema Solar.",
                    msgExtreme = "Júpiter: atinge Anã Marrom em ≥13x (4.132 M_Terra) e Estrela Anã Vermelha em ≥80x (25.426 M_Terra)!"
                };
            case PlanetVisualProfile.Saturn:
                return new PlanetMassEvolutionSpec {
                    compositionClass = "Gigante Gasoso (H/He)",
                    severeChaosMult = 3f, canIgniteWithHHe = true, brownDwarfMult = 43.4f, redDwarfMult = 267f,
                    msgModerate = "Saturno (2x–3x): aproxima-se da massa de Júpiter; anéis sofrem compressão e instabilidade por maré e ressonâncias.",
                    msgSevere = "Saturno (>3x — Caos Severo): supera a massa de Júpiter, comprime seus anéis e entra em guerra gravitacional direta com Júpiter!",
                    msgExtreme = "Saturno (>43,4x): com H/He atinge Anã Marrom em 4.132 M_Terra e Estrela Anã Vermelha em ≥267x (25.426 M_Terra)!"
                };
            case PlanetVisualProfile.Uranus:
                return new PlanetMassEvolutionSpec {
                    compositionClass = "Gigante de Gelo (acréscimo H/He)",
                    severeChaosMult = 10f, canIgniteWithHHe = true, brownDwarfMult = 285f, redDwarfMult = 1753f,
                    msgModerate = "Urano (2x–10x): supera a massa de Saturno; sua inclinação axial extrema (98°) perturba fortemente Saturno e Netuno.",
                    msgSevere = "Urano (>10x — Caos Severo): desestabiliza o Cinturão de Kuiper (chuva de cometas para o sistema interno) e pode ejetar Netuno!",
                    msgExtreme = "Urano (>100x): acumulando envelope de H/He, atinge Anã Marrom em ≥285x (4.132 M_Terra) e Anã Vermelha em ≥1.753x (25.426 M_Terra)."
                };
            case PlanetVisualProfile.Neptune:
                return new PlanetMassEvolutionSpec {
                    compositionClass = "Gigante de Gelo (acréscimo H/He)",
                    severeChaosMult = 10f, canIgniteWithHHe = true, brownDwarfMult = 241f, redDwarfMult = 1486f,
                    msgModerate = "Netuno (2x–10x): aproxima-se da massa de Júpiter e puxa Urano e Saturno para fora de suas órbitas originais.",
                    msgSevere = "Netuno (>10x — Caos Severo): age como estilingue gigante na borda externa, arremessando objetos transnetunianos ao espaço ou ao interior!",
                    msgExtreme = "Netuno (>100x): desloca fortemente o baricentro solar; com acréscimo de H/He vira Anã Marrom em ≥241x e Anã Vermelha em ≥1.486x."
                };
            default:
                return new PlanetMassEvolutionSpec {
                    compositionClass = "Corpo Celeste",
                    severeChaosMult = 10f, canIgniteWithHHe = false, brownDwarfMult = 0f, redDwarfMult = 0f,
                    msgModerate = "Aumento moderado de massa intensifica a atração gravitacional e alonga órbitas vizinhas.",
                    msgSevere = "Aumento severo de massa provoca efeito estilingue, migração e instabilidade orbital.",
                    msgExtreme = "Massa extrema desloca o baricentro do sistema e desestabiliza os demais corpos."
                };
        }
    }

    public MassEvolutionRegime GetCurrentMassRegime()
    {
        if (bodyType == CelestialBodyType.Star && massEvolutionTier >= 2) return MassEvolutionRegime.RedDwarfStar;
        if (massEvolutionTier == 1 && (bodyType == CelestialBodyType.GasGiant || bodyType == CelestialBodyType.IceGiant)) return MassEvolutionRegime.BrownDwarf;
        if (massEvolutionTier == 1 && bodyType == CelestialBodyType.RockyPlanet) return MassEvolutionRegime.DegenerateRocky;

        var spec = GetMassEvolutionSpec(visualProfile);
        float mult = mass / Mathf.Max(nssdcMassEarth, 0.0001f);
        if (mult >= 100f) return MassEvolutionRegime.ExtremeMass;
        if (mult >= spec.severeChaosMult) return MassEvolutionRegime.SevereChaos;
        if (mult >= 2f) return MassEvolutionRegime.ModerateIncrease;
        return MassEvolutionRegime.Nominal;
    }

    /// <summary>
    /// Evolução física validada para os 8 planetas (Rochosos, Gigantes de Gelo com acréscimo H/He e Gigantes Gasosos):
    /// - Rochosos: nunca viram estrelas; acima de 1.000 M_Terra entram em matéria degenerada (raio contrai!).
    /// - Gigantes Gasosos (Júpiter/Saturno) e de Gelo em modo acréscimo H/He (Urano/Netuno):
    ///   • >= 4.132 M_Terra (~13 M_Júpiter): ANÃ MARROM (fusão de deutério).
    ///   • >= 25.426 M_Terra (~80 M_Júpiter): ESTRELA ANÃ VERMELHA (fusão de hidrogênio — sistema binário).
    /// </summary>
    public string CheckMassEvolutionTransform()
    {
        if (bodyType == CelestialBodyType.Star || bodyType == CelestialBodyType.BlackHole ||
            bodyType == CelestialBodyType.NeutronStar || bodyType == CelestialBodyType.SupernovaNebula ||
            bodyType == CelestialBodyType.Debris)
            return null;

        // 1. Planetas Rochosos: regime de matéria degenerada acima de 1.000 M_Terra (anã branca fria de ferro/silicato!)
        if (bodyType == CelestialBodyType.RockyPlanet)
        {
            if (mass >= DegenerateRockyMassEarth && massEvolutionTier < 1)
            {
                massEvolutionTier = 1;
                if (!bodyName.Contains("Degenerada"))
                    bodyName = $"{bodyName} (Anã Fria Degenerada)";
                UpdateRadiusFromMass();
                EvaluateHabitabilityStatus();
                return "DEGENERATE_ROCKY";
            }
            return null;
        }

        // 2. Gigantes Gasosos (Júpiter/Saturno) e Gigantes de Gelo em modo acréscimo de H/He (Urano/Netuno)
        if (bodyType == CelestialBodyType.GasGiant || bodyType == CelestialBodyType.IceGiant)
        {
            if (mass >= RedDwarfMassEarth && massEvolutionTier < 2)
            {
                massEvolutionTier = 2;
                bodyType = CelestialBodyType.Star;
                visualProfile = PlanetVisualProfile.RedDwarf;
                starTemperatureK = 3400f;
                stellarLuminosity = 0.25f;
                if (bodyName.Contains("(Anã Marrom)"))
                    bodyName = bodyName.Replace("(Anã Marrom)", "(Anã Vermelha)");
                else if (!bodyName.Contains("Anã Vermelha"))
                    bodyName = $"{bodyName} (Anã Vermelha)";

                nssdcFlattening = 0.001f;
                baseVisualRadius = 3.8f;
                initialMass = mass;
                Color sc = GetStarColorFromTemperature(starTemperatureK);
                InitializeVisuals(sc, sc * 0.65f, false);
                return "RED_DWARF_STAR";
            }

            if (mass >= BrownDwarfMassEarth && massEvolutionTier < 1)
            {
                massEvolutionTier = 1;
                if (!bodyName.Contains("Anã Marrom"))
                    bodyName = $"{bodyName} (Anã Marrom)";
                if (surfaceMat != null && surfaceMat.HasProperty("_EmissionColor"))
                    surfaceMat.SetColor("_EmissionColor", new Color(0.78f, 0.24f, 0.12f, 1f));
                if (starLight == null)
                {
                    GameObject lObj = new GameObject("BrownDwarfGlowLight");
                    lObj.transform.SetParent(transform, false);
                    starLight = lObj.AddComponent<Light>();
                    starLight.type = LightType.Point;
                    starLight.range = 120f;
                    starLight.intensity = 1.6f;
                    starLight.color = new Color(1.0f, 0.36f, 0.22f);
                    starLight.shadows = LightShadows.None;
                }
                UpdateRadiusFromMass();
                EvaluateHabitabilityStatus();
                return "BROWN_DWARF";
            }
        }

        return null;
    }

    private void BuildAtmosphereHaloIfApplicable()
    {
        // Apenas cometas recebem coma gasosa envolvente — Terra e planetas rochosos mantêm
        // superfície 100% nítida e fiel (sem aspecto de "bola d'água" azul lavada!).
        if (visualProfile != PlanetVisualProfile.Comet) return;

        GameObject atmoObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        atmoObj.name = "CometComa";
        atmoObj.transform.SetParent(tiltPivotTransform, false);
        var col = atmoObj.GetComponent<Collider>();
        if (col != null) { if (Application.isPlaying) Destroy(col); else DestroyImmediate(col); }

        atmoObj.GetComponent<MeshRenderer>().sharedMaterial = CreateURPTransparentMaterial(new Color(0.55f, 0.95f, 1.0f, 0.34f), null, true);
        atmosphereTransform = atmoObj.transform;
        atmosphereTransform.localScale = Vector3.one * 1.35f;
    }

    private void BuildOpenNebulaFilaments()
    {
        Material baseMat = Resources.Load<Material>("MAT_Line_NeonCyan");
        Shader s = ResolveSafeUnlitShader();
        Color[] ringColors = { new Color(0.35f, 0.88f, 1.0f, 0.85f), new Color(0.95f, 0.45f, 0.88f, 0.85f), new Color(1.0f, 0.78f, 0.30f, 0.85f) };
        float[] radii = { 4.2f, 5.8f, 7.4f };
        Vector3[] tilts = { new Vector3(18f, 0f, 12f), new Vector3(-28f, 35f, -15f), new Vector3(10f, -40f, 24f) };

        for (int rIdx = 0; rIdx < 3; rIdx++)
        {
            GameObject ringObj = new GameObject($"NebulaFilament_{rIdx}");
            ringObj.transform.SetParent(transform, false);
            LineRenderer lr = ringObj.AddComponent<LineRenderer>();
            Material mat = baseMat != null ? new Material(baseMat) : new Material(s);
            mat.color = ringColors[rIdx];
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", ringColors[rIdx]);
            lr.sharedMaterial = mat;
            lr.startWidth = 0.075f; lr.endWidth = 0.075f; lr.useWorldSpace = false; lr.loop = true;

            int segs = 56; lr.positionCount = segs;
            Quaternion q = Quaternion.Euler(tilts[rIdx]);
            float rad = radii[rIdx];
            for (int i = 0; i < segs; i++)
            {
                float ang = (i / (float)segs) * Mathf.PI * 2f;
                float wobble = 1.0f + Mathf.Sin(ang * 5f + rIdx * 2f) * 0.09f;
                lr.SetPosition(i, q * new Vector3(Mathf.Cos(ang) * rad * wobble, 0f, Mathf.Sin(ang) * rad * wobble));
            }
        }
    }

    private void BuildPlanetaryRings()
    {
        if (cachedRingMesh == null)
            cachedRingMesh = BuildAnnularRingMesh(1.26f, 2.38f, 72);

        GameObject ringObj = new GameObject("PlanetaryRings");
        ringObj.transform.SetParent(tiltPivotTransform, false);
        ringObj.transform.localPosition = Vector3.zero;
        ringObj.transform.localRotation = Quaternion.identity;

        ringObj.AddComponent<MeshFilter>().sharedMesh = cachedRingMesh;
        MeshRenderer mr = ringObj.AddComponent<MeshRenderer>();

        bool isUranus = (visualProfile == PlanetVisualProfile.Uranus);
        Texture2D ringTex = GenerateRadialRingStripTexture(isUranus);
        Color tint = isUranus ? new Color(0.70f, 0.94f, 1.0f, 0.58f) : new Color(1.0f, 0.96f, 0.88f, 0.96f);
        mr.sharedMaterial = CreateURPTransparentMaterial(tint, ringTex, false);
        ringTransform = ringObj.transform;
    }

    private void BuildAccretionDisk()
    {
        if (cachedAccretionMesh == null)
            cachedAccretionMesh = BuildAnnularRingMesh(1.30f, 4.40f, 72);

        GameObject diskObj = new GameObject("AccretionDisk");
        diskObj.transform.SetParent(transform, false);
        diskObj.transform.localPosition = Vector3.zero;
        diskObj.transform.localRotation = Quaternion.Euler(14f, 0f, 8f);

        diskObj.AddComponent<MeshFilter>().sharedMesh = cachedAccretionMesh;
        MeshRenderer mr = diskObj.AddComponent<MeshRenderer>();

        if (cachedAccretionTexture == null)
            cachedAccretionTexture = GenerateAccretionStripTexture();

        mr.sharedMaterial = CreateURPTransparentMaterial(Color.white, cachedAccretionTexture, true);
        accretionDiskTransform = diskObj.transform;

        GameObject lightObj = new GameObject("AccretionLight");
        lightObj.transform.SetParent(transform, false);
        starLight = lightObj.AddComponent<Light>();
        starLight.type = LightType.Point;
        starLight.range = 280f;
        starLight.intensity = 3.5f;
        starLight.color = new Color(1.0f, 0.62f, 0.24f);
        starLight.shadows = LightShadows.None;
    }

    public void BuildRelativisticJets(Color jetColor, float lengthMult)
    {
        if (relativisticJetsTransform != null)
        {
            if (Application.isPlaying) Destroy(relativisticJetsTransform.gameObject);
            else DestroyImmediate(relativisticJetsTransform.gameObject);
        }

        GameObject jetsRoot = new GameObject("Relativistic_GRB_Jets");
        jetsRoot.transform.SetParent(transform, false);
        relativisticJetsTransform = jetsRoot.transform;
        Material jetMat = CreateURPTransparentMaterial(jetColor, null, true);

        for (int dir = -1; dir <= 1; dir += 2)
        {
            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = dir > 0 ? "Jet_North" : "Jet_South";
            beam.transform.SetParent(jetsRoot.transform, false);
            float len = Mathf.Max(radius, 0.8f) * lengthMult;
            beam.transform.localPosition = new Vector3(0f, dir * (len * 0.5f), 0f);
            beam.transform.localScale = new Vector3(Mathf.Max(radius, 0.8f) * 0.22f, len * 0.5f, Mathf.Max(radius, 0.8f) * 0.22f);
            var col = beam.GetComponent<Collider>();
            if (col != null) { if (Application.isPlaying) Destroy(col); else DestroyImmediate(col); }
            beam.GetComponent<MeshRenderer>().sharedMaterial = jetMat;
        }
    }

    private void SetupOrbitTrail(Color trailCol)
    {
        orbitTrail = gameObject.GetComponent<LineRenderer>();
        if (orbitTrail == null) orbitTrail = gameObject.AddComponent<LineRenderer>();

        Material baseMat = Resources.Load<Material>("MAT_Line_NeonCyan");
        Shader s = ResolveSafeUnlitShader();
        Material mat = baseMat != null ? new Material(baseMat) : new Material(s);
        Color c = new Color(0.36f, 0.78f, 0.98f, 0.85f);
        mat.color = c;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
        orbitTrail.sharedMaterial = mat;

        orbitTrail.startWidth = bodyType == CelestialBodyType.Moon ? 0.035f : 0.085f;
        orbitTrail.endWidth = 0.015f;
        orbitTrail.positionCount = 0;
        orbitTrail.useWorldSpace = true;
    }

    private void SetupFullOrbitGuideRing()
    {
        GameObject ringObj = new GameObject("OrbitGuideRing_360");
        ringObj.transform.SetParent(transform, false);
        fullOrbitGuideRing = ringObj.AddComponent<LineRenderer>();

        // Para a Lua, guia orbital super discreto para não parecer um anel planetário ao redor da Terra!
        Color guideCol = bodyType == CelestialBodyType.Moon
            ? new Color(0.70f, 0.78f, 0.88f, 0.14f)
            : orbitGuideTint;
        Material mat = CreateURPTransparentMaterial(guideCol, null, false);
        fullOrbitGuideRing.sharedMaterial = mat;

        float width = bodyType == CelestialBodyType.Moon ? 0.018f : 0.055f;
        fullOrbitGuideRing.startWidth = width;
        fullOrbitGuideRing.endWidth = width;
        fullOrbitGuideRing.useWorldSpace = true;
        fullOrbitGuideRing.loop = true;

        UpdateFullOrbitGuideRing();
    }

    public void UpdateFullOrbitGuideRing()
    {
        if (fullOrbitGuideRing == null) return;
        if (isEscapingAfterSupernova || initialOrbitRadius < 0.8f)
        {
            fullOrbitGuideRing.positionCount = 0;
            return;
        }

        Vector3 center = parentOrbitBody != null ? parentOrbitBody.transform.position : Vector3.zero;
        float r = Mathf.Max(initialOrbitRadius, 0.8f);
        Quaternion inclRot = Quaternion.Euler(orbitalInclinationDeg, 0f, 0f);

        int segments = bodyType == CelestialBodyType.Moon ? 48 : 96;
        fullOrbitGuideRing.positionCount = segments;

        for (int i = 0; i < segments; i++)
        {
            float angle = (i / (float)segments) * Mathf.PI * 2f;
            Vector3 localPt = new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);
            fullOrbitGuideRing.SetPosition(i, center + inclRot * localPt);
        }
    }

    private void BuildFloatingLabel()
    {
        GameObject lblObj = new GameObject("FloatingLabel_3D");
        lblObj.transform.SetParent(transform, false);
        lblObj.transform.localPosition = new Vector3(0f, radius + 1.05f, 0f);

        floatingLabel = lblObj.AddComponent<TextMeshPro>();
        floatingLabel.fontSize = bodyType == CelestialBodyType.Star ? 10.5f : ((bodyType == CelestialBodyType.GasGiant || bodyType == CelestialBodyType.IceGiant) ? 8.4f : 6.5f);
        floatingLabel.alignment = TextAlignmentOptions.Center;
        floatingLabel.color = new Color(0.95f, 0.97f, 1.0f, 1.0f);
        floatingLabel.textWrappingMode = TextWrappingModes.NoWrap;
        if (Application.isPlaying)
        {
            try
            {
                floatingLabel.outlineWidth = 0.24f;
                floatingLabel.outlineColor = new Color32(0, 0, 0, 235);
            }
            catch { }
        }
        UpdateLabelText();
    }

    // =========================================================================
    // VETORES 3D VISÍVEIS DE ATRAÇÃO GRAVITACIONAL (Fg) & VELOCIDADE (v)
    // =========================================================================
    private void SetupPhysicsVectors()
    {
        Shader s = ResolveSafeUnlitShader();
        Mesh coneMesh = GetOrBuildArrowConeMesh();

        if (cachedForceArrowMat == null)
        {
            cachedForceArrowMat = new Material(s);
            Color fc = new Color(1.0f, 0.62f, 0.10f, 1.0f); // Laranja-âmbar vívido (Atração Gravitacional Fg!)
            cachedForceArrowMat.color = fc;
            if (cachedForceArrowMat.HasProperty("_BaseColor")) cachedForceArrowMat.SetColor("_BaseColor", fc);
        }
        if (cachedVelArrowMat == null)
        {
            cachedVelArrowMat = new Material(s);
            Color vc = new Color(0.20f, 0.92f, 0.56f, 1.0f); // Verde-esmeralda (Velocidade Orbital v!)
            cachedVelArrowMat.color = vc;
            if (cachedVelArrowMat.HasProperty("_BaseColor")) cachedVelArrowMat.SetColor("_BaseColor", vc);
        }

        // 1. Vetor Força Gravitacional (Fg) + Ponta de Seta 3D
        GameObject fObj = new GameObject("Vector_GravitationalForce");
        fObj.transform.SetParent(transform, false);
        forceVectorLine = fObj.AddComponent<LineRenderer>();
        forceVectorLine.sharedMaterial = cachedForceArrowMat;
        forceVectorLine.startWidth = 0.24f;
        forceVectorLine.endWidth = 0.14f;
        forceVectorLine.useWorldSpace = true;
        forceVectorLine.positionCount = 0;

        GameObject fHead = new GameObject("ForceArrowHead");
        fHead.transform.SetParent(transform, false);
        fHead.AddComponent<MeshFilter>().sharedMesh = coneMesh;
        fHead.AddComponent<MeshRenderer>().sharedMaterial = cachedForceArrowMat;
        forceArrowHead = fHead.transform;
        fHead.SetActive(false);

        // 2. Vetor Velocidade Orbital (v) + Ponta de Seta 3D
        GameObject vObj = new GameObject("Vector_OrbitalVelocity");
        vObj.transform.SetParent(transform, false);
        velocityVectorLine = vObj.AddComponent<LineRenderer>();
        velocityVectorLine.sharedMaterial = cachedVelArrowMat;
        velocityVectorLine.startWidth = 0.19f;
        velocityVectorLine.endWidth = 0.11f;
        velocityVectorLine.useWorldSpace = true;
        velocityVectorLine.positionCount = 0;

        GameObject vHead = new GameObject("VelocityArrowHead");
        vHead.transform.SetParent(transform, false);
        vHead.AddComponent<MeshFilter>().sharedMesh = coneMesh;
        vHead.AddComponent<MeshRenderer>().sharedMaterial = cachedVelArrowMat;
        velocityArrowHead = vHead.transform;
        vHead.SetActive(false);

        // 3. Feixe de Atração Gravitacional Direta ligando o astro ao seu atrator dominante!
        GameObject tObj = new GameObject("GravitationalAttractionTether");
        tObj.transform.SetParent(transform, false);
        attractionTetherLine = tObj.AddComponent<LineRenderer>();
        attractionTetherLine.sharedMaterial = CreateURPTransparentMaterial(new Color(1.0f, 0.65f, 0.15f, 0.42f), null, true);
        attractionTetherLine.startWidth = 0.12f;
        attractionTetherLine.endWidth = 0.06f;
        attractionTetherLine.useWorldSpace = true;
        attractionTetherLine.positionCount = 0;
    }

    private void UpdatePhysicsVectors()
    {
        if (forceVectorLine == null || velocityVectorLine == null) return;

        CosmicNBodySimulator sim = CosmicNBodySimulator.Instance;
        bool isSelected = (sim != null && sim.selectedBody == this);
        bool isMainOrbiter = bodyType == CelestialBodyType.RockyPlanet || bodyType == CelestialBodyType.GasGiant ||
                             bodyType == CelestialBodyType.IceGiant || bodyType == CelestialBodyType.Moon ||
                             bodyType == CelestialBodyType.DwarfPlanet;

        bool visibleForce = showVectors && isMainOrbiter && acceleration.sqrMagnitude > 0.0001f;
        bool visibleVel = showVectors && (isSelected || (sim != null && sim.currentScenario == CosmicScenarioPreset.Scenario1_SunEarthMoon && isMainOrbiter)) && velocity.sqrMagnitude > 0.01f;

        Vector3 pos = transform.position;
        float gMult = sim != null ? Mathf.Clamp(sim.gravityMultiplier, 0.25f, 4.0f) : 1.0f;

        if (visibleForce)
        {
            Vector3 fDir = acceleration.normalized;
            float baseLen = Mathf.Log10(1f + acceleration.magnitude * 6.0f) * 3.6f * Mathf.Pow(gMult, 0.35f);
            float fLen = Mathf.Clamp(baseLen + radius * 1.15f, Mathf.Max(radius * 1.45f, 1.6f), isSelected ? 12.5f : 7.5f);
            Vector3 startPt = pos + fDir * (radius * 0.95f);
            Vector3 tipBase = pos + fDir * fLen;

            float w = isSelected ? 0.26f : 0.16f;
            forceVectorLine.startWidth = w;
            forceVectorLine.endWidth = w * 0.65f;
            forceVectorLine.positionCount = 2;
            forceVectorLine.SetPosition(0, startPt);
            forceVectorLine.SetPosition(1, tipBase);

            if (forceArrowHead != null)
            {
                forceArrowHead.gameObject.SetActive(true);
                forceArrowHead.position = tipBase;
                forceArrowHead.rotation = Quaternion.LookRotation(fDir);
                float headScale = isSelected ? Mathf.Clamp(0.85f + gMult * 0.22f, 0.85f, 1.65f) : 0.65f;
                forceArrowHead.localScale = Vector3.one * headScale;
            }
        }
        else
        {
            forceVectorLine.positionCount = 0;
            if (forceArrowHead != null && forceArrowHead.gameObject.activeSelf) forceArrowHead.gameObject.SetActive(false);
        }

        if (visibleVel)
        {
            Vector3 vDir = velocity.normalized;
            float vLen = Mathf.Clamp(velocity.magnitude * 0.95f + radius * 1.1f, Mathf.Max(radius * 1.45f, 1.8f), 11.5f);
            Vector3 startPt = pos + vDir * (radius * 0.95f);
            Vector3 tipBase = pos + vDir * vLen;

            velocityVectorLine.startWidth = isSelected ? 0.20f : 0.13f;
            velocityVectorLine.endWidth = isSelected ? 0.12f : 0.08f;
            velocityVectorLine.positionCount = 2;
            velocityVectorLine.SetPosition(0, startPt);
            velocityVectorLine.SetPosition(1, tipBase);

            if (velocityArrowHead != null)
            {
                velocityArrowHead.gameObject.SetActive(true);
                velocityArrowHead.position = tipBase;
                velocityArrowHead.rotation = Quaternion.LookRotation(vDir);
                velocityArrowHead.localScale = Vector3.one * (isSelected ? 0.82f : 0.58f);
            }
        }
        else
        {
            velocityVectorLine.positionCount = 0;
            if (velocityArrowHead != null && velocityArrowHead.gameObject.activeSelf) velocityArrowHead.gameObject.SetActive(false);
        }

        // Feixe de Atração Gravitacional entre o corpo selecionado (e Terra/Lua no Cenário 1) e seu atrator dominante!
        if (attractionTetherLine != null)
        {
            bool showTether = showVectors && dominantAttractor != null &&
                              (isSelected || (sim != null && sim.currentScenario == CosmicScenarioPreset.Scenario1_SunEarthMoon && (bodyType == CelestialBodyType.RockyPlanet || bodyType == CelestialBodyType.Moon)));
            if (showTether)
            {
                float pulse = 0.85f + Mathf.Sin(Time.time * 4.5f) * 0.15f;
                float tetherW = Mathf.Clamp((0.08f + gMult * 0.055f) * pulse, 0.06f, 0.34f);
                attractionTetherLine.startWidth = tetherW;
                attractionTetherLine.endWidth = tetherW * 0.55f;
                attractionTetherLine.positionCount = 2;
                attractionTetherLine.SetPosition(0, pos);
                attractionTetherLine.SetPosition(1, dominantAttractor.transform.position);
            }
            else if (attractionTetherLine.positionCount != 0)
            {
                attractionTetherLine.positionCount = 0;
            }
        }
    }

    /// <summary>
    /// Lei Matemática de Raio Visual R(M) por Regime Físico:
    /// - Rochosos: crescem como M^0,22 até 1.000 M_Terra; acima disso, MATÉRIA DEGENERADA faz o raio ENCOLHER (M^-1/3)!
    /// - Gigantes Gasosos (Júpiter/Saturno): crescem até ~1 M_Júpiter e depois sofrem COMPRESSÃO GRAVITACIONAL (M^-0,05, raio quase constante na Anã Marrom!).
    /// - Gigantes de Gelo (Urano/Netuno): crescem até ~1 M_Júpiter (acréscimo H/He) e comprimem-se suavemente na faixa de Anã Marrom!
    /// </summary>
    public void UpdateRadiusFromMass()
    {
        if (bodyType == CelestialBodyType.SupernovaNebula) { radius = 6.5f; return; }

        float refMass = Mathf.Max(initialMass, 0.0001f);
        float ratio = Mathf.Max(mass, 0.0001f) / refMass;

        if (bodyType == CelestialBodyType.Star)
        {
            radius = Mathf.Clamp(baseVisualRadius * Mathf.Pow(ratio, 0.22f), 2.4f, 11.5f);
        }
        else if (bodyType == CelestialBodyType.NeutronStar)
        {
            radius = Mathf.Clamp(baseVisualRadius, 0.45f, 1.4f);
        }
        else if (bodyType == CelestialBodyType.BlackHole)
        {
            radius = Mathf.Clamp(baseVisualRadius * Mathf.Pow(ratio, 0.25f), 1.1f, 5.2f);
        }
        else if (bodyType == CelestialBodyType.Debris)
        {
            radius = 0.16f;
        }
        else if (bodyType == CelestialBodyType.GasGiant)
        {
            // Acima de ~318 M_Terra (1 M_Júpiter), a autocompressão gravitacional impede o raio de inflar e comprime levemente na Anã Marrom!
            if (mass <= 318f)
            {
                radius = Mathf.Clamp(baseVisualRadius * Mathf.Pow(ratio, 0.14f), 1.2f, 4.3f);
            }
            else
            {
                float rAtJupiter = Mathf.Clamp(baseVisualRadius * Mathf.Pow(318f / refMass, 0.14f), 2.8f, 4.3f);
                float compression = Mathf.Pow(mass / 318f, -0.045f);
                radius = Mathf.Clamp(rAtJupiter * compression, 2.4f, 4.3f);
            }
        }
        else if (bodyType == CelestialBodyType.IceGiant)
        {
            // Modo acréscimo de H/He: cresce até porte de Júpiter (~318 M_Terra), estabiliza e comprime levemente na faixa de Anã Marrom!
            if (mass <= 318f)
            {
                radius = Mathf.Clamp(baseVisualRadius * Mathf.Pow(ratio, 0.16f), 0.9f, 3.9f);
            }
            else
            {
                float rAtJupiter = Mathf.Clamp(baseVisualRadius * Mathf.Pow(318f / refMass, 0.16f), 2.6f, 3.9f);
                float compression = Mathf.Pow(mass / 318f, -0.045f);
                radius = Mathf.Clamp(rAtJupiter * compression, 2.2f, 3.9f);
            }
        }
        else if (bodyType == CelestialBodyType.RockyPlanet)
        {
            // Usa massa física equivalente em M_Terra (preserva escala da Esfera de Hill no Cenário 1 sem encolher a Terra inicial!)
            float equivEarthMass = Mathf.Max(nssdcMassEarth, 0.0001f) * ratio;
            if (equivEarthMass <= DegenerateRockyMassEarth)
            {
                radius = Mathf.Clamp(baseVisualRadius * Mathf.Pow(ratio, 0.20f), 0.24f, 2.45f);
            }
            else
            {
                float ratioAtPeak = DegenerateRockyMassEarth / Mathf.Max(nssdcMassEarth, 0.0001f);
                float rPeak = Mathf.Clamp(baseVisualRadius * Mathf.Pow(ratioAtPeak, 0.20f), 1.5f, 2.45f);
                float degShrink = Mathf.Pow(equivEarthMass / DegenerateRockyMassEarth, -0.3333f);
                radius = Mathf.Clamp(rPeak * degShrink, 0.55f, 2.45f);
            }
        }
        else
        {
            float minR = bodyType == CelestialBodyType.DwarfPlanet ? 0.18f : 0.24f;
            radius = Mathf.Clamp(baseVisualRadius * Mathf.Pow(ratio, 0.14f), minR, 2.2f);
        }

        float yFlatten = Mathf.Clamp(1f - nssdcFlattening, 0.85f, 1.0f);

        if (visualMeshTransform != null)
        {
            if (visualProfile == PlanetVisualProfile.Asteroid)
                visualMeshTransform.localScale = new Vector3(radius * 2.2f, radius * 1.65f, radius * 1.9f);
            else
                visualMeshTransform.localScale = new Vector3(radius * 2f, radius * 2f * yFlatten, radius * 2f);
        }

        if (atmosphereTransform != null)
            atmosphereTransform.localScale = new Vector3(radius * 2.7f, radius * 2.7f * yFlatten, radius * 2.7f);

        if (ringTransform != null)
        {
            // Em Saturno, aumento de massa >= 2x comprime os anéis por forças de maré!
            float ringCompression = (visualProfile == PlanetVisualProfile.Saturn && ratio > 1.8f)
                ? Mathf.Clamp(Mathf.Pow(ratio, -0.10f), 0.72f, 1.0f)
                : 1.0f;
            float ringScale = (visualProfile == PlanetVisualProfile.Uranus ? radius * 0.92f : radius) * ringCompression;
            ringTransform.localScale = new Vector3(ringScale, ringScale, ringScale);
        }

        if (coronaRootTransform != null) coronaRootTransform.localScale = Vector3.one * radius;
        if (accretionDiskTransform != null) accretionDiskTransform.localScale = Vector3.one * radius;

        SphereCollider rootCol = GetComponent<SphereCollider>();
        if (rootCol != null) rootCol.radius = Mathf.Max(radius * 1.55f, 0.95f);

        if (floatingLabel != null)
            floatingLabel.transform.localPosition = new Vector3(0f, radius * yFlatten + Mathf.Max(0.95f, radius * 0.30f), 0f);
    }

    public void ApplyAxialTilt()
    {
        if (tiltPivotTransform != null)
            tiltPivotTransform.localRotation = Quaternion.Euler(0f, 0f, axialTilt);
    }

    public void SetTrailColor(Color c)
    {
        if (orbitTrail == null || orbitTrail.sharedMaterial == null) return;
        orbitTrail.sharedMaterial.color = c;
        if (orbitTrail.sharedMaterial.HasProperty("_BaseColor"))
            orbitTrail.sharedMaterial.SetColor("_BaseColor", c);
    }

    public void ClearOrbitTrail()
    {
        trailPoints.Clear();
        if (orbitTrail != null) orbitTrail.positionCount = 0;
        UpdateFullOrbitGuideRing();
    }

    private void Update()
    {
        if (bodyType == CelestialBodyType.SupernovaNebula)
            transform.Rotate(Vector3.up, 12f * Time.deltaTime, Space.Self);

        if (visualMeshTransform != null)
        {
            visualMeshTransform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.Self);
            visualMeshTransform.localPosition = Vector3.zero;
        }

        if (coronaRootTransform != null && Camera.main != null)
        {
            Vector3 toCam = coronaRootTransform.position - Camera.main.transform.position;
            if (toCam.sqrMagnitude > 0.001f)
            {
                coronaRootTransform.rotation = Quaternion.LookRotation(toCam);
                float coronaPulse = 1.0f + Mathf.Sin(Time.time * 2.2f + noiseSeedOffset) * 0.025f;
                coronaRootTransform.localScale = Vector3.one * (radius * coronaPulse);
            }
        }

        if (habitableZoneTransform != null) UpdateHabitableZoneVisual();

        if (cometTailTransform != null && CosmicNBodySimulator.Instance != null)
        {
            CelestialBody nearestStar = CosmicNBodySimulator.Instance.FindNearestStar(transform.position);
            Vector3 awayDir = nearestStar != null ? (transform.position - nearestStar.transform.position) : -velocity;
            if (awayDir.sqrMagnitude > 0.01f)
                cometTailTransform.rotation = Quaternion.LookRotation(awayDir.normalized);
        }

        if (accretionDiskTransform != null)
            accretionDiskTransform.Rotate(Vector3.up, 85f * Time.deltaTime, Space.Self);

        if (fullOrbitGuideRing != null && parentOrbitBody != null && bodyType == CelestialBodyType.Moon && !isEscapingAfterSupernova)
            UpdateFullOrbitGuideRing();

        UpdatePhysicsVectors();

        bool recordTrail = (bodyType != CelestialBodyType.Debris && bodyType != CelestialBodyType.SupernovaNebula);
        if (CosmicNBodySimulator.Instance != null)
        {
            bool showTrail = (CosmicNBodySimulator.Instance.selectedBody == this) ||
                             isPerturbed || isEscapingSystem || isCapturedByNonSun || isMultiBodyUnstable ||
                             bodyType == CelestialBodyType.Moon || bodyType == CelestialBodyType.BlackHole ||
                             (bodyType == CelestialBodyType.Star && transform.position.magnitude > 1.0f);
            if (!showTrail) recordTrail = false;

            if (isEscapingSystem) SetTrailColor(new Color(0.95f, 0.36f, 0.32f, 0.92f));
            else if (isCapturedByNonSun || isMultiBodyUnstable) SetTrailColor(new Color(0.88f, 0.45f, 0.96f, 0.90f));
            else if (isPerturbed) SetTrailColor(new Color(0.96f, 0.68f, 0.22f, 0.92f));
            else SetTrailColor(new Color(0.36f, 0.78f, 0.98f, 0.80f));
        }

        if (!recordTrail && orbitTrail != null && orbitTrail.positionCount > 0)
        {
            trailPoints.Clear();
            orbitTrail.positionCount = 0;
        }

        if (recordTrail && Time.time >= nextTrailRecordTime && orbitTrail != null)
        {
            nextTrailRecordTime = Time.time + 0.06f;
            if (trailPoints.Count == 0 || Vector3.Distance(trailPoints[trailPoints.Count - 1], transform.position) > 0.24f)
            {
                trailPoints.Add(transform.position);
                if (trailPoints.Count > MaxTrailPoints) trailPoints.RemoveAt(0);
                orbitTrail.positionCount = trailPoints.Count;
                orbitTrail.SetPositions(trailPoints.ToArray());
            }
        }

        if (floatingLabel != null && Camera.main != null)
        {
            Vector3 dirToCam = floatingLabel.transform.position - Camera.main.transform.position;
            float camDist = dirToCam.magnitude;
            if (camDist > 0.01f)
            {
                floatingLabel.transform.rotation = Quaternion.LookRotation(dirToCam / camDist);
                float adaptiveScale = Mathf.Clamp(camDist * 0.022f, 0.42f, 2.35f);
                floatingLabel.transform.localScale = Vector3.one * adaptiveScale;
            }
            UpdateLabelText();
        }
    }

    // =========================================================================
    // TERMODINÂMICA, CLIMA & ANÁLISE DE EXISTÊNCIA DE VIDA
    // =========================================================================
    public void UpdateThermodynamics(List<CelestialBody> allBodies, float dt)
    {
        if (bodyType == CelestialBodyType.Star)
        {
            if (starLight != null)
            {
                starLight.intensity = Mathf.Clamp(stellarLuminosity * 6.8f, 1.5f, 34f);
                starLight.color = Color.Lerp(GetStarColorFromTemperature(starTemperatureK), Color.white, 0.45f);
            }
            if (Time.time >= nextAllowedTextureRefreshTime && Mathf.Abs(stellarLuminosity - lastRenderedLuminosity) > 0.35f && surfaceMat != null)
            {
                nextAllowedTextureRefreshTime = Time.time + 0.55f;
                lastRenderedLuminosity = stellarLuminosity;
                dynamicSurfaceTex = GenerateRealisticStarTexture(GetStarColorFromTemperature(starTemperatureK));
                surfaceMat.mainTexture = dynamicSurfaceTex;
                if (surfaceMat.HasProperty("_BaseMap")) surfaceMat.SetTexture("_BaseMap", dynamicSurfaceTex);
            }
            return;
        }

        if (bodyType == CelestialBodyType.BlackHole || bodyType == CelestialBodyType.NeutronStar ||
            bodyType == CelestialBodyType.SupernovaNebula || bodyType == CelestialBodyType.Debris)
        {
            climateState = ClimateState.NotApplicable;
            isHabitableForLife = false;
            habitabilityStatusLabel = "Inabitável (Objeto Compacto)";
            return;
        }

        const float EarthRefDistance = 21.5f;
        const float SolarConstantW = 1361.0f;

        float totalRelativeFlux = 0f;
        for (int i = 0; i < allBodies.Count; i++)
        {
            CelestialBody other = allBodies[i];
            if (other == null || other == this) continue;

            if (other.bodyType == CelestialBodyType.Star)
            {
                float dist = Mathf.Max(Vector3.Distance(transform.position, other.transform.position), 2.0f);
                float normalizedDist = dist / EarthRefDistance;
                totalRelativeFlux += other.stellarLuminosity / (normalizedDist * normalizedDist);
            }
            else if (other.bodyType == CelestialBodyType.BlackHole || other.bodyType == CelestialBodyType.NeutronStar)
            {
                float dist = Mathf.Max(Vector3.Distance(transform.position, other.transform.position), 2.0f);
                float normalizedDist = dist / EarthRefDistance;
                totalRelativeFlux += 0.03f / (normalizedDist * normalizedDist);
            }
        }

        incidentSolarFlux = totalRelativeFlux * SolarConstantW;

        float absorbedFactor = Mathf.Max(totalRelativeFlux * (1f - albedo) / 0.70f, 0.0001f);
        float baseEqK = 255.0f * Mathf.Pow(absorbedFactor, 0.25f);
        float naturalGreenhouseK = visualProfile == PlanetVisualProfile.Venus ? 410f : (33.0f * (waterPercentage / 71.0f));
        float totalGreenhouseK = Mathf.Max(0f, naturalGreenhouseK + greenhouseOffsetK);

        if (cataclysmicHeatBonusK > 0.1f)
            cataclysmicHeatBonusK = Mathf.MoveTowards(cataclysmicHeatBonusK, 0f, dt * 28f);

        equilibriumTempK = Mathf.Max(baseEqK + totalGreenhouseK + cataclysmicHeatBonusK, 15.0f);
        surfaceTempK = Mathf.Lerp(surfaceTempK, equilibriumTempK, Mathf.Clamp01(dt * 2.2f + 0.02f));

        EvaluateHabitabilityStatus();

        // Atualização visual climática da Terra em tempo real (Gelo / Habitável / Seca / Estufa / Magma!)
        int desiredVisualMode = 0;
        float tempC = SurfaceTempCelsius;
        if (visualProfile == PlanetVisualProfile.Earth)
        {
            if (tempC < -18f) desiredVisualMode = -2;       // Terra Bola de Neve (Congelada)
            else if (tempC < 0f) desiredVisualMode = -1;    // Era Glacial Severa
            else if (tempC <= 50f) desiredVisualMode = 0;   // Blue Marble Habitável (Água Líquida)
            else if (tempC <= 100f) desiredVisualMode = 1;  // Desertificação / Estresse Térmico
            else if (tempC <= 420f) desiredVisualMode = 2;  // Efeito Estufa Descontrolado (Oceanos Evaporados)
            else desiredVisualMode = 3;                     // Superfície Fundida (Magma)
        }
        else if (bodyType == CelestialBodyType.RockyPlanet || bodyType == CelestialBodyType.DwarfPlanet || bodyType == CelestialBodyType.Moon)
        {
            if (surfaceTempK > Mathf.Max(baselineTempK * 2.1f, 880f)) desiredVisualMode = 3;
        }

        if (Time.time >= nextAllowedTextureRefreshTime && desiredVisualMode != lastClimateVisualMode)
        {
            nextAllowedTextureRefreshTime = Time.time + 0.45f;
            lastClimateVisualMode = desiredVisualMode;
            UpdatePlanetTexture(desiredVisualMode);
        }
    }

    public void EvaluateHabitabilityStatus()
    {
        float tempC = SurfaceTempCelsius;

        if (bodyType == CelestialBodyType.GasGiant || bodyType == CelestialBodyType.IceGiant)
        {
            climateState = tempC < -10f ? ClimateState.FrozenSnowball : ClimateState.RunawayGreenhouse;
            isHabitableForLife = false;
            habitabilityStatusLabel = massEvolutionTier >= 1
                ? "Anã Marrom (Fusão de Deutério)"
                : (bodyType == CelestialBodyType.IceGiant ? "Inabitável (Gigante de Gelo)" : "Inabitável (Gigante Gasoso)");
            return;
        }
        if (bodyType == CelestialBodyType.RockyPlanet && massEvolutionTier >= 1)
        {
            climateState = ClimateState.MoltenMagma;
            isHabitableForLife = false;
            habitabilityStatusLabel = "Anã Fria Degenerada (Ferro/Silicato)";
            return;
        }
        if (bodyType == CelestialBodyType.Star)
        {
            climateState = ClimateState.NotApplicable;
            isHabitableForLife = false;
            habitabilityStatusLabel = "Estrela (Plasma)";
            return;
        }
        if (bodyType == CelestialBodyType.BlackHole || bodyType == CelestialBodyType.NeutronStar)
        {
            climateState = ClimateState.NotApplicable;
            isHabitableForLife = false;
            habitabilityStatusLabel = "Campo Gravitacional Intenso";
            return;
        }

        if (tempC < -18f)
        {
            climateState = ClimateState.FrozenSnowball;
            isHabitableForLife = false;
            habitabilityStatusLabel = "Inabitável (Congelado)";
        }
        else if (tempC < 0f)
        {
            climateState = ClimateState.ColdTundra;
            isHabitableForLife = false;
            habitabilityStatusLabel = "Frio Extremo (Água Sólida)";
        }
        else if (tempC <= 50f)
        {
            climateState = ClimateState.HabitableLiquid;
            if (waterPercentage >= 10f)
            {
                isHabitableForLife = true;
                habitabilityStatusLabel = "Vida Favorável (Água Líquida)";
            }
            else
            {
                isHabitableForLife = false;
                habitabilityStatusLabel = "Temp. Amena (Sem Água/Atmosfera)";
            }
        }
        else if (tempC <= 100f)
        {
            climateState = ClimateState.WarmArid;
            isHabitableForLife = false;
            habitabilityStatusLabel = "Estresse Térmico (Seca Severa)";
        }
        else if (tempC <= 420f)
        {
            climateState = ClimateState.RunawayGreenhouse;
            isHabitableForLife = false;
            habitabilityStatusLabel = "Inabitável (Água Evaporada)";
        }
        else
        {
            climateState = ClimateState.MoltenMagma;
            isHabitableForLife = false;
            habitabilityStatusLabel = "Inabitável (Magma)";
        }
    }

    private void UpdateLabelText()
    {
        if (floatingLabel == null) return;
        bool isSel = (CosmicNBodySimulator.Instance != null && CosmicNBodySimulator.Instance.selectedBody == this);

        if (bodyType == CelestialBodyType.Star)
        {
            floatingLabel.text = isSel
                ? $"<color=#60A5FA><b>[ {bodyName} ]</b></color>\n<size=68%>{CosmicNBodySimulator.FormatMassEarth(mass)} · L={stellarLuminosity:F1} L_Sol</size>"
                : $"<color=#FFE077><b>{bodyName}</b></color>";
        }
        else if (bodyType == CelestialBodyType.BlackHole || bodyType == CelestialBodyType.SupernovaNebula)
        {
            floatingLabel.text = isSel ? $"<color=#F59E0B><b>[ {bodyName} ]</b></color>" : $"<color=#F59E0B><b>{bodyName}</b></color>";
        }
        else if (isSel)
        {
            string lifeCol = isHabitableForLife ? "#34D399" : "#F59E0B";
            string stateTag = isEscapingSystem ? " <color=#F87171>[Escape]</color>" : "";
            floatingLabel.text =
                $"<color=#60A5FA><b>[ {bodyName} ]</b></color>{stateTag}\n" +
                $"<size=68%>{SurfaceTempCelsius:F0}°C  ·  <color={lifeCol}>{habitabilityStatusLabel}</color></size>";
        }
        else if (isEscapingSystem || isCapturedByNonSun)
        {
            string tag = isEscapingSystem ? "<color=#F87171>[Escape]</color>" : "<color=#F59E0B>[Perturbado]</color>";
            floatingLabel.text = $"<b>{bodyName}</b>\n<size=66%>{tag}</size>";
        }
        else
        {
            floatingLabel.text = $"<b>{bodyName}</b>";
        }
    }

    // =========================================================================
    // GERADOR DE TEXTURAS ESFÉRICAS 3D (TERRA BLUE MARBLE REALISTA 512×256!)
    // =========================================================================
    private static float SphereNoise3D(float nx, float ny, float nz, float freq, float seed)
    {
        float x = nx * freq + seed;
        float y = ny * freq + seed * 1.31f;
        float z = nz * freq + seed * 0.73f;
        float nXY = Mathf.PerlinNoise(x + 13.7f, y + 7.3f);
        float nYZ = Mathf.PerlinNoise(y + 29.1f, z + 19.4f);
        float nZX = Mathf.PerlinNoise(z + 41.8f, x + 5.9f);
        return (nXY + nYZ + nZX) * 0.3333333f;
    }

    private static float SphereFbm3D(float nx, float ny, float nz, float baseFreq, float seed)
    {
        float f1 = SphereNoise3D(nx, ny, nz, baseFreq, seed);
        float f2 = SphereNoise3D(nx, ny, nz, baseFreq * 2.15f, seed + 11.3f);
        float f3 = SphereNoise3D(nx, ny, nz, baseFreq * 4.50f, seed + 27.9f);
        return f1 * 0.56f + f2 * 0.30f + f3 * 0.14f;
    }

    private static float EllipticalBlob(float lonDeg, float latDeg, float cLon, float cLat, float rLon, float rLat)
    {
        float dLon = Mathf.DeltaAngle(lonDeg, cLon) / rLon;
        float dLat = (latDeg - cLat) / rLat;
        float d2 = dLon * dLon + dLat * dLat;
        return Mathf.Exp(-d2 * 1.45f);
    }

    private static float SampleEarthContinentMask(float u, float v, float nx, float ny, float nz)
    {
        float lon = (u - 0.5f) * 360f; // -180..+180
        float lat = (v - 0.5f) * 180f; // -90..+90

        // Continentes reais estilizados (Américas, África, Europa, Ásia, Austrália, Groenlândia, Antártida)
        float land = 0f;
        land = Mathf.Max(land, EllipticalBlob(lon, lat, -100f, 44f, 34f, 22f));  // América do Norte
        land = Mathf.Max(land, EllipticalBlob(lon, lat, -60f, -15f, 20f, 32f));  // América do Sul
        land = Mathf.Max(land, EllipticalBlob(lon, lat, -85f, 16f, 12f, 10f));   // América Central
        land = Mathf.Max(land, EllipticalBlob(lon, lat, -42f, 72f, 16f, 10f));   // Groenlândia
        land = Mathf.Max(land, EllipticalBlob(lon, lat, 18f, 6f, 24f, 32f));     // África
        land = Mathf.Max(land, EllipticalBlob(lon, lat, 16f, 52f, 24f, 14f));    // Europa
        land = Mathf.Max(land, EllipticalBlob(lon, lat, 86f, 44f, 48f, 26f));    // Ásia
        land = Mathf.Max(land, EllipticalBlob(lon, lat, 78f, 18f, 14f, 14f));    // Índia
        land = Mathf.Max(land, EllipticalBlob(lon, lat, 134f, -25f, 22f, 14f));  // Austrália
        land = Mathf.Max(land, EllipticalBlob(lon, lat, 0f, -84f, 180f, 14f));   // Antártida

        // Recorte natural do litoral via ruído esférico 3D
        float coastNoise = (SphereFbm3D(nx, ny, nz, 3.8f, 4.7f) - 0.5f) * 0.42f;
        return land + coastNoise;
    }

    public void UpdatePlanetTexture(int climateOverrideMode = 0)
    {
        if (dynamicSurfaceTex == null) return;

        int w = dynamicSurfaceTex.width;
        int h = dynamicSurfaceTex.height;
        Color32[] pixels = new Color32[w * h];

        Vector3[] craterDirs = null;
        float[] craterRadii = null;
        if (visualProfile == PlanetVisualProfile.Mercury || visualProfile == PlanetVisualProfile.Mars ||
            visualProfile == PlanetVisualProfile.Moon || visualProfile == PlanetVisualProfile.Asteroid)
        {
            int cCount = visualProfile == PlanetVisualProfile.Mars ? 12 : 24;
            craterDirs = new Vector3[cCount];
            craterRadii = new float[cCount];
            Random.State prevState = Random.state;
            Random.InitState(visualProfile == PlanetVisualProfile.Moon ? 9123 : (visualProfile == PlanetVisualProfile.Mercury ? 7711 : 4409));
            for (int c = 0; c < cCount; c++)
            {
                craterDirs[c] = Random.onUnitSphere;
                craterRadii[c] = Random.Range(0.08f, visualProfile == PlanetVisualProfile.Mars ? 0.20f : 0.28f);
            }
            Random.state = prevState;
        }

        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            float latRad = (v - 0.5f) * Mathf.PI;
            float cosLat = Mathf.Cos(latRad);
            float sinLat = Mathf.Sin(latRad);
            float absLat = Mathf.Abs(sinLat);

            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float lonRad = u * Mathf.PI * 2f;
                float nx = cosLat * Mathf.Cos(lonRad);
                float ny = sinLat;
                float nz = cosLat * Mathf.Sin(lonRad);

                Color col = SamplePlanetProfileColor(nx, ny, nz, u, v, absLat, craterDirs, craterRadii, climateOverrideMode);
                col.a = 1f;
                pixels[y * w + x] = col;
            }
        }

        dynamicSurfaceTex.SetPixels32(pixels);
        dynamicSurfaceTex.Apply();
    }

    private Color SamplePlanetProfileColor(float nx, float ny, float nz, float u, float v, float absLat, Vector3[] craterDirs, float[] craterRadii, int climateMode)
    {
        switch (visualProfile)
        {
            case PlanetVisualProfile.Earth:
            {
                float mask = SampleEarthContinentMask(u, v, nx, ny, nz);
                float detail = SphereNoise3D(nx, ny, nz, 8.5f, 11.4f);

                // Resposta visual climática direta da Terra!
                if (climateMode == 3) // Magma
                {
                    float lava = SphereFbm3D(nx, ny, nz, 5.5f, 8.2f);
                    return lava < 0.45f
                        ? Color.Lerp(new Color(1.0f, 0.40f, 0.05f), new Color(1.0f, 0.88f, 0.26f), (0.45f - lava) * 2.2f)
                        : Color.Lerp(new Color(0.14f, 0.05f, 0.04f), new Color(0.82f, 0.22f, 0.04f), (lava - 0.45f) * 1.4f);
                }
                if (climateMode == 2) // Estufa Descontrolada (>100°C — oceanos evaporados!)
                {
                    float haze = SphereFbm3D(nx, ny * 1.6f, nz, 4.2f, 14.1f);
                    Color dryCrust = mask > 0.46f ? new Color(0.58f, 0.34f, 0.16f) : new Color(0.42f, 0.26f, 0.14f);
                    Color steamCloud = new Color(0.88f, 0.72f, 0.44f);
                    return Color.Lerp(dryCrust, steamCloud, Mathf.Clamp01(haze * 0.72f));
                }

                float iceLatThreshold = climateMode == -2 ? 0.0f : (climateMode == -1 ? 0.46f : (climateMode == 1 ? 0.96f : 0.82f));
                Color iceCap = new Color(0.93f, 0.96f, 0.99f);

                if (absLat > iceLatThreshold - detail * 0.06f)
                {
                    if (climateMode == -2)
                    {
                        Color glacialBlue = new Color(0.70f, 0.85f, 0.96f);
                        return Color.Lerp(glacialBlue, iceCap, detail * 0.8f + (mask > 0.48f ? 0.25f : 0f));
                    }
                    return iceCap;
                }

                float seaLevel = climateMode == 1 ? 0.38f : 0.48f; // Seca reduz oceanos!
                Color deepOcean = new Color(0.02f, 0.14f, 0.38f);
                Color midOcean = new Color(0.04f, 0.26f, 0.56f);
                Color coastalShelf = new Color(0.08f, 0.48f, 0.68f);
                Color lushForest = climateMode == 1 ? new Color(0.42f, 0.44f, 0.20f) : new Color(0.10f, 0.46f, 0.18f);
                Color deepJungle = climateMode == 1 ? new Color(0.32f, 0.34f, 0.16f) : new Color(0.06f, 0.34f, 0.12f);
                Color desertOchre = new Color(0.76f, 0.62f, 0.34f);
                Color highlandBrown = new Color(0.50f, 0.44f, 0.36f);

                Color c;
                if (mask < seaLevel)
                {
                    float depthT = Mathf.Clamp01(mask / seaLevel);
                    c = depthT < 0.78f
                        ? Color.Lerp(deepOcean, midOcean, depthT / 0.78f)
                        : Color.Lerp(midOcean, coastalShelf, (depthT - 0.78f) / 0.22f);
                }
                else
                {
                    float elev = Mathf.Clamp01((mask - seaLevel) / 0.52f);
                    float desertBelt = Mathf.Clamp01(1f - Mathf.Abs(absLat - 0.34f) * 3.8f);
                    float dryFactor = climateMode == 1 ? Mathf.Clamp01(desertBelt * 0.9f + 0.52f) : desertBelt * detail * 1.25f;
                    Color veg = Color.Lerp(deepJungle, lushForest, detail);
                    Color landBase = Color.Lerp(veg, desertOchre, Mathf.Clamp01(dryFactor));
                    c = elev < 0.68f ? landBase : Color.Lerp(landBase, highlandBrown, (elev - 0.68f) / 0.32f);
                }

                // Nuvens finas e realistas (deixando os continentes 100% visíveis!)
                if (climateMode == 0 || climateMode == -1)
                {
                    float clouds = SphereFbm3D(nx, ny * 1.6f, nz, 5.2f, 19.7f);
                    if (clouds > 0.66f)
                        c = Color.Lerp(c, new Color(0.98f, 0.99f, 1.0f), Mathf.Clamp01((clouds - 0.66f) * 3.6f) * 0.62f);
                }
                return c;
            }

            case PlanetVisualProfile.Mercury:
            case PlanetVisualProfile.Moon:
            {
                bool isMoon = visualProfile == PlanetVisualProfile.Moon;
                float fbm = SphereFbm3D(nx, ny, nz, isMoon ? 2.6f : 3.6f, isMoon ? 9.4f : 1.7f);
                Color darkRegolith = isMoon ? new Color(0.28f, 0.29f, 0.32f) : new Color(0.32f, 0.31f, 0.33f);
                Color midRegolith = isMoon ? new Color(0.68f, 0.68f, 0.69f) : new Color(0.56f, 0.54f, 0.52f);
                Color brightHighland = isMoon ? new Color(0.88f, 0.87f, 0.85f) : new Color(0.76f, 0.73f, 0.70f);
                Color c = fbm < 0.46f ? Color.Lerp(darkRegolith, midRegolith, fbm / 0.46f)
                                      : Color.Lerp(midRegolith, brightHighland, (fbm - 0.46f) / 0.54f);
                if (craterDirs != null)
                {
                    Vector3 p = new Vector3(nx, ny, nz);
                    for (int i = 0; i < craterDirs.Length; i++)
                    {
                        float d = Vector3.Distance(p, craterDirs[i]);
                        float cr = craterRadii[i];
                        if (d < cr)
                        {
                            float t = d / cr;
                            if (t < 0.72f) c *= Mathf.Lerp(0.62f, 0.86f, t / 0.72f);
                            else c = Color.Lerp(c, new Color(0.92f, 0.90f, 0.86f), (1f - Mathf.Abs(t - 0.86f) / 0.14f) * 0.55f);
                        }
                    }
                }
                return c;
            }

            case PlanetVisualProfile.Asteroid:
            {
                float fbm = SphereFbm3D(nx, ny, nz, 4.8f, 22.1f);
                Color c = Color.Lerp(new Color(0.24f, 0.20f, 0.18f), new Color(0.54f, 0.47f, 0.40f), fbm);
                if (craterDirs != null)
                {
                    Vector3 p = new Vector3(nx, ny, nz);
                    for (int i = 0; i < craterDirs.Length; i++)
                    {
                        float d = Vector3.Distance(p, craterDirs[i]);
                        if (d < craterRadii[i]) c *= Mathf.Lerp(0.55f, 1.05f, d / craterRadii[i]);
                    }
                }
                return c;
            }

            case PlanetVisualProfile.Comet:
                return Color.Lerp(new Color(0.32f, 0.62f, 0.82f), new Color(0.90f, 0.98f, 1.0f), SphereFbm3D(nx, ny, nz, 4.2f, 14.5f));

            case PlanetVisualProfile.Venus:
            {
                float swirl = SphereFbm3D(nx, ny * 2.2f, nz, 3.0f, 5.2f);
                float chevron = Mathf.Sin((v * 14f) + Mathf.Abs(v - 0.5f) * 10f + (swirl - 0.5f) * 4.5f) * 0.5f + 0.5f;
                float fine = SphereNoise3D(nx, ny * 3.5f, nz, 6.2f, 9.1f);
                Color c = Color.Lerp(new Color(0.68f, 0.44f, 0.16f), new Color(0.88f, 0.65f, 0.28f), chevron);
                return Color.Lerp(c, new Color(0.98f, 0.88f, 0.60f), Mathf.Clamp01(fine * 0.75f + (1f - absLat) * 0.18f));
            }

            case PlanetVisualProfile.Mars:
            {
                float fbm = SphereFbm3D(nx, ny, nz, 2.8f, 12.4f);
                float dust = SphereNoise3D(nx, ny, nz, 7.2f, 21.1f);
                if (absLat > 0.90f - dust * 0.04f) return new Color(0.96f, 0.95f, 0.94f);
                Color c = fbm < 0.44f
                    ? Color.Lerp(new Color(0.45f, 0.16f, 0.08f), new Color(0.82f, 0.32f, 0.14f), fbm / 0.44f)
                    : Color.Lerp(new Color(0.82f, 0.32f, 0.14f), new Color(0.92f, 0.50f, 0.25f), (fbm - 0.44f) / 0.56f);
                if (Mathf.Abs(ny + 0.12f) < 0.045f && u > 0.22f && u < 0.46f)
                    c = Color.Lerp(c, new Color(0.28f, 0.09f, 0.05f), 0.65f);
                return c;
            }

            case PlanetVisualProfile.Jupiter:
            {
                float turb = (SphereFbm3D(nx * 1.4f, ny * 4.5f, nz * 1.4f, 3.2f, 4.1f) - 0.5f) * 0.11f;
                float latMod = v + turb;
                float band1 = Mathf.Sin(latMod * 34f) * 0.5f + 0.5f;
                float band2 = Mathf.Cos(latMod * 68f + 0.8f) * 0.5f + 0.5f;
                float eddy = SphereNoise3D(nx * 2.5f, ny * 6.0f, nz * 2.5f, 4.0f, 15.3f);
                Color c = Color.Lerp(new Color(0.82f, 0.55f, 0.34f), new Color(0.95f, 0.88f, 0.76f), band1);
                c = Color.Lerp(c, new Color(0.68f, 0.32f, 0.18f), band2 * 0.45f * (1f - absLat * 0.5f));
                c = Color.Lerp(c, new Color(0.95f, 0.88f, 0.76f), eddy * 0.20f);
                if (absLat > 0.76f) c = Color.Lerp(c, new Color(0.46f, 0.44f, 0.48f), (absLat - 0.76f) / 0.24f * 0.78f);

                float du = Mathf.Min(Mathf.Abs(u - 0.34f), 1f - Mathf.Abs(u - 0.34f));
                float dv = (v - 0.36f) * 1.9f;
                float spotD = Mathf.Sqrt(du * du * 0.65f + dv * dv);
                if (spotD < 0.085f)
                {
                    float st = 1f - (spotD / 0.085f);
                    Color spotCol = Color.Lerp(new Color(0.94f, 0.44f, 0.24f), new Color(0.76f, 0.18f, 0.10f), Mathf.Pow(st, 0.7f));
                    c = Color.Lerp(c, spotCol, Mathf.SmoothStep(0f, 1f, st * 1.4f));
                }
                return c;
            }

            case PlanetVisualProfile.Saturn:
            {
                float subtleWave = (SphereNoise3D(nx, ny * 3.0f, nz, 3.0f, 7.7f) - 0.5f) * 0.035f;
                float latMod = v + subtleWave;
                float b1 = Mathf.Sin(latMod * 26f) * 0.5f + 0.5f;
                float b2 = Mathf.Cos(latMod * 52f) * 0.5f + 0.5f;
                Color c = Color.Lerp(new Color(0.85f, 0.73f, 0.48f), new Color(0.96f, 0.89f, 0.68f), b1 * 0.75f + b2 * 0.25f);
                c = Color.Lerp(c, new Color(0.74f, 0.63f, 0.43f), (1f - b1) * 0.35f);
                if (absLat > 0.78f) c = Color.Lerp(c, new Color(0.54f, 0.60f, 0.62f), (absLat - 0.78f) / 0.22f * 0.65f);
                return c;
            }

            case PlanetVisualProfile.Uranus:
            {
                float band = Mathf.Sin(v * 14f) * 0.5f + 0.5f;
                float haze = SphereNoise3D(nx, ny * 2f, nz, 2.5f, 2.3f);
                Color c = Color.Lerp(new Color(0.45f, 0.85f, 0.90f), new Color(0.68f, 0.95f, 0.97f), band * 0.65f + haze * 0.35f);
                if (absLat > 0.68f) c = Color.Lerp(c, new Color(0.80f, 0.97f, 0.99f), (absLat - 0.68f) / 0.32f * 0.45f);
                return c;
            }

            case PlanetVisualProfile.Neptune:
            {
                float turb = (SphereNoise3D(nx, ny * 4f, nz, 4.0f, 11.9f) - 0.5f) * 0.05f;
                float band = Mathf.Sin((v + turb) * 22f) * 0.5f + 0.5f;
                Color c = Color.Lerp(new Color(0.08f, 0.20f, 0.68f), new Color(0.16f, 0.38f, 0.92f), band);
                c = Color.Lerp(c, new Color(0.32f, 0.60f, 0.98f), Mathf.Pow(band, 3f) * 0.45f);
                float du = Mathf.Min(Mathf.Abs(u - 0.58f), 1f - Mathf.Abs(u - 0.58f));
                float dv = (v - 0.39f) * 1.8f;
                float darkSpot = Mathf.Sqrt(du * du + dv * dv);
                if (darkSpot < 0.07f) c = Color.Lerp(c, new Color(0.04f, 0.09f, 0.38f), (1f - darkSpot / 0.07f) * 0.82f);
                return c;
            }

            case PlanetVisualProfile.Pluto:
            {
                float fbm = SphereFbm3D(nx, ny, nz, 3.2f, 6.4f);
                Color c = Color.Lerp(new Color(0.46f, 0.25f, 0.18f), new Color(0.82f, 0.72f, 0.62f), fbm);
                float hx = (u - 0.28f) * 8.5f; float hy = (v - 0.52f) * 7.2f;
                if (Mathf.Pow(hx * hx + hy * hy - 0.75f, 3f) - hx * hx * hy * hy * hy < 0f)
                    c = Color.Lerp(c, new Color(0.97f, 0.94f, 0.88f), 0.92f);
                return c;
            }

            default:
                return Color.Lerp(baseDryColor, baseSecondaryColor, SphereFbm3D(nx, ny, nz, 3.4f, noiseSeedOffset));
        }
    }

    private Texture2D GenerateRealisticStarTexture(Color starColor)
    {
        int w = 320, h = 160;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Repeat; tex.filterMode = FilterMode.Bilinear;
        Color32[] pixels = new Color32[w * h];
        Color coreHot = Color.Lerp(starColor, Color.white, 0.68f);
        Color granDark = Color.Lerp(starColor, new Color(0.75f, 0.18f, 0.02f), 0.55f);
        Color sunspotCol = starColor * 0.24f; sunspotCol.a = 1f;

        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            float latRad = (v - 0.5f) * Mathf.PI;
            float cosLat = Mathf.Cos(latRad), sinLat = Mathf.Sin(latRad), absLat = Mathf.Abs(sinLat);
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float lonRad = u * Mathf.PI * 2f;
                float nx = cosLat * Mathf.Cos(lonRad), ny = sinLat, nz = cosLat * Mathf.Sin(lonRad);
                float g1 = SphereNoise3D(nx, ny, nz, 5.5f, noiseSeedOffset);
                float g2 = SphereNoise3D(nx, ny, nz, 13.0f, noiseSeedOffset + 9.2f);
                float g3 = SphereNoise3D(nx, ny, nz, 26.0f, noiseSeedOffset + 17.4f);
                float cell = g1 * 0.45f + g2 * 0.35f + g3 * 0.20f;
                Color c = cell < 0.48f ? Color.Lerp(granDark, starColor, cell / 0.48f) : Color.Lerp(starColor, coreHot, (cell - 0.48f) / 0.52f);
                if (absLat > 0.12f && absLat < 0.52f && g1 < 0.25f && g2 < 0.34f) c = Color.Lerp(sunspotCol, c, g1 / 0.25f);
                c.a = 1f; pixels[y * w + x] = c;
            }
        }
        tex.SetPixels32(pixels); tex.Apply();
        return tex;
    }

    private static Texture2D GenerateSoftRadialGlowTexture(int size, float falloffPow)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp; tex.filterMode = FilterMode.Bilinear;
        Color32[] pixels = new Color32[size * size];
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f); float maxR = size * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center) / maxR), falloffPow));
        tex.SetPixels32(pixels); tex.Apply();
        return tex;
    }

    private static Texture2D GenerateHabitableZoneStripTexture()
    {
        int w = 128, h = 4;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp; tex.filterMode = FilterMode.Bilinear;
        Color32[] pixels = new Color32[w * h];
        for (int x = 0; x < w; x++)
        {
            float t = x / (float)(w - 1);
            float alpha = Mathf.Pow(Mathf.Sin(t * Mathf.PI), 1.35f);
            Color col = Color.Lerp(new Color(0.95f, 0.65f, 0.18f), new Color(0.18f, 0.98f, 0.52f), Mathf.Clamp01(t * 2.5f));
            if (t > 0.68f) col = Color.Lerp(col, new Color(0.28f, 0.72f, 1.0f), (t - 0.68f) / 0.32f);
            col.a = alpha;
            for (int y = 0; y < h; y++) pixels[y * w + x] = col;
        }
        tex.SetPixels32(pixels); tex.Apply();
        return tex;
    }

    private static Texture2D GenerateRadialRingStripTexture(bool isUranus)
    {
        int w = 256, h = 8;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp; tex.filterMode = FilterMode.Bilinear;
        Color32[] pixels = new Color32[w * h];
        for (int x = 0; x < w; x++)
        {
            float t = x / (float)(w - 1);
            Color c;
            if (isUranus)
            {
                float r1 = Mathf.Exp(-Mathf.Pow((t - 0.24f) / 0.04f, 2f)) * 0.45f;
                float r2 = Mathf.Exp(-Mathf.Pow((t - 0.52f) / 0.05f, 2f)) * 0.55f;
                float r3 = Mathf.Exp(-Mathf.Pow((t - 0.80f) / 0.045f, 2f)) * 0.72f;
                c = new Color(0.75f, 0.96f, 1.0f, Mathf.Clamp01(r1 + r2 + r3));
            }
            else
            {
                float alpha = 0f;
                Color ringCol = new Color(0.92f, 0.84f, 0.66f);
                if (t >= 0.02f && t < 0.20f) { ringCol = new Color(0.58f, 0.52f, 0.44f); alpha = Mathf.Lerp(0.05f, 0.34f, (t - 0.02f) / 0.18f); }
                else if (t >= 0.20f && t < 0.62f) { float fine = Mathf.Sin(t * 145f) * 0.12f; ringCol = Color.Lerp(new Color(0.96f, 0.88f, 0.70f), new Color(0.84f, 0.72f, 0.52f), 0.35f + fine); alpha = Mathf.Clamp01(0.86f + fine); }
                else if (t >= 0.62f && t < 0.69f) { ringCol = new Color(0.25f, 0.22f, 0.18f); alpha = 0.04f; }
                else if (t >= 0.69f && t < 0.96f) { float encke = (t > 0.87f && t < 0.89f) ? 0.08f : 1.0f; float fine = Mathf.Sin(t * 120f) * 0.10f; ringCol = Color.Lerp(new Color(0.88f, 0.80f, 0.64f), new Color(0.76f, 0.68f, 0.54f), 0.35f + fine); alpha = Mathf.Clamp01(0.68f + fine) * encke; }
                c = new Color(ringCol.r, ringCol.g, ringCol.b, alpha);
            }
            for (int y = 0; y < h; y++) pixels[y * w + x] = c;
        }
        tex.SetPixels32(pixels); tex.Apply();
        return tex;
    }

    private static Texture2D GenerateAccretionStripTexture()
    {
        int w = 256, h = 64;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapModeU = TextureWrapMode.Clamp; tex.wrapModeV = TextureWrapMode.Repeat; tex.filterMode = FilterMode.Bilinear;
        Color32[] pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = y / (float)h;
            for (int x = 0; x < w; x++)
            {
                float t = x / (float)(w - 1);
                float spiral = Mathf.Sin((v * 4f + t * 5.5f) * Mathf.PI * 2f) * 0.18f + 0.82f;
                Color c = t < 0.35f ? Color.Lerp(new Color(1.0f, 0.97f, 0.82f, 0.95f), new Color(1.0f, 0.50f, 0.10f, 0.85f), t / 0.35f)
                                    : Color.Lerp(new Color(1.0f, 0.50f, 0.10f, 0.85f), new Color(0.65f, 0.10f, 0.02f, 0.0f), (t - 0.35f) / 0.65f);
                c.a *= spiral * Mathf.Clamp01(t * 14f) * Mathf.Clamp01((1f - t) * 4f);
                pixels[y * w + x] = c;
            }
        }
        tex.SetPixels32(pixels); tex.Apply();
        return tex;
    }

    public static Color GetStarColorFromTemperature(float tempK)
    {
        if (tempK < 3900f) return new Color(1.0f, 0.34f, 0.14f);
        if (tempK < 5200f) return new Color(1.0f, 0.68f, 0.30f);
        if (tempK < 6500f) return new Color(1.0f, 0.88f, 0.45f);
        if (tempK < 10000f) return new Color(0.92f, 0.96f, 1.0f);
        return new Color(0.55f, 0.82f, 1.0f);
    }
}
