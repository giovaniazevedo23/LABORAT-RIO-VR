using System;
using UnityEngine;

public class Target : MonoBehaviour
{
    [Header("Identificação do Alvo")]
    public string targetName = "Alvo";
    public int scoreValue = 100;

    [Header("Feedback Visual de Impacto")]
    public Color hitColor = Color.green;
    private Color originalColor = Color.white;
    private Renderer targetRenderer;
    private bool hasOriginalColor = false;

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
            originalColor = targetRenderer.material.color;
            hasOriginalColor = true;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Detecta impacto do projétil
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
            targetRenderer.material.color = hitColor;
            CancelInvoke(nameof(ResetColor));
            Invoke(nameof(ResetColor), 0.6f);
        }
    }

    public void ResetColor()
    {
        if (targetRenderer != null && hasOriginalColor)
        {
            targetRenderer.material.color = originalColor;
        }
    }
}
