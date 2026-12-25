using System.Collections;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public class TacticalSoldier : MonoBehaviour
{
    [Header("Configuração do Soldado Inimigo")]
    public string soldierId = "Soldado Alfa";
    public float maxHealth = 100f;
    public float currentHealth = 100f;
    public int scoreReward = 100;
    public float moveSpeed = 0.85f;
    public bool isAdvancing = true;

    [Header("IA de Combate (Tiros no Jogador)")]
    public bool canShoot = true;
    public float minShootInterval = 2.2f;
    public float maxShootInterval = 3.8f;
    public float bulletDamage = 15f;

    [Header("Variante Visual")]
    public int faceVariant = 0;

    [Header("Hitboxes e Estado")]
    public bool isDead = false;
    public bool isTowerSniper = false;
    public bool isParachuting = false;

    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    private Rigidbody rb;
    private GameObject healthBarObj;
    private RectTransform healthFillRT;
    private Image healthFill;
    private Transform muzzlePoint;
    private GameObject enemyMuzzleFlash;
    private Light enemyMuzzleLight;
    private GameObject parachuteCanopyObj;

    public static System.Action<string, int, bool> OnSoldierKilled;

    private float strafeSeed;
    private bool isFiringPause = false;

    private void Awake()
    {
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;
        currentHealth = maxHealth;
        strafeSeed = Random.Range(0f, 100f);

        BuildRealisticSoldierCharacter();
        BuildFloatingHealthBar();
    }

    private void Start()
    {
        if (Application.isPlaying && canShoot)
        {
            StartCoroutine(CombatShootingRoutine());
        }
    }

    private void Update()
    {
        if (!Application.isPlaying || isDead) return;

        // 1. Lógica de Descida com Paraquedas (Onda 3)
        if (isParachuting)
        {
            // Descida suave com resistência do ar e leve oscilação pendular
            float descentSpeed = 2.8f;
            float sway = Mathf.Sin(Time.time * 2.4f + strafeSeed) * 0.45f * Time.deltaTime;
            transform.position += new Vector3(sway, -descentSpeed * Time.deltaTime, 0f);

            // Toque no solo
            if (transform.position.y <= 0.05f)
            {
                transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
                TouchdownParachute();
            }
            return;
        }

        // 2. Lógica de Atirador de Elite na Torre (Permanece elevado)
        if (isTowerSniper)
        {
            if (Camera.main != null)
            {
                Vector3 toPlayer = Camera.main.transform.position - transform.position;
                toPlayer.y = 0f;
                if (toPlayer.sqrMagnitude > 0.1f)
                {
                    transform.rotation = Quaternion.LookRotation(toPlayer);
                }
            }
            return;
        }

        // 3. Avanço tático contínuo pelo solo com movimentação evasiva (zigue-zague)
        if (isAdvancing && !isFiringPause && transform.position.z > 3.2f)
        {
            float forwardDelta = moveSpeed * Time.deltaTime;
            float strafeDelta = Mathf.Sin(Time.time * 2.2f + strafeSeed) * 0.65f * Time.deltaTime;
            transform.position += new Vector3(strafeDelta, 0f, -forwardDelta);

            // Orienta o soldado em direção ao jogador
            if (Camera.main != null)
            {
                Vector3 toPlayer = Camera.main.transform.position - transform.position;
                toPlayer.y = 0f;
                if (toPlayer.sqrMagnitude > 0.1f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toPlayer), Time.deltaTime * 3.5f);
                }
            }
        }
    }

    public void DeployWithParachute(Vector3 startAirPos)
    {
        transform.position = startAirPos;
        isParachuting = true;
        isAdvancing = false;

        // Constrói a Cúpula do Paraquedas 3D
        parachuteCanopyObj = new GameObject("Paraquedas_3D");
        parachuteCanopyObj.transform.SetParent(transform, false);
        parachuteCanopyObj.transform.localPosition = new Vector3(0f, 2.4f, 0f);

        // Cúpula do velame em formato de domo
        GameObject canopy = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        canopy.name = "Velame";
        canopy.transform.SetParent(parachuteCanopyObj.transform, false);
        canopy.transform.localPosition = Vector3.zero;
        canopy.transform.localScale = new Vector3(2.6f, 0.35f, 2.6f);
        Destroy(canopy.GetComponent<Collider>());

        var mr = canopy.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            Material pMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            pMat.SetColor("_BaseColor", new Color(0.85f, 0.88f, 0.90f)); // Branco tático
            pMat.SetFloat("_Metallic", 0.05f);
            pMat.SetFloat("_Smoothness", 0.20f);
            mr.sharedMaterial = pMat;
        }

        // 4 Cordas de sustentação ligando o velame aos ombros do soldado
        float cordRadius = 1.15f;
        Vector3[] lineCorners = {
            new Vector3(-cordRadius, 0f, -cordRadius),
            new Vector3(cordRadius, 0f, -cordRadius),
            new Vector3(-cordRadius, 0f, cordRadius),
            new Vector3(cordRadius, 0f, cordRadius)
        };

        for (int i = 0; i < 4; i++)
        {
            GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            line.name = $"Corda_{i}";
            line.transform.SetParent(parachuteCanopyObj.transform, false);
            Vector3 midPoint = (lineCorners[i] + new Vector3(0f, -1.2f, 0f)) * 0.5f;
            line.transform.localPosition = midPoint;
            line.transform.up = (lineCorners[i] - new Vector3(0f, -1.2f, 0f)).normalized;
            line.transform.localScale = new Vector3(0.012f, 0.70f, 0.012f);
            Destroy(line.GetComponent<Collider>());
        }
    }

    private void TouchdownParachute()
    {
        isParachuting = false;
        isAdvancing = true;

        if (parachuteCanopyObj != null)
        {
            // Desconecta o paraquedas e remove suavemente
            parachuteCanopyObj.transform.SetParent(null);
            Destroy(parachuteCanopyObj, 0.85f);
            parachuteCanopyObj = null;
        }

        // Orienta para o jogador ao aterrissar
        if (Camera.main != null)
        {
            Vector3 toPlayer = Camera.main.transform.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.1f) transform.rotation = Quaternion.LookRotation(toPlayer);
        }
    }

    private void BuildRealisticSoldierCharacter()
    {
        TacticalSoldierModel.BuildSoldierHierarchy(gameObject, out muzzlePoint, out enemyMuzzleFlash, out enemyMuzzleLight);

        rb = gameObject.GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.mass = 80f;
        rb.isKinematic = true;
    }

    private void BuildFloatingHealthBar()
    {
        healthBarObj = new GameObject("HealthBar_UI");
        healthBarObj.transform.SetParent(transform, false);
        healthBarObj.transform.localPosition = new Vector3(0f, 2.05f, 0f);

        Canvas canvas = healthBarObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        RectTransform rt = healthBarObj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(140f, 16f);
        healthBarObj.transform.localScale = Vector3.one * 0.008f;

        GameObject bg = new GameObject("Fundo");
        bg.transform.SetParent(healthBarObj.transform, false);
        RectTransform bgRT = bg.AddComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero;
        bgRT.anchorMax = Vector2.one;
        bgRT.sizeDelta = Vector2.zero;
        var bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.1f, 0.1f, 0.1f, 0.9f);
        bgImg.raycastTarget = false;

        GameObject fill = new GameObject("Vida");
        fill.transform.SetParent(bg.transform, false);
        healthFillRT = fill.AddComponent<RectTransform>();
        healthFillRT.anchorMin = new Vector2(0f, 0f);
        healthFillRT.anchorMax = new Vector2(1f, 1f);
        healthFillRT.sizeDelta = Vector2.zero;
        healthFillRT.offsetMin = Vector2.zero;
        healthFillRT.offsetMax = Vector2.zero;
        healthFill = fill.AddComponent<Image>();
        healthFill.color = new Color(0.95f, 0.2f, 0.2f, 1f);
        healthFill.raycastTarget = false;
    }

    private IEnumerator CombatShootingRoutine()
    {
        while (!isDead)
        {
            yield return new WaitForSeconds(Random.Range(minShootInterval, maxShootInterval));

            if (!isDead && Camera.main != null)
            {
                isFiringPause = true;
                int burst = Random.Range(1, 3);
                for (int b = 0; b < burst; b++)
                {
                    if (isDead) break;
                    ShootAtPlayer();
                    yield return new WaitForSeconds(0.20f);
                }
                yield return new WaitForSeconds(0.35f);
                isFiringPause = false;
            }
        }
    }

    private void ShootAtPlayer()
    {
        if (muzzlePoint == null || Camera.main == null) return;
        if (TacticalCombatManager.Instance != null && !TacticalCombatManager.Instance.CanEnemyShoot()) return;

        if (TacticalCombatManager.Instance != null)
        {
            TacticalCombatManager.Instance.RegisterEnemyShot();
        }

        StartCoroutine(EnemyFlashRoutine());

        GameObject bullet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bullet.name = "Bala_Inimigo";
        bullet.transform.position = muzzlePoint.position;
        bullet.transform.localScale = Vector3.one * 0.08f;

        Material bulletMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        bulletMat.SetColor("_BaseColor", new Color(1.0f, 0.65f, 0.1f));
        bullet.GetComponent<MeshRenderer>().sharedMaterial = bulletMat;

        TrailRenderer tr = bullet.AddComponent<TrailRenderer>();
        tr.time = 0.2f;
        tr.startWidth = 0.06f;
        tr.endWidth = 0.01f;
        tr.material = bulletMat;

        EnemyBullet eb = bullet.AddComponent<EnemyBullet>();
        eb.damage = bulletDamage;
        eb.speed = 36f;

        Vector3 targetPos = Camera.main.transform.position + Random.insideUnitSphere * 0.25f;
        eb.Initialize(targetPos);
    }

    private IEnumerator EnemyFlashRoutine()
    {
        if (enemyMuzzleFlash != null)
        {
            enemyMuzzleFlash.SetActive(true);
            if (enemyMuzzleLight != null) enemyMuzzleLight.enabled = true;

            yield return new WaitForSeconds(0.06f);

            if (enemyMuzzleFlash != null) enemyMuzzleFlash.SetActive(false);
            if (enemyMuzzleLight != null) enemyMuzzleLight.enabled = false;
        }
    }

    public void TakeDamage(float damage, Vector3 hitPoint, Vector3 hitDirection, bool isHead)
    {
        if (isDead) return;

        currentHealth = Mathf.Max(0f, currentHealth - damage);
        float pct = Mathf.Clamp01(currentHealth / maxHealth);

        if (healthFillRT != null)
        {
            healthFillRT.anchorMax = new Vector2(pct, 1f);
            healthFillRT.offsetMax = Vector2.zero;
            healthFillRT.offsetMin = Vector2.zero;
        }

        SpawnDamagePopup(damage, isHead);
        SpawnRealisticBloodSplatter(hitPoint, hitDirection, isHead);
        StartCoroutine(Flinch(hitDirection));

        if (currentHealth <= 0f)
        {
            Die(hitDirection, isHead);
        }
    }

    private void SpawnDamagePopup(float dmg, bool isHead)
    {
        GameObject popObj = new GameObject("DamagePopup");
        popObj.transform.position = transform.position + Vector3.up * 2.3f + Random.insideUnitSphere * 0.15f;
        popObj.transform.localScale = Vector3.one * 0.012f;

        Canvas c = popObj.AddComponent<Canvas>();
        c.renderMode = RenderMode.WorldSpace;

        GameObject txtObj = new GameObject("Text");
        txtObj.transform.SetParent(popObj.transform, false);
        Text t = txtObj.AddComponent<Text>();
        t.text = isHead ? $"🎯 -{Mathf.RoundToInt(dmg)} HEADSHOT!" : $"-{Mathf.RoundToInt(dmg)}";
        t.fontSize = isHead ? 26 : 22;
        t.fontStyle = FontStyle.Bold;
        t.color = isHead ? new Color(1f, 0.85f, 0.1f) : new Color(1f, 0.2f, 0.2f);
        t.alignment = TextAnchor.MiddleCenter;

        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
        t.font = f;

        StartCoroutine(AnimateDamagePopup(popObj));
    }

    private IEnumerator AnimateDamagePopup(GameObject pop)
    {
        float elapsed = 0f;
        Vector3 start = pop.transform.position;
        while (elapsed < 0.75f)
        {
            elapsed += Time.deltaTime;
            pop.transform.position = start + Vector3.up * (elapsed * 0.8f);
            if (Camera.main != null)
            {
                pop.transform.rotation = Quaternion.LookRotation(pop.transform.position - Camera.main.transform.position);
            }
            yield return null;
        }
        Destroy(pop);
    }

    private void SpawnRealisticBloodSplatter(Vector3 point, Vector3 direction, bool isHead)
    {
        GameObject fxObj = new GameObject("Sangue_Impacto_Balistico");
        fxObj.transform.position = point;
        fxObj.transform.rotation = Quaternion.LookRotation(direction);

        ParticleSystem ps = fxObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 0.65f;
        main.startSpeed = isHead ? 7.0f : 4.5f;
        main.startSize = isHead ? 0.10f : 0.07f;
        main.startColor = new Color(0.85f, 0.05f, 0.05f, 0.95f);
        main.gravityModifier = 1.4f;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, isHead ? 45 : 28) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 32f;

        var renderer = fxObj.GetComponent<ParticleSystemRenderer>();
        renderer.material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        renderer.material.color = main.startColor.color;

        ps.Play();
        Destroy(fxObj, 1.5f);
    }

    private IEnumerator Flinch(Vector3 dir)
    {
        Vector3 orig = transform.position;
        transform.position += -dir.normalized * 0.10f;
        yield return new WaitForSeconds(0.08f);
        if (!isDead) transform.position = orig;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (isDead) return;
        ProcessDirectHit(collision.gameObject, collision.contacts.Length > 0 ? collision.contacts[0].point : transform.position + Vector3.up * 1.2f, collision.relativeVelocity.normalized);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isDead) return;
        ProcessDirectHit(other.gameObject, other.transform.position, other.transform.forward);
    }

    public void ProcessDirectHit(GameObject bulletObj, Vector3 hitPoint, Vector3 hitDir)
    {
        if (isDead) return;

        // Ignora balas dos próprios inimigos
        if (bulletObj.name.Contains("Bala_Inimigo") || bulletObj.GetComponent<EnemyBullet>() != null) return;

        if (bulletObj.name.Contains("Projetil") || bulletObj.name.Contains("Bala") || bulletObj.name.Contains("Bullet") || bulletObj.GetComponent<BallisticBullet>() != null || bulletObj.GetComponent<Rigidbody>() != null)
        {
            float relHeight = hitPoint.y - transform.position.y;
            bool isHead = relHeight >= 1.45f;
            bool isLeg = relHeight < 0.85f;
            float damage = isHead ? 100f : (isLeg ? 40f : 60f);

            TakeDamage(damage, hitPoint, hitDir, isHead);
            Destroy(bulletObj);
        }
    }

    private void Die(Vector3 hitDir, bool isHead)
    {
        isDead = true;
        if (healthBarObj != null) healthBarObj.SetActive(false);

        int finalScore = isHead ? (scoreReward * 2) : scoreReward;
        OnSoldierKilled?.Invoke(soldierId, finalScore, isHead);

        var colliders = GetComponentsInChildren<Collider>();
        foreach (var c in colliders) c.enabled = false;

        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.AddForce(hitDir.normalized * 7f + Vector3.up * 2f, ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * 12f, ForceMode.Impulse);
        }

        Destroy(gameObject, 3.5f);
    }
}

public class SoldierHitbox : MonoBehaviour
{
    public TacticalSoldier soldier;
    public float damageMultiplier = 50f;
    public bool isHeadshot = false;

    private void OnCollisionEnter(Collision collision)
    {
        HandleAnyHit(collision.gameObject, collision.contacts.Length > 0 ? collision.contacts[0].point : transform.position, collision.relativeVelocity.normalized);
    }

    private void OnTriggerEnter(Collider other)
    {
        HandleAnyHit(other.gameObject, transform.position, transform.forward);
    }

    private void HandleAnyHit(GameObject obj, Vector3 hitPoint, Vector3 hitDir)
    {
        if (soldier == null || soldier.isDead) return;
        if (obj.name.Contains("Bala_Inimigo") || obj.GetComponent<EnemyBullet>() != null) return;

        if (obj.name.Contains("Projetil") || obj.name.Contains("Bala") || obj.name.Contains("Bullet") || obj.GetComponent<BallisticBullet>() != null || obj.GetComponent<Rigidbody>() != null)
        {
            soldier.TakeDamage(damageMultiplier, hitPoint, hitDir, isHeadshot);
            Destroy(obj);
        }
    }
}