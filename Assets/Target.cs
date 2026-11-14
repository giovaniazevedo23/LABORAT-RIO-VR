using System;
using UnityEngine;

public class Target : MonoBehaviour
{
    [Header("Identificação do Alvo")]
    public string targetName = "Alvo";
    public int scoreValue = 100;

    [Header("Feedback Visual de Impacto")]
    [ColorUsage(true, true)]
    public Color hitEmissionColor = new Color(0.1f, 4f, 0.5f, 1f); // Neon green glow
    private Color originalEmissionColor;
    private Color originalBaseColor;
    private Renderer targetRenderer;
    private bool hasOriginalProperties = false;

    public static event Action<TargetHitData> OnTargetHit;

    public struct TargetHitData
    {
        public string targetName;
        public Vector3 targetCenter;
        public Vector3 hitPoint;
        public float distanceFromCenter;
        public int points;
    }

    private void Awake()
    {
        targetRenderer = GetComponent<Renderer>();
        if (targetRenderer != null && targetRenderer.material != null)
        {
            originalBaseColor = targetRenderer.material.color;
            if (targetRenderer.material.HasProperty("_EmissionColor"))
            {
                originalEmissionColor = targetRenderer.material.GetColor("_EmissionColor");
            }
            hasOriginalProperties = true;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.name.Contains("Projetil") || collision.collider.GetComponent<Rigidbody>() != null)
        {
            Vector3 hitPoint = collision.contacts.Length > 0 ? collision.contacts[0].point : transform.position;
            float dist = Vector3.Distance(transform.position, hitPoint);

            TargetHitData hitData = new TargetHitData
            {
                targetName = string.IsNullOrEmpty(targetName) ? gameObject.name : targetName,
                targetCenter = transform.position,
                hitPoint = hitPoint,
                distanceFromCenter = dist,
                points = scoreValue
            };

            OnTargetHit?.Invoke(hitData);
            TriggerVisualFeedback();
        }
    }

    public void TriggerVisualFeedback()
    {
        if (targetRenderer != null)
        {
            targetRenderer.material.color = Color.green;
            if (targetRenderer.material.HasProperty("_EmissionColor"))
            {
                targetRenderer.material.EnableKeyword("_EMISSION");
                targetRenderer.material.SetColor("_EmissionColor", hitEmissionColor);
            }
            CancelInvoke(nameof(ResetColor));
            Invoke(nameof(ResetColor), 0.7f);
        }
    }

    public void ResetColor()
    {
        if (targetRenderer != null && hasOriginalProperties)
        {
            targetRenderer.material.color = originalBaseColor;
            if (targetRenderer.material.HasProperty("_EmissionColor"))
            {
                targetRenderer.material.SetColor("_EmissionColor", originalEmissionColor);
            }
        }
    }
}
