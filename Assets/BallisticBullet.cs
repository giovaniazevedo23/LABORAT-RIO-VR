using UnityEngine;

public class BallisticBullet : MonoBehaviour
{
    [Header("Dano Balístico")]
    public float baseDamage = 60f;
    public float headshotDamage = 100f;
    public float legDamage = 40f;

    [Header("Telemetria e Análise do Disparo")]
    public Vector3 launchPosition;
    public float launchSpeed = 30f;
    public float launchAngle = 45f;
    public float launchTime = 0f;
    private float peakY;
    private Vector3 prevPos;
    private bool hasImpacted = false;

    public void InitTelemetry(Vector3 pos, float speed, float angle)
    {
        launchPosition = pos;
        launchSpeed = speed;
        launchAngle = angle;
        launchTime = Time.time;
        peakY = pos.y;
        prevPos = pos;
    }

    private void Start()
    {
        if (launchTime <= 0.001f)
        {
            InitTelemetry(transform.position, 30f, 45f);
        }
    }

    private void FixedUpdate()
    {
        if (hasImpacted) return;

        peakY = Mathf.Max(peakY, transform.position.y);

        Vector3 curPos = transform.position;
        Vector3 delta = curPos - prevPos;
        float dist = delta.magnitude;

        if (dist > 0.02f)
        {
            // Continuous SphereCast para garantir registro de acerto 100% confiável mesmo em alta velocidade
            RaycastHit[] hits = Physics.SphereCastAll(prevPos, 0.22f, delta.normalized, dist);
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                if (h.collider != null && !IsIgnoredCollider(h.collider.gameObject.name))
                {
                    HandleImpact(h.collider, h.point, delta.normalized);
                    return;
                }
            }
        }

        prevPos = curPos;
    }

    private bool IsIgnoredCollider(string n)
    {
        return n.Contains("Main Camera") || n.Contains("XROrigin") || n.Contains("Controller") || 
               n.Contains("Mao") || n.Contains("Gun") || n.Contains("Arma") || n.Contains("Tactical_") ||
               n.Contains("Receptor") || n.Contains("Guarda") || n.Contains("Mira") || n.Contains("Cano") || n.Contains("Trilho") ||
               n.Contains("Projetil") || n.Contains("Bullet");
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (hasImpacted) return;

        Vector3 hitPoint = collision.contacts.Length > 0 ? collision.contacts[0].point : transform.position;
        Vector3 hitDir = collision.relativeVelocity.normalized;
        if (hitDir.sqrMagnitude < 0.01f) hitDir = transform.forward;

        HandleImpact(collision.collider, hitPoint, hitDir);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasImpacted) return;
        HandleImpact(other, transform.position, transform.forward);
    }

    public void HandleImpact(Collider col, Vector3 hitPoint, Vector3 hitDirection)
    {
        if (hasImpacted || col == null) return;
        if (IsIgnoredCollider(col.gameObject.name)) return;

        string n = col.gameObject.name;

        // 1. Soldado Inimigo (TacticalSoldier)
        TacticalSoldier soldier = col.GetComponentInParent<TacticalSoldier>();
        if (soldier == null) soldier = col.GetComponent<TacticalSoldier>();

        // Verificação por proximidade para garantir 100% de registro de acerto
        if (soldier == null)
        {
            Collider[] overlaps = Physics.OverlapSphere(hitPoint, 0.45f);
            foreach (var o in overlaps)
            {
                var s = o.GetComponentInParent<TacticalSoldier>();
                if (s != null && !s.isDead)
                {
                    soldier = s;
                    break;
                }
            }
        }

        string hitDesc = "Terreno de Teste";

        if (soldier != null && !soldier.isDead)
        {
            hasImpacted = true;

            float relY = hitPoint.y - soldier.transform.position.y;
            bool isHead = (relY >= 1.45f) || n.Contains("Cabeca") || n.Contains("Head");
            bool isLeg = (relY < 0.85f) || n.Contains("Perna") || n.Contains("Leg");

            float dmg = isHead ? headshotDamage : (isLeg ? legDamage : baseDamage);
            soldier.TakeDamage(dmg, hitPoint, hitDirection, isHead);

            hitDesc = isHead ? "🎯 HEADSHOT! Eliminação Imediata" : "Acerto no Soldado Inimigo";

            NotifyAnalysis(hitPoint, hitDesc);
            Destroy(gameObject);
            return;
        }

        // 2. Alvo Convencional (Target)
        Target target = col.GetComponentInParent<Target>();
        if (target == null) target = col.GetComponent<Target>();
        if (target != null)
        {
            hasImpacted = true;
            target.RegisterHit(hitPoint, launchSpeed, launchAngle, launchPosition, launchTime, peakY);
            Destroy(gameObject);
            return;
        }

        // 3. Impacto contra o cenário (Barricadas, Paredes, Chão)
        hasImpacted = true;
        NotifyAnalysis(hitPoint, "Impacto no Solo / Trincheira");
        SpawnDustImpact(hitPoint, hitDirection);
        Destroy(gameObject, 0.05f);
    }

    private void NotifyAnalysis(Vector3 hitPoint, string hitDesc)
    {
        if (TacticalVisorHUD.Instance != null)
        {
            float tObs = Mathf.Max(0.05f, Time.time - launchTime);
            float hObs = Mathf.Max(0f, peakY - launchPosition.y);
            Vector3 planar = new Vector3(hitPoint.x - launchPosition.x, 0f, hitPoint.z - launchPosition.z);
            float rObs = planar.magnitude;

            TacticalVisorHUD.Instance.ShowShotAnalysis(launchSpeed, launchAngle, tObs, hObs, rObs, hitDesc);
        }
    }

    private void SpawnDustImpact(Vector3 point, Vector3 normal)
    {
        GameObject dust = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dust.name = "Poeira_Impacto";
        dust.transform.position = point;
        dust.transform.localScale = Vector3.one * 0.12f;
        Destroy(dust.GetComponent<Collider>());

        var mr = dust.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            Material mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            mat.color = new Color(0.7f, 0.65f, 0.55f, 0.75f);
            mr.sharedMaterial = mat;
        }

        Destroy(dust, 0.35f);
    }
}
