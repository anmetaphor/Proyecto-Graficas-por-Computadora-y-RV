using UnityEngine;

public class CameraManager : MonoBehaviour
{
    [Header("Referencias de Cámaras")]
    public GameObject firstPersonCamera;
    public GameObject thirdPersonCamera;

    [Header("Scripts de Control (Mouse)")]
    public FirstPersonLook fpLookScript;
    public ThirdPersonOrbit tpOrbitScript;

    [Header("Efecto de Visión Limitada (Túnel)")]
    public GameObject tunnelCanvas; // Arrastra aquí tu Canvas de la viñeta
    public GameObject playerModel;  // (Opcional) Arrastra tu ModeloBase aquí

    [Header("Configuración")]
    public KeyCode switchKey = KeyCode.C;
    private bool isFirstPerson = true;

    void Start()
    {
        // Forzamos el estado inicial al empezar el juego
        SetCameraMode(true);
    }

    void Update()
    {
        // Detectar la tecla para cambiar
        if (Input.GetKeyDown(switchKey))
        {
            isFirstPerson = !isFirstPerson;
            SetCameraMode(isFirstPerson);
        }
    }

    void SetCameraMode(bool firstPersonActive)
    {
        // 1. Activar/Desactivar los GameObjects de las cámaras
        firstPersonCamera.SetActive(firstPersonActive);
        thirdPersonCamera.SetActive(!firstPersonActive);

        // 2. Activar/Desactivar los scripts de rotación para que no choquen
        if (fpLookScript != null) fpLookScript.enabled = firstPersonActive;
        if (tpOrbitScript != null) tpOrbitScript.enabled = !firstPersonActive;

        // 3. Activar/Desactivar la Viñeta Oscura (Solo en 1ra persona)
        if (tunnelCanvas != null)
        {
            tunnelCanvas.SetActive(firstPersonActive);
        }

        // 4. Ocultar el modelo del jugador en primera persona (Opcional)
        if (playerModel != null)
        {
            playerModel.SetActive(!firstPersonActive);
        }

        // 5. Asegurar que el cursor esté bloqueado en ambos modos
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}