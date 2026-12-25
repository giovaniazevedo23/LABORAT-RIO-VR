using UnityEngine;

public static class TacticalWeaponArsenal
{
    public static void BuildAllWeaponModels(Transform parent, out GameObject m4, out GameObject pistol, out GameObject shotgun, out GameObject grenade)
    {
        // 1. Limpa nós anteriores
        string[] oldNames = { "Weapon_RifleM4", "Weapon_Pistol9mm", "Weapon_Shotgun12", "Weapon_GrenadeFrag", "Tactical_Assault_Rifle" };
        foreach (var old in oldNames)
        {
            var t = parent.Find(old);
            if (t != null)
            {
                if (Application.isPlaying) Object.Destroy(t.gameObject);
                else Object.DestroyImmediate(t.gameObject);
            }
        }

        // Materiais PBR
        Material matBlack = CreateLitMaterial(new Color(0.10f, 0.11f, 0.13f), 0.80f, 0.65f);
        Material matSteel = CreateLitMaterial(new Color(0.72f, 0.74f, 0.78f), 0.95f, 0.85f); // Aço escovado prateado brilhante
        Material matDarkMetal = CreateLitMaterial(new Color(0.18f, 0.19f, 0.22f), 0.88f, 0.60f);
        Material matWood = CreateLitMaterial(new Color(0.40f, 0.20f, 0.10f), 0.15f, 0.40f); // Madeira mogno avermelhada
        Material matOliveDrab = CreateLitMaterial(new Color(0.24f, 0.32f, 0.18f), 0.35f, 0.45f); // Verde militar OD
        Material matRedShell = CreateLitMaterial(new Color(0.90f, 0.10f, 0.10f), 0.20f, 0.70f); // Cartucho vermelho
        Material matBrass = CreateLitMaterial(new Color(0.95f, 0.78f, 0.25f), 0.90f, 0.80f); // Latão dourado
        Material matTritiumGreen = CreateUnlitMaterial(new Color(0.2f, 1.0f, 0.2f, 1f)); // Ponto de mira trítio verde neon
        Material matHoloReticle = CreateUnlitMaterial(new Color(1.0f, 0.2f, 0.1f, 1f)); // Retículo holográfico vermelho

        // =========================================================================
        // 1. FUZIL DE ASSALTO M4 TÁTICO
        // =========================================================================
        m4 = new GameObject("Weapon_RifleM4");
        m4.transform.SetParent(parent, false);
        m4.transform.localPosition = new Vector3(0.08f, -0.10f, 0.22f);
        m4.transform.localRotation = Quaternion.Euler(0f, -2.5f, 0f);
        m4.transform.localScale = Vector3.one * 1.15f;

        CreateBox(m4, "M4_Receiver_Lower", new Vector3(0f, 0f, 0.12f), new Vector3(0.065f, 0.08f, 0.22f), matBlack);
        CreateBox(m4, "M4_Receiver_Upper", new Vector3(0f, 0.055f, 0.14f), new Vector3(0.055f, 0.05f, 0.26f), matBlack);
        CreateBox(m4, "M4_Handguard", new Vector3(0f, 0.045f, 0.35f), new Vector3(0.062f, 0.068f, 0.24f), matBlack);
        CreateBox(m4, "M4_Picatinny", new Vector3(0f, 0.088f, 0.25f), new Vector3(0.042f, 0.015f, 0.44f), matSteel);
        CreateCylinder(m4, "M4_Barrel", new Vector3(0f, 0.045f, 0.54f), new Vector3(0.022f, 0.16f, 0.022f), Quaternion.Euler(90f, 0f, 0f), matSteel);
        CreateCylinder(m4, "M4_FlashHider", new Vector3(0f, 0.045f, 0.72f), new Vector3(0.030f, 0.04f, 0.030f), Quaternion.Euler(90f, 0f, 0f), matDarkMetal);
        CreateBox(m4, "M4_Magazine", new Vector3(0f, -0.10f, 0.16f), new Vector3(0.045f, 0.18f, 0.085f), Quaternion.Euler(15f, 0f, 0f), matDarkMetal);
        CreateBox(m4, "M4_Stock", new Vector3(0f, 0.035f, -0.16f), new Vector3(0.055f, 0.12f, 0.26f), matBlack);

        // Mira EOTech
        CreateBox(m4, "M4_SightHood", new Vector3(0f, 0.135f, 0.14f), new Vector3(0.058f, 0.065f, 0.09f), matBlack);
        CreateBox(m4, "M4_Reticle", new Vector3(0f, 0.135f, 0.14f), new Vector3(0.042f, 0.045f, 0.005f), matHoloReticle);

        // Muzzle point
        GameObject m4Muzzle = new GameObject("pontosaidaprojeti");
        m4Muzzle.transform.SetParent(m4.transform, false);
        m4Muzzle.transform.localPosition = new Vector3(0f, 0.045f, 0.75f);

        // =========================================================================
        // 2. PISTOLA 9MM TÁTICA (Ferrolho Prateado Inox + Corpo Preto + Trítio Verde)
        // =========================================================================
        pistol = new GameObject("Weapon_Pistol9mm");
        pistol.transform.SetParent(parent, false);
        pistol.transform.localPosition = new Vector3(0.10f, -0.08f, 0.32f);
        pistol.transform.localRotation = Quaternion.identity;
        pistol.transform.localScale = Vector3.one * 1.1f;

        // Ferrolho superior cromado
        CreateBox(pistol, "Pistol_Slide", new Vector3(0f, 0.035f, 0.08f), new Vector3(0.045f, 0.045f, 0.25f), matSteel);
        // Armação inferior e punho preto
        CreateBox(pistol, "Pistol_Frame", new Vector3(0f, -0.005f, 0.08f), new Vector3(0.042f, 0.035f, 0.22f), matBlack);
        CreateBox(pistol, "Pistol_Grip", new Vector3(0f, -0.10f, 0.01f), new Vector3(0.042f, 0.15f, 0.065f), Quaternion.Euler(-18f, 0f, 0f), matBlack);
        // Cano 9mm
        CreateCylinder(pistol, "Pistol_Barrel", new Vector3(0f, 0.040f, 0.21f), new Vector3(0.018f, 0.03f, 0.018f), Quaternion.Euler(90f, 0f, 0f), matDarkMetal);
        // Miras de ferro com pontos de trítio verde neon
        CreateBox(pistol, "Pistol_FrontSight", new Vector3(0f, 0.066f, 0.19f), new Vector3(0.012f, 0.018f, 0.015f), matTritiumGreen);
        CreateBox(pistol, "Pistol_RearSight_L", new Vector3(-0.014f, 0.066f, -0.03f), new Vector3(0.009f, 0.016f, 0.012f), matTritiumGreen);
        CreateBox(pistol, "Pistol_RearSight_R", new Vector3(0.014f, 0.066f, -0.03f), new Vector3(0.009f, 0.016f, 0.012f), matTritiumGreen);

        GameObject pistolMuzzle = new GameObject("pontosaidaprojeti");
        pistolMuzzle.transform.SetParent(pistol.transform, false);
        pistolMuzzle.transform.localPosition = new Vector3(0f, 0.040f, 0.24f);

        // =========================================================================
        // 3. ESPINGARDA CALIBRE 12 (Shotgun Tática com Madeira Mogno e Cartuchos)
        // =========================================================================
        shotgun = new GameObject("Weapon_Shotgun12");
        shotgun.transform.SetParent(parent, false);
        shotgun.transform.localPosition = new Vector3(0.08f, -0.09f, 0.25f);
        shotgun.transform.localRotation = Quaternion.Euler(0f, -2f, 0f);
        shotgun.transform.localScale = Vector3.one * 1.15f;

        // Receptor de aço escuro
        CreateBox(shotgun, "Shotgun_Receiver", new Vector3(0f, 0.02f, 0.05f), new Vector3(0.065f, 0.085f, 0.26f), matDarkMetal);
        // Cano pesado calibre 12 e tubo carregador
        CreateCylinder(shotgun, "Shotgun_Barrel", new Vector3(0f, 0.048f, 0.44f), new Vector3(0.032f, 0.32f, 0.032f), Quaternion.Euler(90f, 0f, 0f), matSteel);
        CreateCylinder(shotgun, "Shotgun_Tube", new Vector3(0f, 0.012f, 0.38f), new Vector3(0.028f, 0.28f, 0.028f), Quaternion.Euler(90f, 0f, 0f), matBlack);
        // Telha (Pump) em madeira mogno avermelhada
        CreateCylinder(shotgun, "Shotgun_PumpGrip", new Vector3(0f, 0.012f, 0.32f), new Vector3(0.048f, 0.12f, 0.048f), Quaternion.Euler(90f, 0f, 0f), matWood);
        // Coronha ergonômica de madeira
        CreateBox(shotgun, "Shotgun_Stock", new Vector3(0f, -0.03f, -0.22f), new Vector3(0.055f, 0.14f, 0.30f), Quaternion.Euler(-12f, 0f, 0f), matWood);

        // Cartucheira lateral com 4 cartuchos vermelhos e latão dourado
        for (int c = 0; c < 4; c++)
        {
            float zOffset = -0.04f + (c * 0.045f);
            CreateCylinder(shotgun, $"Shell_Red_{c}", new Vector3(0.042f, 0.025f, zOffset), new Vector3(0.018f, 0.035f, 0.018f), Quaternion.Euler(90f, 0f, 0f), matRedShell);
            CreateCylinder(shotgun, $"Shell_Brass_{c}", new Vector3(0.042f, 0.025f, zOffset - 0.025f), new Vector3(0.019f, 0.012f, 0.019f), Quaternion.Euler(90f, 0f, 0f), matBrass);
        }

        GameObject shotgunMuzzle = new GameObject("pontosaidaprojeti");
        shotgunMuzzle.transform.SetParent(shotgun.transform, false);
        shotgunMuzzle.transform.localPosition = new Vector3(0f, 0.048f, 0.78f);

        // =========================================================================
        // 4. GRANADA FRAGMENTÁRIA M67 (Verde-Oliva com Pino e Alavanca Prateada)
        // =========================================================================
        grenade = new GameObject("Weapon_GrenadeFrag");
        grenade.transform.SetParent(parent, false);
        grenade.transform.localPosition = new Vector3(0.12f, -0.06f, 0.35f);
        grenade.transform.localRotation = Quaternion.Euler(15f, 20f, -10f);
        grenade.transform.localScale = Vector3.one * 1.25f;

        // Corpo esférico segmentado verde oliva
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        body.name = "Grenade_Body";
        body.transform.SetParent(grenade.transform, false);
        body.transform.localPosition = Vector3.zero;
        body.transform.localScale = new Vector3(0.14f, 0.16f, 0.14f);
        DestroyCollider(body);
        body.GetComponent<MeshRenderer>().sharedMaterial = matOliveDrab;

        // Detonador e tampa superior
        CreateCylinder(grenade, "Grenade_Fuse", new Vector3(0f, 0.095f, 0f), new Vector3(0.032f, 0.035f, 0.032f), Quaternion.identity, matDarkMetal);
        // Alavanca de segurança curva prateada
        CreateBox(grenade, "Grenade_Lever", new Vector3(0.025f, 0.05f, 0f), new Vector3(0.016f, 0.12f, 0.028f), Quaternion.Euler(0f, 0f, -15f), matSteel);
        // Anel de puxar o pino cromado
        CreateCylinder(grenade, "Grenade_Ring", new Vector3(-0.035f, 0.10f, 0f), new Vector3(0.035f, 0.008f, 0.035f), Quaternion.Euler(0f, 90f, 90f), matSteel);

        GameObject grenadeMuzzle = new GameObject("pontosaidaprojeti");
        grenadeMuzzle.transform.SetParent(grenade.transform, false);
        grenadeMuzzle.transform.localPosition = new Vector3(0f, 0.05f, 0.12f);

        // Estado inicial: M4 ativado, outros desativados
        m4.SetActive(true);
        pistol.SetActive(false);
        shotgun.SetActive(false);
        grenade.SetActive(false);
    }

    public static void SwitchWeaponVisual(Transform parent, WeaponType type, out Transform muzzlePoint)
    {
        var m4 = parent.Find("Weapon_RifleM4");
        var pistol = parent.Find("Weapon_Pistol9mm");
        var shotgun = parent.Find("Weapon_Shotgun12");
        var grenade = parent.Find("Weapon_GrenadeFrag");

        if (m4 == null || pistol == null || shotgun == null || grenade == null)
        {
            BuildAllWeaponModels(parent, out var g1, out var g2, out var g3, out var g4);
            m4 = g1.transform;
            pistol = g2.transform;
            shotgun = g3.transform;
            grenade = g4.transform;
        }

        m4.gameObject.SetActive(type == WeaponType.RifleM4);
        pistol.gameObject.SetActive(type == WeaponType.Pistol9mm);
        shotgun.gameObject.SetActive(type == WeaponType.Shotgun12);
        grenade.gameObject.SetActive(type == WeaponType.GrenadeFrag);

        Transform activeWp = type switch
        {
            WeaponType.RifleM4 => m4,
            WeaponType.Pistol9mm => pistol,
            WeaponType.Shotgun12 => shotgun,
            WeaponType.GrenadeFrag => grenade,
            _ => m4
        };

        var pt = activeWp.Find("pontosaidaprojeti");
        muzzlePoint = pt != null ? pt : activeWp;
    }

    private static Material CreateLitMaterial(Color baseColor, float metallic, float smoothness)
    {
        Material m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", baseColor);
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Smoothness", smoothness);
        return m;
    }

    private static Material CreateUnlitMaterial(Color color)
    {
        Material m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        m.SetColor("_BaseColor", color);
        return m;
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
        DestroyCollider(go);
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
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
        DestroyCollider(go);
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    private static void DestroyCollider(GameObject go)
    {
        var col = go.GetComponent<Collider>();
        if (col != null)
        {
            if (Application.isPlaying) Object.Destroy(col);
            else Object.DestroyImmediate(col);
        }
    }
}
