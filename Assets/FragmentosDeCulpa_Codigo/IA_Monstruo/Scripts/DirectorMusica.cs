using UnityEngine;

public class DirectorMusica : MonoBehaviour
{
    [Header("Capas de música (en bucle)")]
    public AudioClip suspenso;
    public AudioClip tension;
    public AudioClip persecucion;

    [Header("Ambiente")]
    public AudioClip viento;

    [Range(0f, 1f)] public float volumenMusica = 0.6f;
    [Range(0f, 1f)] public float volumenViento = 0.35f;
    [Tooltip("Qué tan rápido cambia de capa (volumen por segundo).")]
    public float velocidadCambio = 0.6f;
    [Tooltip("Segundos que la música de persecución se queda después de que el monstruo te pierde.")]
    public float colaPersecucion = 3f;

    AudioSource sSuspenso, sTension, sPersecucion, sViento;
    float nivel, ultimoPeligro = -99f;

    void Awake()
    {
        sSuspenso = Crear(suspenso);
        sTension = Crear(tension);
        sPersecucion = Crear(persecucion);
        sViento = Crear(viento);
        if (sViento) sViento.volume = volumenViento;
    }

    AudioSource Crear(AudioClip clip)
    {
        if (!clip) return null;
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = true;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.volume = 0f;
        s.Play();
        return s;
    }

    void Update()
    {
        float meta = 0f;
        bool silencio = false;
        foreach (MonstruoIA m in MonstruoIA.Todos)
        {
            if (!m) continue;
            float n = m.NivelAlerta;
            if (n < 0f) silencio = true;
            meta = Mathf.Max(meta, n);
        }
        if (meta >= 2f) ultimoPeligro = Time.time;
        else if (Time.time - ultimoPeligro < colaPersecucion) meta = 2f;

        nivel = Mathf.MoveTowards(nivel, meta, Time.deltaTime * (meta > nivel ? 3f : 0.7f));
        float vs = silencio ? 0f : Mathf.Clamp01(1f - nivel);
        float vt = silencio ? 0f : Mathf.Clamp01(1f - Mathf.Abs(nivel - 1f));
        float vp = silencio ? 0f : Mathf.Clamp01(nivel - 1f);
        float rapidez = silencio ? 4f : velocidadCambio;

        Fundir(sSuspenso, vs * volumenMusica, rapidez);
        Fundir(sTension, vt * volumenMusica, rapidez);
        Fundir(sPersecucion, vp * volumenMusica, rapidez * 2f);
        Fundir(sViento, silencio ? 0f : volumenViento, rapidez);
    }

    void Fundir(AudioSource s, float volumen, float rapidez)
    {
        if (!s) return;
        s.volume = Mathf.MoveTowards(s.volume, volumen, rapidez * Time.deltaTime);
    }
}
