using UnityEngine;

public class FlashlightController : MonoBehaviour
{
    [Header("Configuración de la Luz")]
    public Light spotLight;
    public float normalIntensity = 2f;
    public float flickerIntensity = 0.5f;
    public float flickerSpeed = 10f;
    public KeyCode toggleKey = KeyCode.F;

    [Header("Sonido (opcional)")]
    public AudioSource clickSource;
    public AudioClip clickOn;
    public AudioClip clickOff;

    [Header("Terror Psicológico")]
    [Tooltip("Parpadeo manual (para pruebas o para eventos del juego).")]
    public bool isFlickering = false;
    [Tooltip("La linterna parpadea sola cuando el monstruo se acerca.")]
    public bool flickerNearMonster = true;
    public float monsterFlickerDistance = 10f;
    [Tooltip("Más cerca que esto, la linterna se apaga por instantes.")]
    public float monsterBlackoutDistance = 5f;

    private float timer = 0f;
    private float blackoutUntil;
    private float monsterDistance = float.MaxValue;
    private float nextCheck;
    private ObjetivoMonstruo target;

    public bool IsOn => spotLight != null && spotLight.enabled;

    void Start()
    {
        target = GetComponentInParent<ObjetivoMonstruo>();
        if (target == null) target = ObjetivoMonstruo.Principal;
        SyncTarget();
    }

    void Update()
    {
        if (spotLight == null) return;

        bool captured = target != null && target.Atrapado;
        if (!captured && Input.GetKeyDown(toggleKey))
            SetOn(!spotLight.enabled);

        if (flickerNearMonster && Time.time >= nextCheck)
        {
            nextCheck = Time.time + 0.2f;
            monsterDistance = NearestMonsterDistance();
        }

        float closeness = flickerNearMonster ? Mathf.Clamp01(1f - monsterDistance / monsterFlickerDistance) : 0f;
        float strength = Mathf.Max(isFlickering ? 1f : 0f, closeness);

        // Efecto de parpadeo (Flicker) con PerlinNoise: orgánico, no matemático
        float intensity = normalIntensity;
        if (strength > 0f)
        {
            timer += Time.deltaTime * flickerSpeed * (1f + strength);
            float flicker = Mathf.Lerp(flickerIntensity, normalIntensity, Mathf.PerlinNoise(timer, 0f));
            intensity = Mathf.Lerp(normalIntensity, flicker, strength);
        }

        if (Time.time < blackoutUntil)
            intensity = 0f;
        else if (flickerNearMonster && monsterDistance < monsterBlackoutDistance && Random.value < 1.2f * Time.deltaTime)
            blackoutUntil = Time.time + Random.Range(0.08f, 0.35f);

        spotLight.intensity = intensity;
    }

    public void SetOn(bool on)
    {
        if (spotLight == null) return;
        spotLight.enabled = on;
        AudioClip clip = on ? clickOn : clickOff;
        if (clickSource != null && clip != null) clickSource.PlayOneShot(clip);
        SyncTarget();
    }

    // La IA del monstruo te ve más fácil con la linterna encendida.
    void SyncTarget()
    {
        if (target != null && spotLight != null) target.linternaEncendida = spotLight.enabled;
    }

    float NearestMonsterDistance()
    {
        float min = float.MaxValue;
        var list = MonstruoIA.Todos;
        for (int i = 0; i < list.Count; i++)
            if (list[i] != null && list[i].isActiveAndEnabled)
                min = Mathf.Min(min, Vector3.Distance(list[i].transform.position, transform.position));
        return min;
    }
}
