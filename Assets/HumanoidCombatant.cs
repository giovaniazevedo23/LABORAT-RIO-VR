using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class HumanoidCombatant : MonoBehaviour
{
    [Header("Identificação e Pontuação")]
    public string combatantName = "Combatente Tático";
    public int baseScore = 150;
    public float maxHealth = 100f;
    public float currentHealth = 100f;

    [Header("Distância e Nível")]
    public float distanceFromPlayer = 15f;
    public bool isDefeated = false;

    private Vector3 initialPosition;
    private Quaternion initialRotation;
    private GameObject healthBarObj;
    private Image healthFill;
    private Text nameText;
    private Rigidbody rootRb;

    // Materiais PBR
    private Material uniformMat;
    private Material armorMat;
    private Material helmetMat;
    private Material visorMat;

    public static System.Action<string, int, bool> OnCombatantHit;

    private void Awake()
    {
        // Componente obsoleto: purga o GameObject legado imediatamente
        if (Application.isPlaying) Destroy(gameObject);
        else DestroyImmediate(gameObject);
        return;
    }

    private void BuildHumanoidMesh()
    {
        // Criação de materiais táticos de combate
        uniformMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        uniformMat.SetColor("_BaseColor", new Color(0.20f, 0.24f, 0.22f)); // Verde militar / camuflagem escura
        uniformMat.SetFloat("_Metallic", 0.1f);
        uniformMat.SetFloat("_Smoothness", 0.3f);

        armorMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        armorMat.SetColor("_BaseColor", new Color(0.12f, 0.14f, 0.16f)); // Colete preto balístico
        armorMat.SetFloat("_Metallic", 0.4f);
        armorMat.SetFloat("_Smoothness", 0.5f);

        helmetMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        helmetMat.SetColor("_BaseColor", new Color(0.15f, 0.18f, 0.16f)); // Capacete balístico
        helmetMat.SetFloat("_Metallic", 0.6f);
        helmetMat.SetFloat("_Smoothness", 0.6f);

        visorMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        visorMat.SetColor("_BaseColor", new Color(1f, 0.35f, 0.05f)); // Viseira tática laranja neon
        visorMat.SetColor("_EmissionColor", new Color(3.5f, 1.2f, 0.1f));
        visorMat.EnableKeyword("_EMISSION");

        // 1. Tronco / Colete Balístico (Body)
        GameObject torso = CreateBodyPart("Torso", PrimitiveType.Cube,
            new Vector3(0f, 1.15f, 0f),
            new Vector3(0.46f, 0.55f, 0.28f),
            armorMat, 50f, false);

        // 2. Cabeça e Capacete (Head / Headshot zone)
        GameObject head = CreateBodyPart("Cabeca", PrimitiveType.Sphere,
            new Vector3(0f, 1.62f, 0f),
            new Vector3(0.24f, 0.28f, 0.24f),
            helmetMat, 100f, true);

        // Viseira tática iluminada
        GameObject visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        visor.name = "Viseira";
        visor.transform.SetParent(head.transform, false);
        visor.transform.localPosition = new Vector3(0f, 0.02f, 0.11f);
        visor.transform.localScale = new Vector3(0.18f, 0.06f, 0.06f);
        Destroy(visor.GetComponent<Collider>());
        visor.GetComponent<MeshRenderer>().sharedMaterial = visorMat;

        // 3. Braço Direito e Esquerdo
        CreateBodyPart("Braco_Dir", PrimitiveType.Cylinder,
            new Vector3(0.32f, 1.10f, 0.02f),
            new Vector3(0.12f, 0.26f, 0.12f),
            uniformMat, 30f, false);

        CreateBodyPart("Braco_Esq", PrimitiveType.Cylinder,
            new Vector3(-0.32f, 1.10f, 0.02f),
            new Vector3(0.12f, 0.26f, 0.12f),
            uniformMat, 30f, false);

        // 4. Pernas
        CreateBodyPart("Perna_Dir", PrimitiveType.Cylinder,
            new Vector3(0.15f, 0.48f, 0f),
            new Vector3(0.14f, 0.46f, 0.14f),
            uniformMat, 25f, false);

        CreateBodyPart("Perna_Esq", PrimitiveType.Cylinder,
            new Vector3(-0.15f, 0.48f, 0f),
            new Vector3(0.14f, 0.46f, 0.14f),
            uniformMat, 25f, false);

        // Rigidbody na raiz para reação física e impacto
        rootRb = GetComponent<Rigidbody>();
        if (rootRb == null) rootRb = gameObject.AddComponent<Rigidbody>();
        rootRb.mass = 75f;
        rootRb.isKinematic = true; // Permanece firme até ser atingido/derrotado
    }

    private GameObject CreateBodyPart(string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat, float damageMultiplier, bool isHead)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(transform, false);
        part.transform.localPosition = pos;
        part.transform.localScale = scale;

        part.GetComponent<MeshRenderer>().sharedMaterial = mat;

        // Adiciona detector de acerto específico
        HitBox hitBox = part.AddComponent<HitBox>();
        hitBox.combatant = this;
        hitBox.damageAmount = damageMultiplier;
        hitBox.isHeadshot = isHead;

        return part;
    }

    private void BuildFloatingHealthBar()
    {
        healthBarObj = new GameObject("HealthBar_UI");
        healthBarObj.transform.SetParent(transform, false);
        healthBarObj.transform.localPosition = new Vector3(0f, 2.05f, 0f);

        Canvas canvas = healthBarObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        RectTransform rt = healthBarObj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(160f, 30f);
        healthBarObj.transform.localScale = Vector3.one * 0.005f;

        // Fundo da barra
        GameObject bg = new GameObject("Bg");
        bg.transform.SetParent(healthBarObj.transform, false);
        Image bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.1f, 0.1f, 0.1f, 0.85f);
        RectTransform bgRT = bg.GetComponent<RectTransform>();
        bgRT.sizeDelta = new Vector2(160f, 18f);

        // Preenchimento de vida
        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(bg.transform, false);
        healthFill = fill.AddComponent<Image>();
        healthFill.color = new Color(0.2f, 0.85f, 0.3f);
        RectTransform fillRT = fill.GetComponent<RectTransform>();
        fillRT.sizeDelta = new Vector2(156f, 14f);

        // Nome / Rótulo
        GameObject nameLbl = new GameObject("Name");
        nameLbl.transform.SetParent(healthBarObj.transform, false);
        nameText = nameLbl.AddComponent<Text>();
        nameText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (nameText.font == null) nameText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        nameText.text = $"{combatantName} ({distanceFromPlayer:F0}m)";
        nameText.fontSize = 13;
        nameText.alignment = TextAnchor.MiddleCenter;
        nameText.color = Color.white;
        RectTransform nameRT = nameLbl.GetComponent<RectTransform>();
        nameRT.anchoredPosition = new Vector2(0f, 16f);
        nameRT.sizeDelta = new Vector2(200f, 20f);
    }

    private void Update()
    {
        // Faz a barra de vida sempre olhar para a câmera do jogador
        if (healthBarObj != null && Camera.main != null)
        {
            healthBarObj.transform.rotation = Quaternion.LookRotation(healthBarObj.transform.position - Camera.main.transform.position);
        }
    }

    public void OnHit(float damage, Vector3 hitPoint, Vector3 hitDirection, bool isHeadshot)
    {
        if (isDefeated) return;

        currentHealth -= damage;
        float healthPct = Mathf.Clamp01(currentHealth / maxHealth);

        // Atualiza a barra de vida
        if (healthFill != null)
        {
            healthFill.rectTransform.sizeDelta = new Vector2(156f * healthPct, 14f);
            healthFill.color = Color.Lerp(Color.red, Color.green, healthPct);
        }

        // 1. Efeitos Visuais Realistas de Impacto Balístico / Sangue de Combate
        SpawnBloodAndSparksFX(hitPoint, hitDirection, isHeadshot);

        // 2. Notificação sonora e de telemetria
        int scoreGained = isHeadshot ? (baseScore * 2) : baseScore;
        OnCombatantHit?.Invoke(combatantName, scoreGained, isHeadshot);

        // Feedback de impacto físico
        StartCoroutine(FlinchReaction(hitDirection));

        if (currentHealth <= 0f)
        {
            DefeatCombatant(hitDirection);
        }
    }

    private void SpawnBloodAndSparksFX(Vector3 point, Vector3 direction, bool isHeadshot)
    {
        // Cria sistema procedural de partículas de impacto de tiro com sangue carmesim e faíscas balísticas
        GameObject fxObj = new GameObject("Balistic_Impact_FX");
        fxObj.transform.position = point;
        fxObj.transform.rotation = Quaternion.LookRotation(direction);

        ParticleSystem ps = fxObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 0.5f;
        main.startSpeed = isHeadshot ? 5.5f : 3.5f;
        main.startSize = isHeadshot ? 0.08f : 0.05f;
        main.startColor = isHeadshot ? new Color(0.85f, 0.05f, 0.05f, 0.95f) : new Color(0.75f, 0.1f, 0.1f, 0.9f);
        main.gravityModifier = 1.2f;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, isHeadshot ? 35 : 20) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 25f;

        var renderer = fxObj.GetComponent<ParticleSystemRenderer>();
        renderer.material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        renderer.material.color = main.startColor.color;

        ps.Play();
        Destroy(fxObj, 1.2f);
    }

    private IEnumerator FlinchReaction(Vector3 hitDirection)
    {
        Vector3 origPos = transform.position;
        Vector3 kickback = -hitDirection.normalized * 0.08f;
        transform.position += kickback;
        yield return new WaitForSeconds(0.08f);
        transform.position = origPos;
    }

    private void DefeatCombatant(Vector3 fallDirection)
    {
        isDefeated = true;
        if (healthBarObj != null) healthBarObj.SetActive(false);

        // Libera física para tombar no chão realisticamente
        if (rootRb != null)
        {
            rootRb.isKinematic = false;
            rootRb.useGravity = true;
            rootRb.AddForce(fallDirection.normalized * 8f + Vector3.up * 2f, ForceMode.Impulse);
            rootRb.AddTorque(Random.insideUnitSphere * 15f, ForceMode.Impulse);
        }

        // Agenda ressurgimento para continuidade do treino
        StartCoroutine(RespawnRoutine());
    }

    private IEnumerator RespawnRoutine()
    {
        yield return new WaitForSeconds(4.5f);

        if (rootRb != null)
        {
            rootRb.isKinematic = true;
            rootRb.linearVelocity = Vector3.zero;
            rootRb.angularVelocity = Vector3.zero;
        }

        transform.position = initialPosition;
        transform.rotation = initialRotation;
        currentHealth = maxHealth;
        isDefeated = false;

        if (healthBarObj != null)
        {
            healthBarObj.SetActive(true);
            if (healthFill != null)
            {
                healthFill.rectTransform.sizeDelta = new Vector2(156f, 14f);
                healthFill.color = Color.green;
            }
        }
    }
}

public class HitBox : MonoBehaviour
{
    public HumanoidCombatant combatant;
    public float damageAmount = 50f;
    public bool isHeadshot = false;

    private void OnCollisionEnter(Collision collision)
    {
        // Se foi atingido por um projétil do jogador
        if (collision.gameObject.name.Contains("Projetil") || collision.gameObject.GetComponent<Rigidbody>() != null)
        {
            Vector3 hitPoint = collision.contacts.Length > 0 ? collision.contacts[0].point : transform.position;
            Vector3 hitDir = collision.relativeVelocity.normalized;
            combatant.OnHit(damageAmount, hitPoint, hitDir, isHeadshot);
        }
    }
}
