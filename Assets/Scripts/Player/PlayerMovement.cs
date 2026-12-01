using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movimiento (Terror)")]
    public float walkSpeed = 2.5f;
    public float runSpeed = 5.5f;
    private float currentSpeed;

    [Header("Salto y Gravedad")]
    public float jumpHeight = 0.5f;
    public float gravity = -9.81f;
    private Vector3 velocity;

    [Header("Resistencia (Stamina)")]
    public float maxStamina = 100f;
    public float staminaDrainRate = 15f;
    public float staminaRegenRate = 10f;
    public Slider staminaBar;
    private float currentStamina;
    private bool isExhausted = false;

    private CharacterController controller;

    // CORREGIDO: Ahora es público para asignarlo desde el Inspector
    public Animator animator;

    void Start()
    {
        controller = GetComponent<CharacterController>();

        // CORREGIDO: Comentamos esta línea para que no sobrescriba lo que asignes en el Inspector
        // animator = GetComponent<Animator>();

        currentStamina = maxStamina;

        if (staminaBar != null)
        {
            staminaBar.maxValue = maxStamina;
            staminaBar.value = currentStamina;
        }
    }

    void Update()
    {
        // --- 1. Lógica de Suelo ---
        bool isGrounded = controller.isGrounded;
        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }

        // --- 2. Input de Movimiento ---
        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");

        // --- 3. Lógica de Resistencia y Correr ---
        bool wantsToRun = Input.GetKey(KeyCode.LeftShift);

        if (wantsToRun && currentStamina > 0 && !isExhausted && (h != 0 || v != 0))
        {
            currentSpeed = runSpeed;
            currentStamina -= staminaDrainRate * Time.deltaTime;

            if (currentStamina <= 0)
            {
                currentStamina = 0;
                isExhausted = true;
            }
        }
        else
        {
            currentSpeed = walkSpeed;
            if (currentStamina < maxStamina)
            {
                currentStamina += staminaRegenRate * Time.deltaTime;
            }

            if (isExhausted && currentStamina > 20f)
            {
                isExhausted = false;
            }
        }

        // Actualizar la UI
        if (staminaBar != null)
        {
            staminaBar.value = currentStamina;
        }

        // --- 4. Mover Horizontalmente ---
        Vector3 move = transform.right * h + transform.forward * v;
        controller.Move(move * currentSpeed * Time.deltaTime);

        // --- 5. Saltar ---
        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        // --- 6. Gravedad ---
        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);

        // --- 7. Actualizar Animaciones ---
        if (animator != null)
        {
            float speedMagnitude = new Vector2(h, v).magnitude;
            animator.SetFloat("Speed", speedMagnitude * (currentSpeed == runSpeed ? 1.5f : 1f));
        }
    }
}