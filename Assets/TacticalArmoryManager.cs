using System;
using UnityEngine;
using UnityEngine.InputSystem;

public enum WeaponType
{
    RifleM4 = 0,
    Pistol9mm = 1,
    Shotgun12 = 2,
    GrenadeFrag = 3
}

[ExecuteAlways]
public class TacticalArmoryManager : MonoBehaviour
{
    public static TacticalArmoryManager Instance { get; private set; }

    [Header("Arma Ativa")]
    public WeaponType currentWeapon = WeaponType.RifleM4;

    public static event Action<WeaponType, string, float, float> OnWeaponSwitched;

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
        if (!Application.isPlaying) return;

        // Atalhos de teclado no PC para troca rápida de arma
        if (Keyboard.current != null)
        {
            if (Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame)
            {
                EquipWeapon(WeaponType.RifleM4);
            }
            else if (Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.numpad2Key.wasPressedThisFrame)
            {
                EquipWeapon(WeaponType.Pistol9mm);
            }
            else if (Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.numpad3Key.wasPressedThisFrame)
            {
                EquipWeapon(WeaponType.Shotgun12);
            }
            else if (Keyboard.current.digit4Key.wasPressedThisFrame || Keyboard.current.numpad4Key.wasPressedThisFrame)
            {
                EquipWeapon(WeaponType.GrenadeFrag);
            }
        }
    }

    public void EquipWeapon(WeaponType type)
    {
        currentWeapon = type;
        var launcher = FindAnyObjectByType<ProjectileLauncher>();

        string weaponName = "FUZIL M4 TÁTICO";
        float defaultVel = 30f;
        float defaultAng = 25f;

        switch (type)
        {
            case WeaponType.RifleM4:
                weaponName = "FUZIL M4 TÁTICO";
                defaultVel = 30f;
                defaultAng = 25f;
                break;

            case WeaponType.Pistol9mm:
                weaponName = "PISTOLA 9MM TÁTICA";
                defaultVel = 42f;
                defaultAng = 15f;
                break;

            case WeaponType.Shotgun12:
                weaponName = "ESPINGARDA CAL. 12";
                defaultVel = 26f;
                defaultAng = 20f;
                break;

            case WeaponType.GrenadeFrag:
                weaponName = "GRANADA FRAG";
                defaultVel = 18f;
                defaultAng = 45f;
                break;
        }

        if (launcher != null)
        {
            launcher.SetVelocity(defaultVel);
            launcher.SetAngle(defaultAng);
        }

        GameObject arma = GameObject.Find("arma3d");
        if (arma != null)
        {
            TacticalWeaponArsenal.SwitchWeaponVisual(arma.transform, type, out Transform muzzle);
            if (launcher != null)
            {
                launcher.launchPoint = muzzle;
            }
        }

        OnWeaponSwitched?.Invoke(type, weaponName, defaultVel, defaultAng);

        if (TacticalVisorHUD.Instance != null)
        {
            TacticalVisorHUD.Instance.UpdateWeaponDisplay(weaponName, defaultVel, defaultAng);
            TacticalVisorHUD.Instance.ShowKillNotification($"🔫 ARMA EQUIPADA: {weaponName}");
        }

        Debug.Log($"[TacticalArmoryManager] Arma equipada com sucesso: {weaponName}");
    }

    public void CycleNextWeapon()
    {
        int next = ((int)currentWeapon + 1) % 4;
        EquipWeapon((WeaponType)next);
    }

    public void CyclePreviousWeapon()
    {
        int prev = ((int)currentWeapon + 3) % 4;
        EquipWeapon((WeaponType)prev);
    }

    [ContextMenu("Construir Bancada de Arsenal Militar")]
    public void BuildArmoryBenchMenu()
    {
        BuildArmoryBench(transform);
    }

    public static GameObject BuildArmoryBench(Transform parent)
    {
        GameObject root = GameObject.Find("Bancada_Arsenal_Militar");
        if (root != null)
        {
            if (Application.isPlaying) Destroy(root);
            else DestroyImmediate(root);
        }

        root = new GameObject("Bancada_Arsenal_Militar");
        root.transform.position = new Vector3(-1.85f, 0f, 1.85f);
        root.transform.rotation = Quaternion.Euler(0f, 35f, 0f);

        if (root.GetComponent<TacticalArmoryManager>() == null)
        {
            root.AddComponent<TacticalArmoryManager>();
        }

        Material matTable = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        matTable.SetColor("_BaseColor", new Color(0.20f, 0.22f, 0.25f));
        matTable.SetFloat("_Metallic", 0.75f);
        matTable.SetFloat("_Smoothness", 0.45f);

        Material matRack = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        matRack.SetColor("_BaseColor", new Color(0.12f, 0.13f, 0.14f));

        Material matGun = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        matGun.SetColor("_BaseColor", new Color(0.15f, 0.16f, 0.18f));
        matGun.SetFloat("_Metallic", 0.85f);

        Material matWood = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        matWood.SetColor("_BaseColor", new Color(0.45f, 0.28f, 0.16f));

        Material matGrenade = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        matGrenade.SetColor("_BaseColor", new Color(0.25f, 0.35f, 0.20f)); // Verde militar
        matGrenade.SetFloat("_Metallic", 0.65f);

        // Mesa / Caixa de Suporte do Arsenal
        GameObject table = GameObject.CreatePrimitive(PrimitiveType.Cube);
        table.name = "Mesa_Arsenal";
        table.transform.SetParent(root.transform, false);
        table.transform.localPosition = new Vector3(0f, 0.40f, 0f);
        table.transform.localScale = new Vector3(1.6f, 0.80f, 0.70f);
        table.GetComponent<MeshRenderer>().sharedMaterial = matTable;

        // Painel Traseiro do Rack de Armas
        GameObject rack = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rack.name = "Painel_Rack";
        rack.transform.SetParent(root.transform, false);
        rack.transform.localPosition = new Vector3(0f, 1.05f, 0.32f);
        rack.transform.localScale = new Vector3(1.6f, 0.70f, 0.08f);
        rack.GetComponent<MeshRenderer>().sharedMaterial = matRack;

        // Banner do Arsenal
        GameObject sign = GameObject.CreatePrimitive(PrimitiveType.Quad);
        sign.name = "Placa_Arsenal";
        sign.transform.SetParent(root.transform, false);
        sign.transform.localPosition = new Vector3(0f, 1.45f, 0.27f);
        sign.transform.localRotation = Quaternion.identity;
        sign.transform.localScale = new Vector3(1.4f, 0.22f, 1f);
        DestroyImmediate(sign.GetComponent<Collider>());
        var sMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        sMat.color = new Color(0f, 0.85f, 1f, 1f);
        sign.GetComponent<MeshRenderer>().sharedMaterial = sMat;

        // 1. Arma 1: Fuzil M4 Tático
        CreateWeaponDisplayItem(root, "Item_FuzilM4", "1: FUZIL M4", new Vector3(-0.55f, 0.86f, 0.05f), Quaternion.Euler(0f, 90f, 0f), matGun, WeaponType.RifleM4);

        // 2. Arma 2: Pistola 9mm
        CreateWeaponDisplayItem(root, "Item_Pistola9mm", "2: PISTOLA 9MM", new Vector3(-0.18f, 0.85f, 0.05f), Quaternion.Euler(0f, 90f, 0f), matGun, WeaponType.Pistol9mm);

        // 3. Arma 3: Espingarda Calibre 12
        CreateWeaponDisplayItem(root, "Item_Shotgun12", "3: CALIBRE 12", new Vector3(0.18f, 0.86f, 0.05f), Quaternion.Euler(0f, 90f, 0f), matWood, WeaponType.Shotgun12);

        // 4. Arma 4: Granada de Fragmentação
        CreateWeaponDisplayItem(root, "Item_Granada", "4: GRANADA FRAG", new Vector3(0.55f, 0.85f, 0.05f), Quaternion.identity, matGrenade, WeaponType.GrenadeFrag);

        // 5. Catálogo Holográfico Interativo de Arsenal
        BuildHolographicCatalog(root.transform);

        return root;
    }

    private static void BuildHolographicCatalog(Transform parent)
    {
        GameObject catObj = new GameObject("Catalogo_Arsenal_Holografico");
        catObj.transform.SetParent(parent, false);
        catObj.transform.localPosition = new Vector3(0f, 1.12f, 0.28f);
        catObj.transform.localRotation = Quaternion.identity;
        catObj.transform.localScale = Vector3.one * 0.0011f;

        Canvas canvas = catObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        RectTransform rt = catObj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(940f, 340f);

        catObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        catObj.AddComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>();

        // Fundo do Catálogo
        GameObject bg = new GameObject("Fundo");
        bg.transform.SetParent(catObj.transform, false);
        var bgRT = bg.AddComponent<RectTransform>();
        bgRT.sizeDelta = new Vector2(940f, 340f);
        var bgImg = bg.AddComponent<UnityEngine.UI.Image>();
        bgImg.color = new Color(0.04f, 0.07f, 0.14f, 0.96f);

        var outl = bg.AddComponent<UnityEngine.UI.Outline>();
        outl.effectColor = new Color(0f, 0.85f, 1f, 0.9f);
        outl.effectDistance = new Vector2(2f, -2f);

        CreateCatalogText(catObj, "📦 CATÁLOGO DE ARSENAL MILITAR (CLIQUE PARA EQUIPAR)", 16, new Color(0f, 0.85f, 1f), new Vector2(0f, 135f), new Vector2(900f, 32f), FontStyle.Bold);

        CreateCatalogCard(catObj, "FUZIL M4 TÁTICO", "Rifle de Assalto\nVel: 30 m/s\nDano: 60 / 100", new Vector2(-340f, -15f), WeaponType.RifleM4);
        CreateCatalogCard(catObj, "PISTOLA 9MM", "Tiro Rápido Direto\nVel: 42 m/s\nDano: 45 / 100", new Vector2(-115f, -15f), WeaponType.Pistol9mm);
        CreateCatalogCard(catObj, "CALIBRE 12", "Dispersão 6 Balotes\nVel: 26 m/s\nDano: 210 Total", new Vector2(115f, -15f), WeaponType.Shotgun12);
        CreateCatalogCard(catObj, "GRANADA FRAG", "Explosão em Área 5.5m\nVel: 18 m/s\nDano: 150 em Área", new Vector2(340f, -15f), WeaponType.GrenadeFrag);
    }

    private static void CreateCatalogCard(GameObject parent, string title, string specs, Vector2 pos, WeaponType type)
    {
        GameObject card = new GameObject("Card_" + type);
        card.transform.SetParent(parent.transform, false);
        var rt = card.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(210f, 220f);

        var img = card.AddComponent<UnityEngine.UI.Image>();
        img.color = new Color(0.08f, 0.12f, 0.20f, 0.95f);

        var outl = card.AddComponent<UnityEngine.UI.Outline>();
        outl.effectColor = new Color(0.2f, 0.6f, 0.9f, 0.7f);
        outl.effectDistance = new Vector2(1.5f, -1.5f);

        CreateCatalogText(card, title, 13, Color.white, new Vector2(0f, 80f), new Vector2(190f, 24f), FontStyle.Bold);
        CreateCatalogText(card, specs, 11, new Color(0.7f, 0.88f, 1f), new Vector2(0f, 20f), new Vector2(190f, 75f), FontStyle.Normal);

        // Botão Equipar
        GameObject btnObj = new GameObject("Btn_Equipar");
        btnObj.transform.SetParent(card.transform, false);
        var bRT = btnObj.AddComponent<RectTransform>();
        bRT.anchoredPosition = new Vector2(0f, -70f);
        bRT.sizeDelta = new Vector2(170f, 38f);

        var bImg = btnObj.AddComponent<UnityEngine.UI.Image>();
        bImg.color = new Color(0.08f, 0.50f, 0.90f, 0.95f);

        var btn = btnObj.AddComponent<UnityEngine.UI.Button>();
        btn.targetGraphic = bImg;
        btn.onClick.AddListener(() => Instance?.EquipWeapon(type));

        GameObject tObj = new GameObject("Text");
        tObj.transform.SetParent(btnObj.transform, false);
        var tRT = tObj.AddComponent<RectTransform>();
        tRT.sizeDelta = bRT.sizeDelta;
        var t = tObj.AddComponent<UnityEngine.UI.Text>();
        t.text = "EQUIPAR";
        t.fontSize = 13;
        t.fontStyle = FontStyle.Bold;
        t.color = Color.white;
        t.alignment = TextAnchor.MiddleCenter;
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
        t.font = f;
    }

    private static UnityEngine.UI.Text CreateCatalogText(GameObject parent, string text, int fontSize, Color color, Vector2 pos, Vector2 size, FontStyle style)
    {
        GameObject obj = new GameObject("Label");
        obj.transform.SetParent(parent.transform, false);
        var rt = obj.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var txt = obj.AddComponent<UnityEngine.UI.Text>();
        txt.text = text;
        txt.fontSize = fontSize;
        txt.fontStyle = style;
        txt.color = color;
        txt.alignment = TextAnchor.MiddleCenter;
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
        txt.font = f;
        return txt;
    }

    private static void CreateWeaponDisplayItem(GameObject parent, string name, string label, Vector3 localPos, Quaternion localRot, Material mat, WeaponType type)
    {
        GameObject item = new GameObject(name);
        item.transform.SetParent(parent.transform, false);
        item.transform.localPosition = localPos;
        item.transform.localRotation = localRot;

        GameObject visual;
        if (type == WeaponType.GrenadeFrag)
        {
            visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            visual.transform.localScale = Vector3.one * 0.16f;
        }
        else if (type == WeaponType.Pistol9mm)
        {
            visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.transform.localScale = new Vector3(0.05f, 0.12f, 0.22f);
        }
        else
        {
            visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.transform.localScale = new Vector3(0.06f, 0.10f, 0.65f);
        }

        visual.name = "Modelo";
        visual.transform.SetParent(item.transform, false);
        visual.GetComponent<MeshRenderer>().sharedMaterial = mat;

        // Colisor para interação e clique
        var boxCol = item.AddComponent<BoxCollider>();
        boxCol.size = new Vector3(0.28f, 0.30f, 0.40f);
        boxCol.center = Vector3.up * 0.10f;

        var clicker = item.AddComponent<ArmoryItemClicker>();
        clicker.weaponToEquip = type;
    }
}

public class ArmoryItemClicker : MonoBehaviour
{
    public WeaponType weaponToEquip;

    private void OnMouseDown()
    {
        if (TacticalArmoryManager.Instance != null)
        {
            TacticalArmoryManager.Instance.EquipWeapon(weaponToEquip);
        }
    }
}
