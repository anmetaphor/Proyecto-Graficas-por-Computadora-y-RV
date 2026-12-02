using UnityEngine;
using UnityEngine.Rendering;

public class CameraManager : MonoBehaviour
{
    [Header("Referencias de Cámaras")]
    public GameObject firstPersonCamera;
    public GameObject thirdPersonCamera;

    [Header("Scripts de Control (Mouse)")]
    public FirstPersonLook fpLookScript;
    [Tooltip("El script que gira la cámara de 3ra persona (ThirdPersonOrbit u otro). Acepta cualquier script.")]
    public Behaviour tpOrbitScript;

    [Header("Efecto de Visión Limitada (Túnel)")]
    public GameObject tunnelCanvas; // Arrastra aquí tu Canvas de la viñeta
    public GameObject playerModel;  // (Opcional) Arrastra tu ModeloBase aquí
    [Tooltip("En 1ra persona el modelo se vuelve invisible pero sigue proyectando su sombra y animándose (en vez de desactivarlo).")]
    public bool shadowOnlyInFirstPerson = true;

    [Header("Configuración")]
    public KeyCode switchKey = KeyCode.C;
    private bool isFirstPerson = true;
    private Renderer[] modelRenderers;

    public bool IsFirstPerson => isFirstPerson;

    void OnEnable()
    {
        ObjetivoMonstruo.AlCambiarCaptura += OnCaptured;
    }

    void OnDisable()
    {
        ObjetivoMonstruo.AlCambiarCaptura -= OnCaptured;
    }

    void Start()
    {
        // Forzamos el estado inicial al empezar el juego
        SetCameraMode(true);
    }

    void Update()
    {
        var target = ObjetivoMonstruo.Principal;
        if (target != null && target.Atrapado) return;

        if (Input.GetKeyDown(switchKey))
            SetCameraMode(!isFirstPerson);
    }

    // La animación de "Atrapar" del monstruo está hecha para la cámara de 1ra persona.
    void OnCaptured(bool captured)
    {
        if (captured && !isFirstPerson) SetCameraMode(true);
    }

    public void SetCameraMode(bool firstPersonActive)
    {
        isFirstPerson = firstPersonActive;

        if (firstPersonCamera != null) firstPersonCamera.SetActive(firstPersonActive);
        if (thirdPersonCamera != null) thirdPersonCamera.SetActive(!firstPersonActive);

        if (fpLookScript != null) fpLookScript.enabled = firstPersonActive;
        if (tpOrbitScript != null) tpOrbitScript.enabled = !firstPersonActive;

        if (tunnelCanvas != null) tunnelCanvas.SetActive(firstPersonActive);

        if (playerModel != null)
        {
            if (shadowOnlyInFirstPerson)
            {
                playerModel.SetActive(true);
                if (modelRenderers == null) modelRenderers = playerModel.GetComponentsInChildren<Renderer>(true);
                foreach (var r in modelRenderers)
                    if (r != null) r.shadowCastingMode = firstPersonActive ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            }
            else
            {
                playerModel.SetActive(!firstPersonActive);
            }
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
