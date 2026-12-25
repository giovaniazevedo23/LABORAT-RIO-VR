using System;
using UnityEngine;

public class Target : MonoBehaviour
{
    [Header("Identificação do Alvo")]
    public string targetName = "Alvo Balístico";
    public int scoreValue = 100;
    public float targetDistanceMeters = 20f;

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
            RegisterHitInternal(hitPoint, 30f, 45f, Vector3.zero, Time.time - 1f, transform.position.y);
        }
    }

    public void RegisterHit(Vector3 hitPoint, float v0, float theta, Vector3 launchPos, float launchTime, float peakY)
    {
        RegisterHitInternal(hitPoint, v0, theta, launchPos, launchTime, peakY);
    }

    private void RegisterHitInternal(Vector3 hitPoint, float v0, float theta, Vector3 launchPos, float launchTime, float peakY)
    {
        float dist = Vector3.Distance(transform.position, hitPoint);
        int pts = scoreValue;
        string ringDesc = "Centro Perfeito (Bullseye 100%)";

        if (dist > 0.55f)
        {
            pts = Mathf.RoundToInt(scoreValue * 0.25f);
            ringDesc = "Anel Externo (25%)";
        }
        else if (dist > 0.22f)
        {
            pts = Mathf.RoundToInt(scoreValue * 0.5f);
            ringDesc = "Anel Intermediário (50%)";
        }

        TriggerVisualFeedback();

        TargetHitData hitData = new TargetHitData
        {
            targetName = string.IsNullOrEmpty(targetName) ? gameObject.name : targetName,
            targetCenter = transform.position,
            hitPoint = hitPoint,
            distanceFromCenter = dist,
            points = pts
        };
        OnTargetHit?.Invoke(hitData);

        if (TacticalVisorHUD.Instance != null)
        {
            TacticalVisorHUD.Instance.AddScore(pts, 30);
            TacticalVisorHUD.Instance.ShowKillNotification($"🎯 ALVO ATINGIDO: {ringDesc}! +{pts} pts (+30 $P)");

            float tObs = Mathf.Max(0.05f, Time.time - launchTime);
            float hObs = Mathf.Max(0f, peakY - launchPos.y);
            Vector3 planar = new Vector3(hitPoint.x - launchPos.x, 0f, hitPoint.z - launchPos.z);
            float rObs = planar.magnitude;
            TacticalVisorHUD.Instance.ShowShotAnalysis(v0, theta, tObs, hObs, rObs, $"🎯 {targetName} ({ringDesc})");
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
