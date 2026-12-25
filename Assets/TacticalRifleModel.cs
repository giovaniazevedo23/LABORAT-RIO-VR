using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class TacticalRifleModel : MonoBehaviour
{
    private static GameObject activeMuzzleFlash;
    private static Light muzzleLight;

    public static GameObject BuildTacticalRifle(Transform parent)
    {
        // Remove quaisquer modelos anteriores
        string[] oldNames = { "Tactical_Assault_Rifle", "Blaster_SciFi_Pro", "BlasterMesh", "corpoarma", "canoarma", "cabo" };
        foreach (var old in oldNames)
        {
            var t = parent.Find(old);
            if (t != null)
            {
                if (Application.isPlaying) Destroy(t.gameObject);
                else DestroyImmediate(t.gameObject);
            }
        }

        GameObject root = new GameObject("Tactical_Assault_Rifle");
        root.transform.SetParent(parent, false);

        // Posicionado e alinhado exatamente como na imagem 2 (perspectiva de primeira pessoa)
        root.transform.localPosition = new Vector3(0.08f, -0.10f, 0.22f);
        root.transform.localRotation = Quaternion.Euler(0f, -2.5f, 0f);
        root.transform.localScale = Vector3.one * 1.15f;

        // Materiais
        Material matGunBlack = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        matGunBlack.name = "MAT_Rifle_GunBlack";
        matGunBlack.SetColor("_BaseColor", new Color(0.12f, 0.13f, 0.15f));
        matGunBlack.SetFloat("_Metallic", 0.75f);
        matGunBlack.SetFloat("_Smoothness", 0.65f);

        Material matGunSteel = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        matGunSteel.name = "MAT_Rifle_Steel";
        matGunSteel.SetColor("_BaseColor", new Color(0.35f, 0.38f, 0.42f));
        matGunSteel.SetFloat("_Metallic", 0.92f);
        matGunSteel.SetFloat("_Smoothness", 0.8f);

        Material matGlove = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        matGlove.name = "MAT_Tactical_Glove";
        matGlove.SetColor("_BaseColor", new Color(0.14f, 0.15f, 0.17f));
        matGlove.SetFloat("_Metallic", 0.15f);
        matGlove.SetFloat("_Smoothness", 0.35f);

        Material matFlesh = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        matFlesh.SetColor("_BaseColor", new Color(0.78f, 0.58f, 0.48f));

        Material matReticle = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        matReticle.name = "MAT_HoloReticle_Unlit";
        matReticle.SetColor("_BaseColor", new Color(1.0f, 0.2f, 0.1f, 1f));
        Texture2D retTex = Resources.Load<Texture2D>("Textures/TEX_HoloReticle");
#if UNITY_EDITOR
        if (retTex == null)
        {
            retTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/TEX_HoloReticle.png");
        }
#endif
        if (retTex != null)
        {
            matReticle.SetTexture("_BaseMap", retTex);
            matReticle.SetFloat("_Surface", 1); // Transparent
            matReticle.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            matReticle.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            matReticle.SetInt("_ZWrite", 0);
            matReticle.renderQueue = 3000;
        }

        // =========================================================================
        // 1. RECEPTOR PRINCIPAL (Upper & Lower Receiver da M4/AR-15)
        // =========================================================================
        CreateBox(root, "Receptor_Inferior", new Vector3(0f, 0f, 0.12f), new Vector3(0.065f, 0.08f, 0.22f), matGunBlack);
        CreateBox(root, "Receptor_Superior", new Vector3(0f, 0.055f, 0.14f), new Vector3(0.055f, 0.05f, 0.26f), matGunBlack);
        CreateBox(root, "Defletor_Cartuchos", new Vector3(0.035f, 0.055f, 0.10f), new Vector3(0.02f, 0.03f, 0.05f), matGunBlack);

        // =========================================================================
        // 2. GUARDA-MÃO TÁTICO & TRILHO PICATINNY (Handguard com trilhos)
        // =========================================================================
        CreateBox(root, "Guarda_Mao_Tatico", new Vector3(0f, 0.045f, 0.35f), new Vector3(0.062f, 0.068f, 0.24f), matGunBlack);
        CreateBox(root, "Trilho_Picatinny_Superior", new Vector3(0f, 0.088f, 0.25f), new Vector3(0.042f, 0.015f, 0.44f), matGunSteel);

        // =========================================================================
        // 3. MIRA HOLOGRÁFICA EOTECH REFLEX SIGHT
        // =========================================================================
        GameObject sightHood = CreateBox(root, "Mira_Optica_Capo", new Vector3(0f, 0.135f, 0.14f), new Vector3(0.058f, 0.065f, 0.09f), matGunBlack);
        // Colunas e janela de vidro
        CreateBox(root, "Mira_Vidro_Janela", new Vector3(0f, 0.135f, 0.14f), new Vector3(0.042f, 0.045f, 0.01f), matReticle);

        // Retículo holográfico vermelho
        GameObject reticleQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        reticleQuad.name = "Retículo_Holográfico";
        reticleQuad.transform.SetParent(root.transform, false);
        reticleQuad.transform.localPosition = new Vector3(0f, 0.135f, 0.142f);
        reticleQuad.transform.localRotation = Quaternion.identity;
        reticleQuad.transform.localScale = Vector3.one * 0.045f;
        reticleQuad.GetComponent<MeshRenderer>().sharedMaterial = matReticle;
        DestroyImmediate(reticleQuad.GetComponent<Collider>());

        // =========================================================================
        // 4. CANO, BLOCO DE GÁS E FREIO DE BOCA / QUEBRA-CHAMAS
        // =========================================================================
        CreateCylinder(root, "Cano_Principal", new Vector3(0f, 0.045f, 0.54f), new Vector3(0.024f, 0.16f, 0.024f), Quaternion.Euler(90f, 0f, 0f), matGunSteel);
        CreateCylinder(root, "Quebra_Chamas", new Vector3(0f, 0.045f, 0.71f), new Vector3(0.034f, 0.035f, 0.034f), Quaternion.Euler(90f, 0f, 0f), matGunSteel);

        // =========================================================================
        // 5. CARREGADOR CURVO (30-Round Magazine)
        // =========================================================================
        CreateBox(root, "Carregador_Curvo", new Vector3(0f, -0.11f, 0.18f), new Vector3(0.038f, 0.18f, 0.075f), Quaternion.Euler(14f, 0f, 0f), matGunBlack);
        CreateBox(root, "Base_Carregador", new Vector3(0f, -0.20f, 0.20f), new Vector3(0.042f, 0.02f, 0.082f), Quaternion.Euler(14f, 0f, 0f), matGunBlack);

        // =========================================================================
        // 6. EMPUNHADURA PISTOL GRIP & GUARDA-MATO
        // =========================================================================
        CreateBox(root, "Pistol_Grip", new Vector3(0f, -0.10f, 0.04f), new Vector3(0.042f, 0.15f, 0.065f), Quaternion.Euler(-24f, 0f, 0f), matGunBlack);
        CreateBox(root, "Guarda_Mato", new Vector3(0f, -0.05f, 0.10f), new Vector3(0.025f, 0.035f, 0.06f), matGunBlack);
        CreateBox(root, "Gatilho", new Vector3(0f, -0.045f, 0.08f), new Vector3(0.01f, 0.025f, 0.015f), matGunSteel);

        // Coronha retrátil traseira
        CreateBox(root, "Tubo_Coronha", new Vector3(0f, 0.03f, -0.10f), new Vector3(0.035f, 0.035f, 0.20f), matGunBlack);
        CreateBox(root, "Coronha_Tatíca", new Vector3(0f, 0.01f, -0.22f), new Vector3(0.055f, 0.14f, 0.09f), matGunBlack);

        // =========================================================================
        // 7. MÃOS TÁTICAS COM LUVAS DE COMBATE MILITAR (First-Person Tactical Hands)
        // =========================================================================
        // Mão Direita: Segurando a empunhadura
        CreateBox(root, "Mao_Dir_Palma", new Vector3(0.015f, -0.09f, 0.045f), new Vector3(0.065f, 0.09f, 0.075f), Quaternion.Euler(-24f, 0f, 0f), matGlove);
        CreateBox(root, "Mao_Dir_Protetor_Knuckle", new Vector3(0.025f, -0.07f, 0.048f), new Vector3(0.045f, 0.03f, 0.07f), Quaternion.Euler(-24f, 0f, 0f), matGunBlack);
        CreateBox(root, "Braco_Dir_Manga", new Vector3(0.03f, -0.18f, -0.02f), new Vector3(0.085f, 0.15f, 0.095f), Quaternion.Euler(-32f, 0f, 0f), matGlove);

        // Mão Esquerda: Apoiando o guarda-mão frontal
        CreateBox(root, "Mao_Esq_Palma", new Vector3(-0.025f, 0.035f, 0.34f), new Vector3(0.07f, 0.065f, 0.085f), Quaternion.Euler(15f, 0f, 15f), matGlove);
        CreateBox(root, "Mao_Esq_Polegar", new Vector3(-0.035f, 0.075f, 0.33f), new Vector3(0.025f, 0.04f, 0.03f), matGlove);
        CreateBox(root, "Braco_Esq_Manga", new Vector3(-0.10f, -0.08f, 0.25f), new Vector3(0.085f, 0.18f, 0.095f), Quaternion.Euler(35f, 18f, 0f), matGlove);

        // =========================================================================
        // 8. PONTO DE SAÍDA DO PROJÉTIL & EFEITO DE MUZZLE FLASH
        // =========================================================================
        GameObject pt = new GameObject("pontosaidaprojeti");
        pt.transform.SetParent(root.transform, false);
        pt.transform.localPosition = new Vector3(0f, 0.045f, 0.74f);
        pt.transform.localRotation = Quaternion.identity;

        // Muzzle Flash GameObject
        GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Quad);
        flash.name = "Muzzle_Flash_FX";
        flash.transform.SetParent(pt.transform, false);
        flash.transform.localPosition = new Vector3(0f, 0f, 0.08f);
        flash.transform.localScale = Vector3.one * 0.28f;
        DestroyImmediate(flash.GetComponent<Collider>());

        Material flashMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        flashMat.SetColor("_BaseColor", new Color(1.0f, 0.85f, 0.2f, 1f));
        flash.GetComponent<MeshRenderer>().sharedMaterial = flashMat;

        // Luz dinâmica do disparo
        var light = flash.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 7f;
        light.intensity = 4.5f;
        light.color = new Color(1.0f, 0.8f, 0.3f);
        light.enabled = false;

        flash.SetActive(false);
        activeMuzzleFlash = flash;
        muzzleLight = light;

        return root;
    }

    public static void TriggerMuzzleFlash(MonoBehaviour runner)
    {
        if (activeMuzzleFlash != null && runner != null)
        {
            runner.StartCoroutine(FlashRoutine());
        }
    }

    private static System.Collections.IEnumerator FlashRoutine()
    {
        if (activeMuzzleFlash != null)
        {
            activeMuzzleFlash.SetActive(true);
            activeMuzzleFlash.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            if (muzzleLight != null) muzzleLight.enabled = true;

            yield return new WaitForSeconds(0.06f);

            if (activeMuzzleFlash != null) activeMuzzleFlash.SetActive(false);
            if (muzzleLight != null) muzzleLight.enabled = false;
        }
    }

    private static GameObject CreateBox(GameObject parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        return CreateBox(parent, name, pos, scale, Quaternion.identity, mat);
    }

    private static GameObject CreateBox(GameObject parent, string name, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = scale;

        var col = go.GetComponent<Collider>();
        if (col != null) DestroyImmediate(col);

        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null && mat != null) mr.sharedMaterial = mat;

        return go;
    }

    private static GameObject CreateCylinder(GameObject parent, string name, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = scale;

        var col = go.GetComponent<Collider>();
        if (col != null) DestroyImmediate(col);

        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null && mat != null) mr.sharedMaterial = mat;

        return go;
    }
}