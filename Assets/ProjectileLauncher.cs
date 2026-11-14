
using UnityEngine;

public class ProjectileLauncher : MonoBehaviour
{
    [Header("Configuração do projétil")]
    public GameObject projectilePrefab;
    public Transform launchPoint;

    [Header("Parâmetros físicos")]
    public float initialVelocity = 12f;
    public float launchAngle = 45f;

    public void SetVelocity(float value)
    {
        initialVelocity = value;
    }

    public void SetAngle(float value)
    {
        launchAngle = value;
    }

    public void Launch()
    {
        if (projectilePrefab == null || launchPoint == null)
        {
            Debug.LogError("Configure o Prefab e o ponto de lançamento!");
            return;
        }

        float angleRadians = launchAngle * Mathf.Deg2Rad;

        float velocityZ = initialVelocity * Mathf.Cos(angleRadians);
        float velocityY = initialVelocity * Mathf.Sin(angleRadians);

        Vector3 initialVelocityVector =
            new Vector3(0f, velocityY, velocityZ);

        GameObject projectile = Instantiate(
            projectilePrefab,
            launchPoint.position,
            Quaternion.identity
        );
        Destroy(projectile, 5f);
        Rigidbody rb = projectile.GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.linearVelocity = initialVelocityVector;
        }

        Debug.Log("Projétil lançado!");
        Debug.Log("Velocidade inicial: " + initialVelocity + " m/s");
        Debug.Log("Ângulo: " + launchAngle + " graus");
    }
}
