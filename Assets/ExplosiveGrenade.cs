using UnityEngine;

public class ExplosiveGrenade : MonoBehaviour
{
    [Header("Parâmetros da Granada de Fragmentação")]
    public float explosionRadius = 5.5f;
    public float explosionDamage = 150f;
    public float explosionForce = 750f;
    public float fuseTime = 3.5f;

    private bool hasExploded = false;
    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Start()
    {
        Invoke(nameof(Explode), fuseTime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (hasExploded) return;

        // Se colidir diretamente com um soldado inimigo ou após impactar o solo
        if (collision.gameObject.GetComponentInParent<TacticalSoldier>() != null || collision.relativeVelocity.sqrMagnitude > 35f)
        {
            Explode();
        }
    }

    public void Explode()
    {
        if (hasExploded) return;
        hasExploded = true;
        CancelInvoke(nameof(Explode));

        Vector3 blastPos = transform.position;

        // 1. Efeito Visual de Explosão (Bola de Fogo + Onda de Choque + Fumaça de Guerra)
        SpawnExplosionFX(blastPos);

        // 2. Dano e Impulso em Área (todos os soldados no raio de 5.5m)
        Collider[] hits = Physics.OverlapSphere(blastPos, explosionRadius);
        foreach (var col in hits)
        {
            if (col == null) continue;

            TacticalSoldier soldier = col.GetComponentInParent<TacticalSoldier>();
            if (soldier != null && !soldier.isDead)
            {
                float dist = Vector3.Distance(blastPos, soldier.transform.position);
                float falloff = Mathf.Clamp01(1f - (dist / explosionRadius));
                float dmg = explosionDamage * (0.5f + 0.5f * falloff);

                Vector3 blastDir = (soldier.transform.position - blastPos).normalized;
                if (blastDir.sqrMagnitude < 0.01f) blastDir = Vector3.up;

                soldier.TakeDamage(dmg, col.transform.position, blastDir, false);
            }
        }

        Destroy(gameObject);
    }

    private void SpawnExplosionFX(Vector3 point)
    {
        GameObject fxObj = new GameObject("FX_Explosao_Granada");
        fxObj.transform.position = point;

        // Flash de fogo inicial
        GameObject fireball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        fireball.name = "Fireball";
        fireball.transform.SetParent(fxObj.transform, false);
        fireball.transform.localScale = Vector3.one * 2.8f;
        Destroy(fireball.GetComponent<Collider>());
        var fmr = fireball.GetComponent<MeshRenderer>();
        var fmat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        fmat.color = new Color(1.0f, 0.45f, 0.05f, 0.95f);
        fmr.sharedMaterial = fmat;

        // Partículas de fumaça cinza de artilharia
        ParticleSystem ps = fxObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 1.6f;
        main.startSpeed = 8.5f;
        main.startSize = 1.2f;
        main.startColor = new Color(0.25f, 0.22f, 0.20f, 0.85f);
        main.gravityModifier = -0.1f;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 40) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.5f;

        var renderer = fxObj.GetComponent<ParticleSystemRenderer>();
        renderer.material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        renderer.material.color = new Color(0.3f, 0.28f, 0.25f, 0.8f);

        ps.Play();
        Destroy(fireball, 0.18f);
        Destroy(fxObj, 2.2f);
    }
}
