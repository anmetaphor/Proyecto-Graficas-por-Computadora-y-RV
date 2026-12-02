using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

[DisallowMultipleComponent]
public class Puerta : MonoBehaviour, IInteractuable
{
    [Tooltip("Hojas que giran. Su pivote debe estar en la bisagra (así vienen del FBX).")]
    public Transform[] hojas;
    [Range(60f, 120f)] public float anguloMaximo = 95f;
    [Range(0f, 120f)] public float aperturaInicial;
    [Tooltip("La apertura inicial gira alejándose de este punto (el centro del hospital).")]
    public Vector3 referenciaApertura = Vector3.zero;
    public float velocidadNormal = 150f;
    public float velocidadPortazo = 480f;

    [Header("Cerradura")]
    public bool cerradaConLlave;
    public string llaveNecesaria = "";
    public bool consumirLlave;
    public GameObject[] ocultarAlDesbloquear;

    [Header("Monstruo")]
    public bool monstruoPuedeAbrir = true;
    public float distanciaMonstruo = 2.4f;

    [Header("Ruido para la IA (radio en metros)")]
    public float ruidoAbrir = 5f;
    public float ruidoPortazo = 13f;
    public float ruidoAgachado = 1.5f;

    [Header("Sonidos")]
    public AudioSource fuente;
    public AudioClip[] sonidosAbrir;
    public AudioClip[] sonidosCerrar;
    public AudioClip[] sonidosPortazo;
    public AudioClip sonidoBloqueada;
    public AudioClip sonidoDesbloquear;

    public UnityEvent alAbrir;
    public UnityEvent alCerrar;
    public UnityEvent alDesbloquear;

    Quaternion[] rotCerrada;
    Vector3[] dirPestillo;
    float[] signos;
    NavMeshObstacle[] obstaculos;
    float angulo, objetivo, velocidad;
    float proximaRevision;
    Coroutine sacudida;

    public bool Abierta => objetivo > 1f;
    public bool EnMovimiento => !Mathf.Approximately(angulo, objetivo);
    public float Angulo => angulo;

    public string TextoInteraccion
    {
        get
        {
            if (cerradaConLlave)
                return InventarioJugador.Tiene(llaveNecesaria) ? "Usar llave" : "Cerrada";
            return Abierta ? "Cerrar" : "Abrir";
        }
    }

    void Awake()
    {
        if (hojas == null || hojas.Length == 0) BuscarHojas();
        int n = hojas.Length;
        rotCerrada = new Quaternion[n];
        dirPestillo = new Vector3[n];
        signos = new float[n];
        obstaculos = new NavMeshObstacle[n];
        for (int i = 0; i < n; i++)
        {
            var h = hojas[i];
            rotCerrada[i] = h.rotation;
            dirPestillo[i] = DireccionPestillo(h);
            signos[i] = 1f;
            var col = h.GetComponent<BoxCollider>();
            if (!col) continue;
            var obs = h.GetComponent<NavMeshObstacle>();
            if (!obs) obs = h.gameObject.AddComponent<NavMeshObstacle>();
            obs.shape = NavMeshObstacleShape.Box;
            obs.center = col.center;
            obs.size = col.size;
            obs.carving = true;
            obs.enabled = false;
            obstaculos[i] = obs;
        }
        if (!fuente)
        {
            fuente = gameObject.AddComponent<AudioSource>();
            fuente.spatialBlend = 1f;
            fuente.rolloffMode = AudioRolloffMode.Linear;
            fuente.minDistance = 1.5f;
            fuente.maxDistance = 25f;
            fuente.playOnAwake = false;
        }
    }

    void Start()
    {
        if (aperturaInicial > 0.5f && !cerradaConLlave)
        {
            ElegirLado(referenciaApertura);
            angulo = objetivo = Mathf.Min(aperturaInicial, anguloMaximo);
            Aplicar();
        }
        ActualizarObstaculos();
    }

    void Update()
    {
        if (EnMovimiento)
        {
            angulo = Mathf.MoveTowards(angulo, objetivo, velocidad * Time.deltaTime);
            Aplicar();
            if (!EnMovimiento && objetivo < 1f)
            {
                Reproducir(sonidosCerrar);
                alCerrar.Invoke();
            }
            if (!EnMovimiento) ActualizarObstaculos();
        }
        if (monstruoPuedeAbrir && !cerradaConLlave && !Abierta && Time.time >= proximaRevision)
        {
            proximaRevision = Time.time + 0.15f;
            RevisarMonstruo();
        }
    }

    public void Interactuar(InteraccionJugador jugador)
    {
        if (cerradaConLlave)
        {
            if (InventarioJugador.Tiene(llaveNecesaria))
            {
                if (consumirLlave) InventarioJugador.Quitar(llaveNecesaria);
                Desbloquear();
                if (jugador) jugador.Avisar("Usaste la llave");
            }
            else
            {
                Reproducir(sonidoBloqueada);
                if (sacudida != null) StopCoroutine(sacudida);
                sacudida = StartCoroutine(Sacudir());
                if (jugador) jugador.Avisar("Está cerrada con llave");
                ObjetivoMonstruo.HacerRuido(transform.position + Vector3.up, ruidoAbrir * 0.6f, true);
            }
            return;
        }
        if (Abierta)
        {
            Cerrar(true);
            return;
        }
        var obj = ObjetivoMonstruo.Principal;
        bool corriendo = obj && obj.Velocidad.magnitude > obj.velocidadParaCorrer;
        Abrir(jugador ? jugador.transform.position : transform.position - transform.forward, corriendo, true);
    }

    public void Abrir(Vector3 desde, bool portazo = false, bool delJugador = true, bool hacerRuido = true)
    {
        if (cerradaConLlave) return;
        if (angulo < 1f) ElegirLado(desde);
        objetivo = anguloMaximo;
        velocidad = portazo ? velocidadPortazo : velocidadNormal;
        ActualizarObstaculos();
        Reproducir(portazo ? sonidosPortazo : sonidosAbrir);
        if (hacerRuido)
        {
            float radio = portazo ? ruidoPortazo : ruidoAbrir;
            var obj = ObjetivoMonstruo.Principal;
            if (delJugador && !portazo && obj && obj.agachado) radio = ruidoAgachado;
            ObjetivoMonstruo.HacerRuido(transform.position + Vector3.up, radio, delJugador);
        }
        alAbrir.Invoke();
    }

    public void Cerrar(bool delJugador = true)
    {
        if (objetivo < 1f) return;
        objetivo = 0f;
        velocidad = velocidadNormal;
        var obj = ObjetivoMonstruo.Principal;
        float radio = delJugador && obj && obj.agachado ? ruidoAgachado : ruidoAbrir;
        ObjetivoMonstruo.HacerRuido(transform.position + Vector3.up, radio, delJugador);
    }

    public void Desbloquear()
    {
        if (!cerradaConLlave) return;
        cerradaConLlave = false;
        if (ocultarAlDesbloquear != null)
            foreach (var go in ocultarAlDesbloquear)
                if (go) go.SetActive(false);
        Reproducir(sonidoDesbloquear);
        ActualizarObstaculos();
        alDesbloquear.Invoke();
    }

    void RevisarMonstruo()
    {
        var lista = MonstruoIA.Todos;
        for (int i = 0; i < lista.Count; i++)
        {
            var m = lista[i];
            if (!m || !m.isActiveAndEnabled) continue;
            Vector3 d = m.transform.position - transform.position;
            if (Mathf.Abs(d.y) > 2.5f) continue;
            d.y = 0f;
            if (d.sqrMagnitude > distanciaMonstruo * distanciaMonstruo) continue;
            bool persigue = m.EstadoActual == MonstruoIA.Estado.Perseguir;
            // sin ruido para la IA: el monstruo no debe "investigar" su propio portazo
            Abrir(m.transform.position, persigue, false, false);
            return;
        }
    }

    void ElegirLado(Vector3 alejarDe)
    {
        alejarDe.y = 0f;
        for (int i = 0; i < hojas.Length; i++)
        {
            Vector3 h = hojas[i].position;
            h.y = 0f;
            Vector3 a = h + Quaternion.AngleAxis(60f, Vector3.up) * dirPestillo[i];
            Vector3 b = h + Quaternion.AngleAxis(-60f, Vector3.up) * dirPestillo[i];
            signos[i] = (a - alejarDe).sqrMagnitude >= (b - alejarDe).sqrMagnitude ? 1f : -1f;
        }
    }

    void Aplicar(float extra = 0f)
    {
        for (int i = 0; i < hojas.Length; i++)
            hojas[i].rotation = Quaternion.AngleAxis((angulo + extra) * signos[i], Vector3.up) * rotCerrada[i];
    }

    IEnumerator Sacudir()
    {
        for (float t = 0f; t < 0.35f; t += Time.deltaTime)
        {
            Aplicar(Mathf.Sin(t * 70f) * 1.4f * (1f - t / 0.35f));
            yield return null;
        }
        Aplicar();
        sacudida = null;
    }

    void ActualizarObstaculos()
    {
        bool bloquear = angulo < 1f && objetivo < 1f && (cerradaConLlave || !monstruoPuedeAbrir);
        foreach (var o in obstaculos)
            if (o) o.enabled = bloquear;
    }

    void Reproducir(AudioClip[] clips)
    {
        if (clips != null && clips.Length > 0) Reproducir(clips[Random.Range(0, clips.Length)]);
    }

    void Reproducir(AudioClip clip)
    {
        if (!clip || !fuente) return;
        fuente.pitch = Random.Range(0.93f, 1.07f);
        fuente.PlayOneShot(clip);
    }

    void BuscarHojas()
    {
        var lista = new List<Transform>();
        foreach (Transform t in transform)
            if (t.name.Contains("_Hoja_")) lista.Add(t);
        hojas = lista.ToArray();
    }

    static Vector3 DireccionPestillo(Transform h)
    {
        var r = h.GetComponent<Renderer>();
        Vector3 d = (r ? r.bounds.center : h.position + h.right * 0.5f) - h.position;
        d.y = 0f;
        return d.sqrMagnitude > 1e-4f ? d : h.right * 0.5f;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.8f);
        var lista = hojas;
        if (lista == null || lista.Length == 0)
        {
            var tmp = new List<Transform>();
            foreach (Transform t in transform)
                if (t.name.Contains("_Hoja_")) tmp.Add(t);
            lista = tmp.ToArray();
        }
        foreach (var h in lista)
        {
            if (!h) continue;
            Vector3 d = DireccionPestillo(h) * 2f;
            Gizmos.DrawLine(h.position, h.position + Quaternion.AngleAxis(anguloMaximo, Vector3.up) * d);
            Gizmos.DrawLine(h.position, h.position + Quaternion.AngleAxis(-anguloMaximo, Vector3.up) * d);
        }
    }
}
