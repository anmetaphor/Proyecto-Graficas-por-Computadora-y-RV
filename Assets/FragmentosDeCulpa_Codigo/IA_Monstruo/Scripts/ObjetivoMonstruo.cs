using System;
using UnityEngine;

public class ObjetivoMonstruo : MonoBehaviour
{
    public static ObjetivoMonstruo Principal { get; private set; }
    public static event Action<Vector3, float, bool> AlHacerRuido;
    public static event Action<bool> AlCambiarCaptura;

    [Header("Referencias")]
    [Tooltip("La cámara del jugador (sus ojos).")]
    public Transform cabeza;
    [Tooltip("Scripts que se apagan cuando el monstruo lo atrapa: movimiento, cámara, interacción...")]
    public Behaviour[] desactivarAlSerAtrapado;

    [Header("Estado (actualízalo desde tu controlador)")]
    public bool agachado;
    public bool escondido;
    public bool linternaEncendida = true;

    [Header("Ruido que hace al moverse (radio en metros)")]
    public float ruidoAgachado = 1.5f;
    public float ruidoCaminando = 5f;
    public float ruidoCorriendo = 14f;
    public float velocidadParaCorrer = 3f;
    public float intervaloRuido = 0.35f;

    [Header("Latido y respiración (AudioSource 2D, opcionales)")]
    public AudioSource latido;
    public AudioSource respiracionAgitada;
    [Range(0f, 1f)] public float volumenLatido = 0.9f;
    [Range(0f, 1f)] public float volumenRespiracion = 0.7f;

    public Vector3 Velocidad { get; private set; }
    public bool Atrapado { get; private set; }
    public bool Escondido => escondido;
    public float Peligro { get; private set; }

    public float Visibilidad => (agachado ? 0.55f : 1f) * (linternaEncendida ? 1.25f : 0.8f);
    public Vector3 PuntoVista => cabeza ? cabeza.position : transform.position + Vector3.up * (agachado ? 0.9f : 1.6f);
    public Vector3 PuntoPecho => transform.position + Vector3.up * (agachado ? 0.6f : 1.1f);

    Vector3 posAnterior;
    float sigRuido;

    void Awake()
    {
        Principal = this;
        posAnterior = transform.position;
        if (!cabeza && Camera.main && Camera.main.transform.IsChildOf(transform)) cabeza = Camera.main.transform;
    }

    void Start()
    {
        PrepararBucle(latido);
        PrepararBucle(respiracionAgitada);
    }

    void OnDestroy()
    {
        if (Principal == this) Principal = null;
    }

    void Update()
    {
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        Vector3 v = (transform.position - posAnterior) / dt;
        v.y = 0f;
        Velocidad = Vector3.Lerp(Velocidad, v, 1f - Mathf.Exp(-12f * dt));
        posAnterior = transform.position;

        float rapidez = Velocidad.magnitude;
        if (!escondido && rapidez > 0.3f && Time.time >= sigRuido)
        {
            float radio = agachado ? ruidoAgachado : rapidez >= velocidadParaCorrer ? ruidoCorriendo : ruidoCaminando;
            HacerRuido(transform.position, radio, true);
            sigRuido = Time.time + intervaloRuido;
        }

        ActualizarAudio(dt);
    }

    public static void HacerRuido(Vector3 posicion, float radio, bool delJugador = false)
    {
        AlHacerRuido?.Invoke(posicion, radio, delJugador);
    }

    public void Capturar(bool atrapado)
    {
        Atrapado = atrapado;
        if (desactivarAlSerAtrapado != null)
            foreach (Behaviour b in desactivarAlSerAtrapado)
                if (b) b.enabled = !atrapado;
        AlCambiarCaptura?.Invoke(atrapado);
    }

    void ActualizarAudio(float dt)
    {
        float p = 0f;
        foreach (MonstruoIA m in MonstruoIA.Todos)
            if (m) p = Mathf.Max(p, m.Peligro(transform.position));
        Peligro = Mathf.MoveTowards(Peligro, p, dt * 0.8f);

        if (latido)
        {
            latido.volume = volumenLatido * Mathf.InverseLerp(0.15f, 1f, Peligro);
            latido.pitch = Mathf.Lerp(0.85f, 1.5f, Peligro);
        }
        if (respiracionAgitada)
            respiracionAgitada.volume = volumenRespiracion * Mathf.InverseLerp(0.5f, 1f, Peligro);
    }

    static void PrepararBucle(AudioSource s)
    {
        if (!s) return;
        s.loop = true;
        s.spatialBlend = 0f;
        s.volume = 0f;
        if (s.clip && !s.isPlaying) s.Play();
    }
}
