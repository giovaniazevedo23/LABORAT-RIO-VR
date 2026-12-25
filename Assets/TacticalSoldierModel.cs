using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public static class TacticalSoldierModel
{
    private static Mesh sharedMesh;
    private static Material sharedMaterial;

    public static Mesh GetSharedMesh()
    {
        if (sharedMesh != null) return sharedMesh;

        string text = null;

#if UNITY_EDITOR
        string path = Path.Combine(Application.dataPath, "Models/Soldier_Tactical.obj");
        if (File.Exists(path))
        {
            text = File.ReadAllText(path);
        }
#endif

        if (string.IsNullOrEmpty(text))
        {
            TextAsset asset = Resources.Load<TextAsset>("Models/Soldier_Tactical");
            if (asset != null) text = asset.text;
        }

        if (string.IsNullOrEmpty(text))
        {
            Debug.LogError("[TacticalSoldierModel] Nao foi possivel carregar Soldier_Tactical.obj ou .txt!");
            return null;
        }

        sharedMesh = ParseObjText(text);
        if (sharedMesh != null)
        {
            sharedMesh.name = "Mesh_Soldier_Tactical";
        }
        return sharedMesh;
    }

    public static Material GetSharedMaterial()
    {
        if (sharedMaterial != null) return sharedMaterial;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        sharedMaterial = new Material(shader);
        sharedMaterial.name = "MAT_Soldier_Tactical";

        Texture2D diffTex = Resources.Load<Texture2D>("Textures/TEX_Soldier_Tactical_Diffuse");
        Texture2D emitTex = Resources.Load<Texture2D>("Textures/TEX_Soldier_Tactical_Emission");

#if UNITY_EDITOR
        if (diffTex == null) diffTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/TEX_Soldier_Tactical_Diffuse.png");
        if (emitTex == null) emitTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/TEX_Soldier_Tactical_Emission.png");
#endif

        if (diffTex != null)
        {
            sharedMaterial.SetTexture("_BaseMap", diffTex);
            sharedMaterial.SetColor("_BaseColor", Color.white);
        }
        else
        {
            sharedMaterial.SetColor("_BaseColor", new Color(0.35f, 0.38f, 0.32f));
        }

        // Desativa emissão no peito para eliminar bolinhas de lâmpada e manter camuflagem militar realista
        sharedMaterial.SetColor("_EmissionColor", Color.black);
        sharedMaterial.DisableKeyword("_EMISSION");

        sharedMaterial.SetFloat("_Metallic", 0.25f);
        sharedMaterial.SetFloat("_Smoothness", 0.45f);

        return sharedMaterial;
    }

    public static GameObject BuildSoldierHierarchy(GameObject root, out Transform muzzlePoint, out GameObject flash, out Light flashLight)
    {
        // 1. Limpa nós anteriores
        for (int i = root.transform.childCount - 1; i >= 0; i--)
        {
            var child = root.transform.GetChild(i);
            if (Application.isPlaying) UnityEngine.Object.Destroy(child.gameObject);
            else UnityEngine.Object.DestroyImmediate(child.gameObject);
        }

        // 2. Modelo 3D com malha poligonal contínua realista
        GameObject modelObj = new GameObject("Soldier_Realistic_Mesh");
        modelObj.transform.SetParent(root.transform, false);
        modelObj.transform.localPosition = Vector3.zero;
        modelObj.transform.localRotation = Quaternion.identity;

        Mesh mesh = GetSharedMesh();
        Material mat = GetSharedMaterial();

        var mf = modelObj.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;

        var mr = modelObj.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;

        // 3. Brilho das lentes e ombros gerado 100% via Textura Emissiva PBR (_EmissionColor)
        // Sem luzes PointLight desnecessárias para eliminar ícones de lâmpadas (Gizmos do Editor) e otimizar VR.

        // 4. Hitbox Principal de Corpo Inteiro no Root do Soldado
        var ts = root.GetComponent<TacticalSoldier>();
        var rootCap = root.GetComponent<CapsuleCollider>();
        if (rootCap == null) rootCap = root.AddComponent<CapsuleCollider>();
        rootCap.center = new Vector3(0f, 0.95f, 0.04f);
        rootCap.height = 1.9f;
        rootCap.radius = 0.35f;

        // 5. Hitboxes táticas segmentadas de combate balístico
        // Cabeça (Headshot - 100% de dano / Eliminação Imediata)
        GameObject headBox = new GameObject("Hitbox_Cabeca");
        headBox.transform.SetParent(root.transform, false);
        headBox.transform.localPosition = new Vector3(0f, 1.62f, 0.06f);
        var sc = headBox.AddComponent<SphereCollider>();
        sc.radius = 0.20f;
        var hbHead = headBox.AddComponent<SoldierHitbox>();
        hbHead.soldier = ts;
        hbHead.damageMultiplier = 100f;
        hbHead.isHeadshot = true;

        // Torso / Colete Balístico (60 de dano)
        GameObject torsoBox = new GameObject("Hitbox_Torso");
        torsoBox.transform.SetParent(root.transform, false);
        torsoBox.transform.localPosition = new Vector3(0f, 1.15f, 0.04f);
        var bcTorso = torsoBox.AddComponent<BoxCollider>();
        bcTorso.size = new Vector3(0.52f, 0.55f, 0.38f);
        var hbTorso = torsoBox.AddComponent<SoldierHitbox>();
        hbTorso.soldier = ts;
        hbTorso.damageMultiplier = 60f;
        hbTorso.isHeadshot = false;

        // Pernas (40 de dano)
        GameObject legsBox = new GameObject("Hitbox_Pernas");
        legsBox.transform.SetParent(root.transform, false);
        legsBox.transform.localPosition = new Vector3(0f, 0.45f, 0.02f);
        var bcLegs = legsBox.AddComponent<BoxCollider>();
        bcLegs.size = new Vector3(0.55f, 0.88f, 0.42f);
        var hbLegs = legsBox.AddComponent<SoldierHitbox>();
        hbLegs.soldier = ts;
        hbLegs.damageMultiplier = 40f;
        hbLegs.isHeadshot = false;

        // 6. Muzzle Point e Muzzle Flash do Fuzil M4
        GameObject muzzle = new GameObject("MuzzlePoint");
        muzzle.transform.SetParent(root.transform, false);
        muzzle.transform.localPosition = new Vector3(0.09f, 1.21f, 1.08f);
        muzzlePoint = muzzle.transform;

        GameObject flashObj = GameObject.CreatePrimitive(PrimitiveType.Quad);
        flashObj.name = "Enemy_Muzzle_Flash";
        flashObj.transform.SetParent(muzzle.transform, false);
        flashObj.transform.localPosition = Vector3.forward * 0.05f;
        flashObj.transform.localScale = Vector3.one * 0.28f;
        UnityEngine.Object.DestroyImmediate(flashObj.GetComponent<Collider>());

        Material flashMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        flashMat.SetColor("_BaseColor", new Color(1.0f, 0.85f, 0.2f, 1f));
        flashObj.GetComponent<MeshRenderer>().sharedMaterial = flashMat;

        flashObj.SetActive(false);
        flash = flashObj;
        flashLight = null;

        return modelObj;
    }

    private static Mesh ParseObjText(string objText)
    {
        List<Vector3> rawPositions = new List<Vector3>();
        List<Vector2> rawUVs = new List<Vector2>();
        List<Vector3> rawNormals = new List<Vector3>();

        List<Vector3> outVerts = new List<Vector3>();
        List<Vector2> outUVs = new List<Vector2>();
        List<Vector3> outNormals = new List<Vector3>();
        List<int> outTris = new List<int>();

        Dictionary<string, int> tupleToIdx = new Dictionary<string, int>(8192);

        using (StringReader reader = new StringReader(objText))
        {
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                line = line.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;

                if (line.StartsWith("v "))
                {
                    string[] parts = line.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 4)
                    {
                        float x = float.Parse(parts[1], CultureInfo.InvariantCulture);
                        float y = float.Parse(parts[2], CultureInfo.InvariantCulture);
                        float z = float.Parse(parts[3], CultureInfo.InvariantCulture);
                        rawPositions.Add(new Vector3(x, y, z));
                    }
                }
                else if (line.StartsWith("vt "))
                {
                    string[] parts = line.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 3)
                    {
                        float u = float.Parse(parts[1], CultureInfo.InvariantCulture);
                        float v = float.Parse(parts[2], CultureInfo.InvariantCulture);
                        rawUVs.Add(new Vector2(u, v));
                    }
                }
                else if (line.StartsWith("vn "))
                {
                    string[] parts = line.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 4)
                    {
                        float x = float.Parse(parts[1], CultureInfo.InvariantCulture);
                        float y = float.Parse(parts[2], CultureInfo.InvariantCulture);
                        float z = float.Parse(parts[3], CultureInfo.InvariantCulture);
                        rawNormals.Add(new Vector3(x, y, z));
                    }
                }
                else if (line.StartsWith("f "))
                {
                    string[] tokens = line.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (tokens.Length < 4) continue;

                    int[] faceIndices = new int[tokens.Length - 1];
                    for (int i = 1; i < tokens.Length; i++)
                    {
                        string token = tokens[i];
                        if (tupleToIdx.TryGetValue(token, out int existingIdx))
                        {
                            faceIndices[i - 1] = existingIdx;
                        }
                        else
                        {
                            string[] elements = token.Split('/');
                            int vIdx = int.Parse(elements[0]) - 1;
                            int vtIdx = (elements.Length > 1 && !string.IsNullOrEmpty(elements[1])) ? int.Parse(elements[1]) - 1 : -1;
                            int vnIdx = (elements.Length > 2 && !string.IsNullOrEmpty(elements[2])) ? int.Parse(elements[2]) - 1 : -1;

                            Vector3 pos = vIdx >= 0 && vIdx < rawPositions.Count ? rawPositions[vIdx] : Vector3.zero;
                            Vector2 uv = vtIdx >= 0 && vtIdx < rawUVs.Count ? rawUVs[vtIdx] : Vector2.zero;
                            Vector3 n = vnIdx >= 0 && vnIdx < rawNormals.Count ? rawNormals[vnIdx] : Vector3.up;

                            int newIdx = outVerts.Count;
                            outVerts.Add(pos);
                            outUVs.Add(uv);
                            outNormals.Add(n);

                            tupleToIdx[token] = newIdx;
                            faceIndices[i - 1] = newIdx;
                        }
                    }

                    // Triangulação em fan (caso venham quads ou mais)
                    for (int t = 1; t < faceIndices.Length - 1; t++)
                    {
                        outTris.Add(faceIndices[0]);
                        outTris.Add(faceIndices[t]);
                        outTris.Add(faceIndices[t + 1]);
                    }
                }
            }
        }

        Mesh m = new Mesh();
        m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.SetVertices(outVerts);
        m.SetUVs(0, outUVs);
        m.SetNormals(outNormals);
        m.SetTriangles(outTris, 0);
        m.RecalculateBounds();
        return m;
    }
}
