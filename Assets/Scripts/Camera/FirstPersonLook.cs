using UnityEngine;

public class FirstPersonLook : MonoBehaviour
{
    public Transform playerBody; // Arrastra aquí el objeto "Player"
    public float mouseSensitivity = 100f;

    private float xRotation = 0f;

    void Start()
    {
        // Bloquea el cursor al centro de la pantalla
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        // Leer el movimiento del mouse
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

        // Rotación vertical (Arriba/Abajo) - Solo la cámara
        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f); // Limita para no romper el cuello
        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

        // Rotación horizontal (Izquierda/Derecha) - Todo el cuerpo del jugador
        playerBody.Rotate(Vector3.up * mouseX);
    }
}