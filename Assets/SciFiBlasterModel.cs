using UnityEngine;

public class SciFiBlasterModel : MonoBehaviour
{
    [Header("Materiais PBR Sci-Fi")]
    public Material gunDarkMat;
    public Material gunSilverMat;
    public Material neonOrangeMat;
    public Material neonYellowMat;
    public Material holoReticleMat;

    public static GameObject BuildFuturisticBlaster(Transform parent)
    {
        // Remove blaster anterior ou blocos antigos se existirem
        string[] oldNames = { "Blaster_SciFi_Pro", "BlasterMesh", "corpoarma", "canoarma", "cabo" };
        foreach (var oldName in oldNames)
        {
            var old = parent.Find(oldName);
            if (old != null)
            {
                if (Application.isPlaying) Destroy(old.gameObject);
                else DestroyImmediate(old.gameObject);
            }
        }

        GameObject root = new GameObject("Blaster_SciFi_Pro");
        root.transform.SetParent(parent, false);

        // Posicionamento e enquadramento natural na mão direita em primeira pessoa
        root.transform.localPosition = new Vector3(0.04f, -0.06f, 0.16f);
        root.transform.localRotation = Quaternion.identity;
        root.transform.localScale = Vector3.one * 1.35f;

        var builder = root.AddComponent<SciFiBlasterModel>();
        builder.LoadMaterials();
        builder.ConstructGeometry(root);

        return root;
    }

    public void LoadMaterials()
    {
        if (gunDarkMat == null) gunDarkMat = Resources.Load<Material>("MAT_SciFi_GunDark");
        if (gunSilverMat == null) gunSilverMat = Resources.Load<Material>("MAT_SciFi_GunSilver");
        if (neonOrangeMat == null) neonOrangeMat = Resources.Load<Material>("MAT_SciFi_NeonOrange");

        // Cria ou calibra material escuro de titânio (Dark Gunmetal)
        if (gunDarkMat == null)
        {
            gunDarkMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            gunDarkMat.name = "MAT_SciFi_GunDark";
        }
        gunDarkMat.SetColor("_BaseColor", new Color(0.12f, 0.14f, 0.18f, 1f));
        gunDarkMat.SetColor("_Color", new Color(0.12f, 0.14f, 0.18f, 1f));
        gunDarkMat.SetFloat("_Metallic", 0.85f);
        gunDarkMat.SetFloat("_Smoothness", 0.75f);

        // Cria ou calibra material prateado de liga de aço escovado
        if (gunSilverMat == null)
        {
            gunSilverMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            gunSilverMat.name = "MAT_SciFi_GunSilver";
        }
        gunSilverMat.SetColor("_BaseColor", new Color(0.55f, 0.60f, 0.68f, 1f));
        gunSilverMat.SetColor("_Color", new Color(0.55f, 0.60f, 0.68f, 1f));
        gunSilverMat.SetFloat("_Metallic", 0.92f);
        gunSilverMat.SetFloat("_Smoothness", 0.82f);

        // Cria ou calibra material neon laranja brilhante (Plasma Core com Bloom)
        if (neonOrangeMat == null)
        {
            neonOrangeMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            neonOrangeMat.name = "MAT_SciFi_NeonOrange";
        }
        neonOrangeMat.SetColor("_BaseColor", new Color(1.0f, 0.45f, 0.05f, 1f));
        neonOrangeMat.SetColor("_Color", new Color(1.0f, 0.45f, 0.05f, 1f));
        neonOrangeMat.SetColor("_EmissionColor", new Color(6.0f, 2.0f, 0.1f, 1f));
        neonOrangeMat.EnableKeyword("_EMISSION");

        // Display amarelo/âmbar de bateria no topo
        neonYellowMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        neonYellowMat.name = "MAT_SciFi_NeonYellow";
        neonYellowMat.SetColor("_BaseColor", new Color(1.0f, 0.8f, 0.1f, 1f));
        neonYellowMat.SetColor("_Color", new Color(1.0f, 0.8f, 0.1f, 1f));
        neonYellowMat.SetColor("_EmissionColor", new Color(5.0f, 3.5f, 0.2f, 1f));
        neonYellowMat.EnableKeyword("_EMISSION");

        // Retículo holográfico vermelho/laranja na mira
        holoReticleMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        holoReticleMat.name = "MAT_SciFi_HoloReticle";
        holoReticleMat.SetColor("_BaseColor", new Color(1.0f, 0.25f, 0.05f, 1f));
    }

    private void ConstructGeometry(GameObject root)
    {
        // NOTA FUNDAMENTAL: Todos os elementos são filhos diretos de 'root'
        // para que a escala de cada parte NUNCA seja afetada pela escala de outra peça!

        // =========================================================================
        // 1. CORPO CENTRAL / CHASSIS (Dark Gunmetal Titanium)
        // =========================================================================
        CreateBox(root, "Chassis_Central",
            new Vector3(0f, 0.02f, 0.20f),
            new Vector3(0.11f, 0.13f, 0.44f),
            gunDarkMat);

        // Deck superior (cobertura chanfrada superior)
        CreateBox(root, "Deck_Superior",
            new Vector3(0f, 0.088f, 0.18f),
            new Vector3(0.09f, 0.035f, 0.38f),
            gunDarkMat);

        // =========================================================================
        // 2. PLACAS LATERAIS DE BLINDAGEM (Aço escovado chanfrado)
        // =========================================================================
        CreateBox(root, "Blindagem_Lateral_Dir",
            new Vector3(0.058f, 0.015f, 0.20f),
            new Vector3(0.016f, 0.10f, 0.36f),
            gunSilverMat);

        CreateBox(root, "Blindagem_Lateral_Esq",
            new Vector3(-0.058f, 0.015f, 0.20f),
            new Vector3(0.016f, 0.10f, 0.36f),
            gunSilverMat);

        // =========================================================================
        // 3. NÚCLEOS DE PLASMA LARANJA NEON (Assinatura visual da imagem de referência!)
        // Painéis luminosos salientes nas laterais com efeito Bloom intenso
        // =========================================================================
        CreateBox(root, "NucleoPlasma_Laranja_Dir",
            new Vector3(0.068f, 0.015f, 0.20f),
            new Vector3(0.012f, 0.045f, 0.28f),
            neonOrangeMat);

        CreateBox(root, "NucleoPlasma_Laranja_Esq",
            new Vector3(-0.068f, 0.015f, 0.20f),
            new Vector3(0.012f, 0.045f, 0.28f),
            neonOrangeMat);

        // =========================================================================
        // 4. DISPLAY SUPERIOR DE CARGA / BATERIA (Painel amarelo voltado para o jogador)
        // =========================================================================
        CreateBox(root, "Moldura_Display_Topo",
            new Vector3(0f, 0.11f, 0.04f),
            new Vector3(0.08f, 0.02f, 0.08f),
            gunSilverMat);

        CreateBox(root, "Tela_Display_Energia",
            new Vector3(0f, 0.122f, 0.04f),
            new Vector3(0.065f, 0.008f, 0.065f),
            neonYellowMat);

        // =========================================================================
        // 5. TRILHO TÁTICO SUPERIOR (Picatinny Rail com dentes de liga metálica)
        // =========================================================================
        CreateBox(root, "Trilho_Tatico",
            new Vector3(0f, 0.108f, 0.24f),
            new Vector3(0.055f, 0.016f, 0.22f),
            gunSilverMat);

        for (int i = 0; i < 5; i++)
        {
            float zR = 0.16f + i * 0.04f;
            CreateBox(root, $"Trilho_Dente_{i}",
                new Vector3(0f, 0.118f, zR),
                new Vector3(0.058f, 0.008f, 0.016f),
                gunDarkMat);
        }

        // =========================================================================
        // 6. MIRA HOLOGRÁFICA TÁTICA (Reflex Sight com retículo luminoso vermelho/laranja)
        // =========================================================================
        // Base da mira
        CreateBox(root, "Mira_Base",
            new Vector3(0f, 0.125f, 0.18f),
            new Vector3(0.05f, 0.02f, 0.07f),
            gunDarkMat);

        // Colunas e teto do capô óptico
        CreateBox(root, "Mira_Coluna_Esq",
            new Vector3(-0.026f, 0.165f, 0.18f),
            new Vector3(0.008f, 0.065f, 0.06f),
            gunDarkMat);

        CreateBox(root, "Mira_Coluna_Dir",
            new Vector3(0.026f, 0.165f, 0.18f),
            new Vector3(0.008f, 0.065f, 0.06f),
            gunDarkMat);

        CreateBox(root, "Mira_Teto",
            new Vector3(0f, 0.20f, 0.18f),
            new Vector3(0.06f, 0.008f, 0.06f),
            gunDarkMat);

        // Vidro reflex / retículo luminoso (ponto flutuante na mira)
        CreateBox(root, "Mira_Retículo_Luminoso",
            new Vector3(0f, 0.165f, 0.182f),
            new Vector3(0.016f, 0.016f, 0.003f),
            holoReticleMat);

        // =========================================================================
        // 7. CANO PESADO SCI-FI & ABERTURAS DE RESFRIAMENTO
        // =========================================================================
        CreateBox(root, "Cano_Pesado",
            new Vector3(0f, 0.025f, 0.52f),
            new Vector3(0.08f, 0.09f, 0.26f),
            gunDarkMat);

        // Ranhuras de resfriamento prateadas nas laterais do cano
        for (int v = 0; v < 3; v++)
        {
            float zV = 0.44f + v * 0.06f;
            CreateBox(root, $"Cano_Respiro_Dir_{v}",
                new Vector3(0.042f, 0.025f, zV),
                new Vector3(0.006f, 0.035f, 0.022f),
                gunSilverMat);

            CreateBox(root, $"Cano_Respiro_Esq_{v}",
                new Vector3(-0.042f, 0.025f, zV),
                new Vector3(0.006f, 0.035f, 0.022f),
                gunSilverMat);
        }

        // =========================================================================
        // 8. BOCA DO CANO / FREIO DE BOCA (Tactical Muzzle Brake)
        // =========================================================================
        CreateBox(root, "Freio_De_Boca",
            new Vector3(0f, 0.025f, 0.67f),
            new Vector3(0.095f, 0.105f, 0.06f),
            gunSilverMat);

        CreateCylinder(root, "Orificio_Boca",
            new Vector3(0f, 0.025f, 0.70f),
            new Vector3(0.045f, 0.02f, 0.045f),
            Quaternion.Euler(90f, 0f, 0f),
            gunDarkMat);

        // =========================================================================
        // 9. CONDUTOR DE ENERGIA INFERIOR (Cilindro pesado sob o cano com anéis)
        // =========================================================================
        CreateCylinder(root, "Condutor_Energia",
            new Vector3(0f, -0.05f, 0.44f),
            new Vector3(0.05f, 0.22f, 0.05f),
            Quaternion.Euler(90f, 0f, 0f),
            gunSilverMat);

        for (int r = 0; r < 3; r++)
        {
            float zR = 0.36f + r * 0.08f;
            CreateCylinder(root, $"Condutor_Anel_{r}",
                new Vector3(0f, -0.05f, zR),
                new Vector3(0.062f, 0.018f, 0.062f),
                Quaternion.Euler(90f, 0f, 0f),
                gunDarkMat);
        }

        // Suporte frontal conectando condutor ao cano
        CreateBox(root, "Condutor_Suporte_Frontal",
            new Vector3(0f, -0.015f, 0.60f),
            new Vector3(0.04f, 0.06f, 0.035f),
            gunSilverMat);

        // =========================================================================
        // 10. CABO / EMPUNHADURA ERGONÔMICA, GATILHO & GUARDA-MÃO FRONTAL
        // =========================================================================
        CreateBox(root, "Empunhadura_Tatica",
            new Vector3(0f, -0.13f, 0.07f),
            new Vector3(0.065f, 0.20f, 0.09f),
            Quaternion.Euler(18f, 0f, 0f),
            gunDarkMat);

        CreateBox(root, "Friso_Empunhadura",
            new Vector3(0f, -0.13f, 0.115f),
            new Vector3(0.06f, 0.17f, 0.012f),
            Quaternion.Euler(18f, 0f, 0f),
            gunSilverMat);

        // Guarda-mato e gatilho
        CreateBox(root, "Guarda_Mato",
            new Vector3(0f, -0.065f, 0.15f),
            new Vector3(0.03f, 0.055f, 0.09f),
            gunDarkMat);

        CreateBox(root, "Gatilho",
            new Vector3(0f, -0.055f, 0.14f),
            new Vector3(0.012f, 0.03f, 0.018f),
            gunSilverMat);

        // Guarda-mão frontal angular
        CreateBox(root, "Guarda_Mao_Frontal",
            new Vector3(0f, -0.06f, 0.25f),
            new Vector3(0.07f, 0.045f, 0.12f),
            Quaternion.Euler(-12f, 0f, 0f),
            gunDarkMat);

        // =========================================================================
        // 11. PONTO DE SAÍDA DO PROJÉTIL (Alinhado exatamente à boca do cano)
        // =========================================================================
        GameObject pt = new GameObject("pontosaidaprojeti");
        pt.transform.SetParent(root.transform, false);
        pt.transform.localPosition = new Vector3(0f, 0.025f, 0.72f);
        pt.transform.localRotation = Quaternion.identity;
    }

    private GameObject CreateBox(GameObject parent, string name, Vector3 localPos, Vector3 localScale, Material mat)
    {
        return CreateBox(parent, name, localPos, localScale, Quaternion.identity, mat);
    }

    private GameObject CreateBox(GameObject parent, string name, Vector3 localPos, Vector3 localScale, Quaternion localRot, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = localScale;

        var col = go.GetComponent<Collider>();
        if (col != null) DestroyImmediate(col);

        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null && mat != null) mr.sharedMaterial = mat;

        return go;
    }

    private GameObject CreateCylinder(GameObject parent, string name, Vector3 localPos, Vector3 localScale, Quaternion localRot, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = localScale;

        var col = go.GetComponent<Collider>();
        if (col != null) DestroyImmediate(col);

        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null && mat != null) mr.sharedMaterial = mat;

        return go;
    }
}
