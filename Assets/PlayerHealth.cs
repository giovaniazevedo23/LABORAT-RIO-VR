using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHealth : MonoBehaviour
{
    public static PlayerHealth Instance { get; private set; }

    [Header("Pontos de Vida e Escudo")]
    public float maxHealth = 100f;
    public float currentHealth = 100f;
    public float maxShield = 50f;
    public float currentShield = 50f;

    [Header("Regeneração de Escudo")]
    public bool enableShieldRegen = true;
    public float shieldRegenDelay = 4.5f;
    public float shieldRegenRate = 12f;

    private float lastDamageTime;
    private GameObject damageFlashObj;
    private Image damageFlashImg;

    public static System.Action<float, float> OnHealthChanged;
    public static System.Action OnPlayerDied;

    private void Awake()
    {
        Instance = this;
        currentHealth = maxHealth;
        currentShield = maxShield;
        CreateDamageFlashUI();
    }

    private void CreateDamageFlashUI()
    {
        // Cria tela vermelha translúcida de feedback de dano para VR
        Transform cam = Camera.main != null ? Camera.main.transform : transform;
        GameObject flashCanvas = new GameObject("DamageFlash_Canvas");
        flashCanvas.transform.SetParent(cam, false);
        flashCanvas.transform.localPosition = new Vector3(0f, 0f, 0.45f);

        Canvas canvas = flashCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        RectTransform rt = flashCanvas.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(800f, 600f);
        flashCanvas.transform.localScale = Vector3.one * 0.001f;

        damageFlashObj = new GameObject("FlashImage");
        damageFlashObj.transform.SetParent(flashCanvas.transform, false);
        damageFlashImg = damageFlashObj.AddComponent<Image>();
        damageFlashImg.color = new Color(0.85f, 0.05f, 0.05f, 0f); // Invisível até levar tiro
        RectTransform imgRT = damageFlashObj.GetComponent<RectTransform>();
        imgRT.anchorMin = Vector2.zero;
        imgRT.anchorMax = Vector2.one;
        imgRT.sizeDelta = Vector2.zero;
    }

    private void Update()
    {
        // Regeneração gradual de escudo após tempo sem tomar dano
        if (enableShieldRegen && currentShield < maxShield && Time.time - lastDamageTime > shieldRegenDelay)
        {
            currentShield = Mathf.Min(maxShield, currentShield + shieldRegenRate * Time.deltaTime);
            OnHealthChanged?.Invoke(currentHealth, currentShield);
        }
    }

    public void TakeDamage(float damage, Vector3 attackerPosition)
    {
        lastDamageTime = Time.time;

        // 1. Escudo absorve o impacto primeiro
        if (currentShield > 0f)
        {
            if (currentShield >= damage)
            {
                currentShield -= damage;
                damage = 0f;
            }
            else
            {
                damage -= currentShield;
                currentShield = 0f;
            }
        }

        // 2. Dano restante atinge a vida
        if (damage > 0f)
        {
            currentHealth = Mathf.Max(0f, currentHealth - damage);
        }

        // Feedback visual vermelho de sangue/dano na visão
        StartCoroutine(FlashDamageRoutine());

        // Notifica HUD
        OnHealthChanged?.Invoke(currentHealth, currentShield);

        if (currentHealth <= 0f)
        {
            OnPlayerDied?.Invoke();
            StartCoroutine(PlayerDeathAndRespawnRoutine());
        }
    }

    public void ResetHealth()
    {
        currentHealth = maxHealth;
        currentShield = maxShield;
        OnHealthChanged?.Invoke(currentHealth, currentShield);
        if (damageFlashImg != null) damageFlashImg.color = new Color(0.9f, 0.05f, 0.05f, 0f);
    }

    private IEnumerator FlashDamageRoutine()
    {
        if (damageFlashImg != null)
        {
            damageFlashImg.color = new Color(0.9f, 0.05f, 0.05f, 0.45f);
            float elapsed = 0f;
            while (elapsed < 0.35f)
            {
                elapsed += Time.deltaTime;
                float alpha = Mathf.Lerp(0.45f, 0f, elapsed / 0.35f);
                damageFlashImg.color = new Color(0.9f, 0.05f, 0.05f, alpha);
                yield return null;
            }
            damageFlashImg.color = new Color(0.9f, 0.05f, 0.05f, 0f);
        }
    }

    private IEnumerator PlayerDeathAndRespawnRoutine()
    {
        // Jogador abatido: recupera após 3 segundos
        yield return new WaitForSeconds(3.0f);
        currentHealth = maxHealth;
        currentShield = maxShield;
        OnHealthChanged?.Invoke(currentHealth, currentShield);
    }
}