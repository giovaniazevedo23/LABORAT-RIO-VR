using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class AirResistance : MonoBehaviour
{
    [Header("Configuração Aerodinâmica")]
    [Tooltip("Ativa ou desativa a resistência do ar (comparativo Vácuo vs Atmosfera Real)")]
    public bool enableAirResistance = true;

    [Tooltip("Coeficiente de arrasto (Cd): ~0.47 para esfera, ~0.295 para projétil cônico")]
    [Range(0.1f, 1.0f)]
    public float dragCoefficient = 0.45f;

    [Tooltip("Densidade do ar em kg/m³ (ao nível do mar = 1.225)")]
    public float airDensity = 1.225f;

    [Tooltip("Área da seção transversal do projétil em m²")]
    public float crossSectionArea = 0.04f;

    [Tooltip("Massa do projétil em kg")]
    public float mass = 0.5f;

    private Rigidbody rb;
    private Vector3 initialPos;
    private float launchSpeed;
    private float spawnTime;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.mass = mass;
        initialPos = transform.position;
        spawnTime = Time.time;
    }

    private void Start()
    {
        launchSpeed = rb.linearVelocity.magnitude;
    }

    private void FixedUpdate()
    {
        if (!enableAirResistance || rb == null) return;

        Vector3 velocity = rb.linearVelocity;
        float speed = velocity.magnitude;

        if (speed > 0.05f)
        {
            // Força de arrasto quadrática aerodinâmica:
            // F_drag = 0.5 * rho * Cd * A * v^2 na direção oposta ao movimento
            float dragMagnitude = 0.5f * airDensity * dragCoefficient * crossSectionArea * speed * speed;
            Vector3 dragForce = -velocity.normalized * dragMagnitude;

            rb.AddForce(dragForce, ForceMode.Force);
        }
    }

    /// <summary>
    /// Retorna a velocidade atual e perda percentual de energia cinética devido ao arrasto do ar
    /// </summary>
    public float GetKineticEnergyLossPercentage()
    {
        if (launchSpeed < 0.01f || rb == null) return 0f;
        float currentSpeed = rb.linearVelocity.magnitude;
        float e0 = 0.5f * mass * launchSpeed * launchSpeed;
        float ef = 0.5f * mass * currentSpeed * currentSpeed;
        return Mathf.Clamp01((e0 - ef) / e0) * 100f;
    }
}
