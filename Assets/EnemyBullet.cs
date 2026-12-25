using UnityEngine;

public class EnemyBullet : MonoBehaviour
{
    public float damage = 15f;
    public float speed = 35f;
    public float lifetime = 3.5f;

    private Vector3 targetPos;
    private Vector3 moveDir;
    private bool hasImpacted = false;

    public void Initialize(Vector3 target)
    {
        targetPos = target;
        moveDir = (targetPos - transform.position).normalized;
        transform.rotation = Quaternion.LookRotation(moveDir);
        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        if (hasImpacted) return;

        float step = speed * Time.deltaTime;
        Vector3 curPos = transform.position;
        Vector3 nextPos = curPos + moveDir * step;

        // 1. Raycast de varredura física: detecta se no trajeto há barricadas, sacos de areia ou caixas
        if (Physics.Raycast(curPos, moveDir, out RaycastHit hit, step))
        {
            if (hit.collider != null)
            {
                // Ignora colisões com os próprios soldados inimigos
                if (hit.collider.GetComponentInParent<TacticalSoldier>() != null)
                {
                    transform.position = nextPos;
                    return;
                }

                // Barricada, sacos de areia, trincheira ou caixa bloqueou a bala!
                string n = hit.collider.gameObject.name;
                bool isCover = n.Contains("Barreira") || n.Contains("Sacos") || n.Contains("Trincheira") || 
                               n.Contains("Caixa") || n.Contains("Barril") || n.Contains("Ourico") || 
                               n.Contains("Solo") || n.Contains("Muralha") || n.Contains("Estrutura");

                if (isCover)
                {
                    hasImpacted = true;
                    SpawnCoverImpactFX(hit.point, hit.normal);
                    Destroy(gameObject);
                    return;
                }

                // Atingiu o jogador diretamente
                var pHealth = hit.collider.GetComponentInParent<PlayerHealth>();
                if (pHealth != null || n.Contains("Main Camera") || n.Contains("XROrigin"))
                {
                    hasImpacted = true;
                    if (PlayerHealth.Instance != null)
                    {
                        PlayerHealth.Instance.TakeDamage(damage, hit.point);
                    }
                    Destroy(gameObject);
                    return;
                }
            }
        }

        // 2. Proximidade com o jogador (apenas se linha de visão estiver 100% desobstruída)
        if (Camera.main != null)
        {
            float distToPlayer = Vector3.Distance(nextPos, Camera.main.transform.position);
            if (distToPlayer < 0.75f)
            {
                // Verifica se há obstáculo/sacos de areia entre a bala e a cabeça do jogador
                if (Physics.Linecast(curPos, Camera.main.transform.position, out RaycastHit coverHit))
                {
                    string cn = coverHit.collider.name;
                    if (cn.Contains("Barreira") || cn.Contains("Sacos") || cn.Contains("Trincheira") || cn.Contains("Caixa"))
                    {
                        // O saco de areia/barreira protegeu o jogador! Bala ricocheteia na barreira!
                        hasImpacted = true;
                        SpawnCoverImpactFX(coverHit.point, coverHit.normal);
                        Destroy(gameObject);
                        return;
                    }
                }

                // Jogador estava exposto sem cobertura
                hasImpacted = true;
                if (PlayerHealth.Instance != null)
                {
                    PlayerHealth.Instance.TakeDamage(damage, nextPos);
                }
                Destroy(gameObject);
                return;
            }
        }

        transform.position = nextPos;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (hasImpacted) return;
        if (collision.gameObject.GetComponentInParent<TacticalSoldier>() != null) return;

        hasImpacted = true;
        Vector3 pt = collision.contacts.Length > 0 ? collision.contacts[0].point : transform.position;
        Vector3 norm = collision.contacts.Length > 0 ? collision.contacts[0].normal : Vector3.up;

        var playerHp = collision.gameObject.GetComponentInParent<PlayerHealth>();
        if (playerHp != null)
        {
            playerHp.TakeDamage(damage, pt);
        }
        else
        {
            SpawnCoverImpactFX(pt, norm);
        }

        Destroy(gameObject);
    }

    private void SpawnCoverImpactFX(Vector3 point, Vector3 normal)
    {
        GameObject spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        spark.name = "Faisca_Impacto_Barreira";
        spark.transform.position = point;
        spark.transform.localScale = Vector3.one * 0.14f;
        Destroy(spark.GetComponent<Collider>());

        var mr = spark.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            Material mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            mat.color = new Color(1.0f, 0.75f, 0.2f, 1f); // Faísca amarela brilhante
            mr.sharedMaterial = mat;
        }

        Destroy(spark, 0.18f);
    }
}
