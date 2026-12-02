using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movimiento (Terror)")]
    public float walkSpeed = 2.5f;
    public float runSpeed = 5.5f;
    public float crouchSpeed = 1.2f;
    [Tooltip("Qué tan rápido llega a la velocidad deseada (m/s²). Más alto = más brusco.")]
    public float acceleration = 14f;
    private float currentSpeed;

    [Header("Agacharse")]
    public KeyCode crouchKey = KeyCode.LeftControl;
    [Tooltip("Apagado: hay que mantener la tecla. Encendido: se presiona una vez para agacharse o levantarse.")]
    public bool crouchToggle = false;
    public float crouchHeight = 1.1f;
    [Tooltip("Lo que baja al agacharse (la cámara de 1ra persona). Si está vacío se usa la cámara con FirstPersonLook, solo si es hija directa del jugador.")]
    public Transform cameraHolder;
    public float crouchTransitionSpeed = 10f;

    [Header("Salto y Gravedad")]
    public float jumpHeight = 0.5f;
    public float gravity = -9.81f;
    private Vector3 velocity;

    [Header("Resistencia (Stamina)")]
    public float maxStamina = 100f;
    public float staminaDrainRate = 15f;
    public float staminaRegenRate = 10f;
    [Tooltip("Segundos sin correr antes de que la stamina empiece a recuperarse.")]
    public float staminaRegenDelay = 0.8f;
    [Tooltip("Cuando se agota, no puede volver a correr hasta recuperar esta cantidad.")]
    public float exhaustedRecoverAt = 20f;
    public Slider staminaBar;

    private float currentStamina;
    private bool isExhausted = false;
    private float lastRunTime = -10f;

    [Header("Pasos (opcional, clips cortos de un solo paso)")]
    public AudioSource footstepSource;
    public AudioClip[] walkFootsteps;
    public AudioClip[] runFootsteps;
    public float walkStepInterval = 0.55f;
    public float runStepInterval = 0.32f;
    public float crouchStepInterval = 0.85f;
    [Range(0f, 1f)] public float crouchStepVolume = 0.35f;
    private float stepTimer;

    [Header("Animaciones")]
    public Animator animator;
    [Tooltip("Parámetro bool opcional del Animator para agacharse. Si no existe se ignora.")]
    public string crouchParameter = "IsCrouching";

    private CharacterController controller;
    private ObjetivoMonstruo target;
    private Vector3 horizontalVelocity;
    private bool isCrouching;
    private bool isRunning;
    private float standHeight;
    private Vector3 standCenter;
    private float cameraStandY;
    private bool hasCrouchParam;
    private bool wasGrounded = true;
    private float fallSpeed;

    public float Stamina => currentStamina;
    public bool IsExhausted => isExhausted;
    public bool IsCrouching => isCrouching;
    public bool IsRunning => isRunning;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        target = GetComponent<ObjetivoMonstruo>();
        standHeight = controller.height;
        standCenter = controller.center;

        if (cameraHolder == null)
        {
            var look = GetComponentInChildren<FirstPersonLook>(true);
            if (look != null && look.transform.parent == transform) cameraHolder = look.transform;
        }
        if (cameraHolder != null) cameraStandY = cameraHolder.localPosition.y;

        if (animator != null && animator.runtimeAnimatorController != null)
            foreach (var p in animator.parameters)
                if (p.name == crouchParameter && p.type == AnimatorControllerParameterType.Bool) hasCrouchParam = true;

        currentStamina = maxStamina;
        if (staminaBar != null)
        {
            staminaBar.maxValue = maxStamina;
            staminaBar.value = currentStamina;
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        bool captured = target != null && target.Atrapado;
        bool isGrounded = controller.isGrounded;

        if (isGrounded && velocity.y < 0f)
            velocity.y = -2f;

        // INPUT (ClampMagnitude: en diagonal ya no da 1.41)
        float h = captured ? 0f : Input.GetAxisRaw("Horizontal");
        float v = captured ? 0f : Input.GetAxisRaw("Vertical");
        Vector3 input = Vector3.ClampMagnitude(new Vector3(h, 0f, v), 1f);
        bool moving = input.sqrMagnitude > 0.01f;

        UpdateCrouch(captured, dt);

        // STAMINA
        bool wantsToRun = !captured && Input.GetKey(KeyCode.LeftShift);
        isRunning = wantsToRun && moving && !isCrouching && !isExhausted && currentStamina > 0f;
        UpdateStamina(dt);

        // MOVIMIENTO (un solo Move por cuadro: el isGrounded es más confiable)
        currentSpeed = isCrouching ? crouchSpeed : isRunning ? runSpeed : walkSpeed;
        Vector3 desired = (transform.right * input.x + transform.forward * input.z) * currentSpeed;
        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, desired, acceleration * dt);

        // SALTO
        if (!captured && !isCrouching && isGrounded && Input.GetButtonDown("Jump"))
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);

        // GRAVEDAD
        velocity.y += gravity * dt;
        controller.Move((horizontalVelocity + Vector3.up * velocity.y) * dt);

        UpdateLanding();
        UpdateFootsteps(controller.isGrounded, dt);

        // ANIMACIONES
        if (animator != null)
        {
            animator.SetFloat("Speed", input.magnitude * (isRunning ? 1.5f : 1f));
            if (hasCrouchParam) animator.SetBool(crouchParameter, isCrouching);
        }
    }

    void UpdateStamina(float dt)
    {
        if (isRunning)
        {
            currentStamina -= staminaDrainRate * dt;
            lastRunTime = Time.time;
            if (currentStamina <= 0f)
            {
                currentStamina = 0f;
                isExhausted = true;
                isRunning = false;
            }
        }
        else if (Time.time - lastRunTime >= staminaRegenDelay)
        {
            currentStamina = Mathf.Min(maxStamina, currentStamina + staminaRegenRate * dt);
        }

        if (isExhausted && currentStamina >= exhaustedRecoverAt)
            isExhausted = false;

        if (staminaBar != null)
            staminaBar.value = currentStamina;
    }

    void UpdateCrouch(bool captured, float dt)
    {
        bool wants = isCrouching;
        if (!captured)
        {
            if (crouchToggle)
            {
                if (Input.GetKeyDown(crouchKey)) wants = !isCrouching;
            }
            else wants = Input.GetKey(crouchKey);
        }
        if (!wants && isCrouching && !CanStandUp()) wants = true;
        isCrouching = wants;

        float targetHeight = isCrouching ? crouchHeight : standHeight;
        float newHeight = Mathf.Lerp(controller.height, targetHeight, 1f - Mathf.Exp(-crouchTransitionSpeed * dt));
        if (Mathf.Abs(newHeight - targetHeight) < 0.005f) newHeight = targetHeight;
        controller.height = newHeight;
        controller.center = standCenter - Vector3.up * (standHeight - newHeight) * 0.5f;

        if (cameraHolder != null)
        {
            Vector3 p = cameraHolder.localPosition;
            p.y = cameraStandY - (standHeight - newHeight);
            cameraHolder.localPosition = p;
        }
        if (target != null) target.agachado = isCrouching;
    }

    bool CanStandUp()
    {
        float radius = controller.radius * 0.95f;
        Vector3 top = transform.TransformPoint(controller.center) + Vector3.up * (controller.height * 0.5f - controller.radius);
        float distance = standHeight - controller.height + 0.05f;
        return !Physics.SphereCast(top, radius, Vector3.up, out _, distance, ~0, QueryTriggerInteraction.Ignore);
    }

    void UpdateLanding()
    {
        bool groundedNow = controller.isGrounded;
        if (groundedNow && !wasGrounded && fallSpeed < -4.5f)
        {
            ObjetivoMonstruo.HacerRuido(transform.position, 8f, true);
            PlayStep(1f);
        }
        fallSpeed = groundedNow ? 0f : velocity.y;
        wasGrounded = groundedNow;
    }

    void UpdateFootsteps(bool grounded, float dt)
    {
        float speed = new Vector2(horizontalVelocity.x, horizontalVelocity.z).magnitude;
        if (!grounded || speed < 0.3f)
        {
            stepTimer = 0.12f;
            return;
        }
        stepTimer -= dt;
        if (stepTimer > 0f) return;
        PlayStep(isCrouching ? crouchStepVolume : 1f);
        stepTimer = isCrouching ? crouchStepInterval : isRunning ? runStepInterval : walkStepInterval;
    }

    void PlayStep(float volume)
    {
        if (footstepSource == null) return;
        AudioClip[] set = isRunning && runFootsteps != null && runFootsteps.Length > 0 ? runFootsteps : walkFootsteps;
        if (set == null || set.Length == 0) return;
        AudioClip clip = set[Random.Range(0, set.Length)];
        if (clip == null) return;
        footstepSource.pitch = Random.Range(0.92f, 1.08f);
        footstepSource.PlayOneShot(clip, volume);
    }
}
