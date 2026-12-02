using UnityEngine;
using UnityEngine.EventSystems;

public class FirstPersonLook : MonoBehaviour
{
    public Transform playerBody;
    [Tooltip("Grados por unidad de movimiento del mouse. Ya NO depende de los FPS (antes 300 equivalía a ~5 jugando a 60 fps).")]
    public float sensitivity = 2.5f;
    public bool invertY = false;
    public float verticalLimit = 85f;

    private float xRotation = 0f;
    private float yRotation = 0f;
    private ObjetivoMonstruo target;

    void OnEnable()
    {
        // Al volver de 3ra persona o de una captura, toma la rotación actual para que no "brinque".
        if (playerBody != null) yRotation = playerBody.eulerAngles.y;
    }

    void Start()
    {
        LockCursor();
        if (playerBody == null) playerBody = transform.parent;
        yRotation = playerBody != null ? playerBody.eulerAngles.y : transform.eulerAngles.y;
        target = GetComponentInParent<ObjetivoMonstruo>();
        if (target == null) target = ObjetivoMonstruo.Principal;
    }

    void LateUpdate()
    {
        // Durante la animación de atrapar, el monstruo controla la cámara.
        if (target != null && target.Atrapado) return;

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            bool sobreUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (Input.GetMouseButtonDown(0) && !sobreUI) LockCursor();
            return;
        }

        // El movimiento del mouse ya es "por cuadro"; multiplicarlo por Time.deltaTime hacía
        // que la cámara girara más lento con más FPS.
        float mouseX = Input.GetAxis("Mouse X") * sensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * sensitivity;

        xRotation += invertY ? mouseY : -mouseY;
        xRotation = Mathf.Clamp(xRotation, -verticalLimit, verticalLimit);
        yRotation += mouseX;

        if (playerBody != null) playerBody.rotation = Quaternion.Euler(0f, yRotation, 0f);
        transform.rotation = Quaternion.Euler(xRotation, yRotation, 0f);
    }

    static void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
