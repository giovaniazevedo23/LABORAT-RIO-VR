using UnityEngine;
using UnityEngine.InputSystem;

public class PCAimController : MonoBehaviour
{
    public static PCAimController Instance { get; private set; }

    [Header("Sensibilidade e Limites")]
    public float mouseSensitivity = 0.18f;
    public float keyTurnSpeed = 55f;
    public bool enableMouseLookOnRightClick = true;
    public bool autoLookActive = false;

    [Header("Ângulos Atuais")]
    public float yaw = 0f;
    public float pitch = 0f;

    [Header("Referências")]
    public Transform weaponTransform;
    public Camera mainCam;
    private ProjectileLauncher launcher;

    private Texture2D reticleTexture;

    private void Awake()
    {
        enabled = false;
        Destroy(this);
    }

    private void Start()
    {
        if (mainCam == null) mainCam = Camera.main;
        if (weaponTransform == null)
        {
            var arma = GameObject.Find("arma3d");
            if (arma != null) weaponTransform = arma.transform;
        }

        // Posição inicial voltada para o campo de batalha
        yaw = 0f;
        pitch = 5f; // ligeiramente inclinada para o horizonte
    }

    private void Update()
    {
        if (!Application.isPlaying) return;

        // Se o MobileVRRig estiver ativo, ele gerencia a visão estereoscópica, giroscópio e arma
        if (MobileVRRig.Instance != null && MobileVRRig.Instance.enabled)
        {
            return;
        }

        bool hasMouse = Mouse.current != null;
        bool hasKeyboard = Keyboard.current != null;

        // 1. Controle por Mouse (ao segurar Botão Direito ou clique duplo para alternar)
        if (hasMouse)
        {
            if (Mouse.current.rightButton.isPressed)
            {
                Vector2 mouseDelta = Mouse.current.delta.ReadValue();
                yaw += mouseDelta.x * mouseSensitivity;
                float angleChange = mouseDelta.y * mouseSensitivity;
                if (launcher != null && Mathf.Abs(angleChange) > 0.01f)
                {
                    float newA = Mathf.Clamp(launcher.launchAngle + angleChange, 0f, 85f);
                    launcher.SetAngle(newA);
                }
            }
        }

        // 2. Controle por Teclado (Q/E ou A/D para girar horizontalmente, W/S para inclinar)
        if (hasKeyboard)
        {
            if (Keyboard.current.qKey.isPressed) yaw -= keyTurnSpeed * Time.deltaTime;
            if (Keyboard.current.eKey.isPressed) yaw += keyTurnSpeed * Time.deltaTime;

            // Se segurar Shift + A/D gira a arma
            if (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed)
            {
                if (Keyboard.current.aKey.isPressed) yaw -= keyTurnSpeed * Time.deltaTime;
                if (Keyboard.current.dKey.isPressed) yaw += keyTurnSpeed * Time.deltaTime;
            }

            // Teclas 1, 2, 3, 4: Troca Rápida de Armamento
            if (Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame)
                TacticalArmoryManager.Instance?.EquipWeapon(WeaponType.RifleM4);
            else if (Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.numpad2Key.wasPressedThisFrame)
                TacticalArmoryManager.Instance?.EquipWeapon(WeaponType.Pistol9mm);
            else if (Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.numpad3Key.wasPressedThisFrame)
                TacticalArmoryManager.Instance?.EquipWeapon(WeaponType.Shotgun12);
            else if (Keyboard.current.digit4Key.wasPressedThisFrame || Keyboard.current.numpad4Key.wasPressedThisFrame)
                TacticalArmoryManager.Instance?.EquipWeapon(WeaponType.GrenadeFrag);

            // Ajuste rápido de Ângulo e Velocidade via Setas do Teclado
            if (Keyboard.current.upArrowKey.wasPressedThisFrame)
                TacticalVisorHUD.Instance?.AdjustVelocity(5f);
            if (Keyboard.current.downArrowKey.wasPressedThisFrame)
                TacticalVisorHUD.Instance?.AdjustVelocity(-5f);
            if (Keyboard.current.rightArrowKey.wasPressedThisFrame)
                TacticalVisorHUD.Instance?.AdjustAngle(5f);
            if (Keyboard.current.leftArrowKey.wasPressedThisFrame)
                TacticalVisorHUD.Instance?.AdjustAngle(-5f);

            // Disparo com Barra de Espaço
            if (Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                if (launcher != null) launcher.Launch();
            }
        }

        // Disparo com Clique Esquerdo do Mouse
        if (hasMouse && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (launcher != null) launcher.Launch();
        }

        // Limita os ângulos horizontais da trincheira
        yaw = Mathf.Clamp(yaw, -80f, 80f);

        // Aplica rotação ao pivô da arma rigorosamente sincronizada com o ângulo balístico da física
        float currentAngle = launcher != null ? launcher.launchAngle : 45f;
        Quaternion aimRotation = Quaternion.Euler(-currentAngle, yaw, 0f);

        if (weaponTransform != null)
        {
            weaponTransform.rotation = aimRotation;
        }

        if (mainCam != null)
        {
            mainCam.transform.localRotation = Quaternion.Euler(-currentAngle * 0.45f, yaw * 0.70f, 0f);
        }
    }

    private void CreateReticleTexture()
    {
        reticleTexture = new Texture2D(12, 12, TextureFormat.RGBA32, false);
        Color dotColor = new Color(1.0f, 0.15f, 0.15f, 0.95f);
        Color clear = new Color(0f, 0f, 0f, 0f);

        for (int x = 0; x < 12; x++)
        {
            for (int y = 0; y < 12; y++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(5.5f, 5.5f));
                reticleTexture.SetPixel(x, y, dist <= 4.5f ? dotColor : clear);
            }
        }
        reticleTexture.Apply();
    }

    private void OnGUI()
    {
        if (!Application.isPlaying) return;

        // Se o MobileVRRig estiver ativo, o retículo é estereoscópico 3D na cena
        if (MobileVRRig.Instance != null && MobileVRRig.Instance.enabled)
        {
            return;
        }

        // Desenha a mira vermelha de precisão no centro da tela para mira no PC
        if (reticleTexture != null)
        {
            float size = 10f;
            float cx = Screen.width * 0.5f - (size * 0.5f);
            float cy = Screen.height * 0.5f - (size * 0.5f);
            GUI.DrawTexture(new Rect(cx, cy, size, size), reticleTexture);
        }
    }
}
