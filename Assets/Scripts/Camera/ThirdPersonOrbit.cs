using UnityEngine;

public class ThirdPersonOrbit : MonoBehaviour
{
    [Header("Configuración de Cámara")]
    public float distance = 4f;
    public float heightOffset = 1.8f; // Ajustado para que se vea por encima del hombro
    public float mouseSensitivity = 100f;

    [Header("Colisión de Cámara")]
    public LayerMask collisionMask;   // Capas con las que chocará (Paredes, Terreno, etc.)
    public float cameraRadius = 0.3f; // Grosor de la esfera de colisión
    public float minDistance = 0.5f;  // Distancia mínima a la que puede acercarse al jugador

    [Header("Referencias")]
    public Transform playerBody;

    private float xRotation = 0f;
    private float yRotation = 0f;
    private float currentDistance; // Distancia dinámica (cambia si choca con una pared)

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        currentDistance = distance; // Inicializar la distancia
    }

    void LateUpdate()
    {
        if (playerBody == null) return;

        // 1. Input del mouse
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

        // 2. Rotación del jugador (horizontal)
        yRotation += mouseX;
        playerBody.rotation = Quaternion.Euler(0f, yRotation, 0f);

        // 3. Rotación de la cámara (vertical)
        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -20f, 60f);

        // 4. Calcular el punto pivote (donde debería mirar la cámara)
        Vector3 pivotPosition = playerBody.position + (Vector3.up * heightOffset);
        Quaternion rotation = Quaternion.Euler(xRotation, yRotation, 0f);
        Vector3 direction = rotation * Vector3.forward;

        // 5. Lógica de Colisión (SphereCast)
        // Calculamos la dirección deseada hacia atrás
        Vector3 targetDirection = -direction;
        float desiredDistance = distance;

        // Lanzamos una esfera desde el pivote hacia atrás para ver si choca con algo
        if (Physics.SphereCast(pivotPosition, cameraRadius, targetDirection, out RaycastHit hit, distance, collisionMask))
        {
            // Si choca, la distancia deseada se reduce a la distancia del choque
            desiredDistance = Mathf.Clamp(hit.distance, minDistance, distance);
        }

        // Suavizamos la distancia para que no haya tirones bruscos al chocar
        currentDistance = Mathf.Lerp(currentDistance, desiredDistance, 15f * Time.deltaTime);

        // 6. Calcular la posición final
        Vector3 targetPosition = pivotPosition - (direction * currentDistance);

        // 7. Mover la cámara
        transform.position = Vector3.Lerp(transform.position, targetPosition, 20f * Time.deltaTime);

        // 8. Hacer que la cámara mire al pivote
        transform.LookAt(pivotPosition);
    }
}