using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.UI;

[RequireComponent(typeof(NavMeshAgent))]
public class MonstruoIA : MonoBehaviour
{
    public enum Estado { Patrullar, Investigar, Alerta, Bajando, Perseguir, Subiendo, Buscar, Atrapando, Inactivo }
    public enum ModoPersecucion { Arana, Correr, CorrerBestia }

    public static readonly List<MonstruoIA> Todos = new List<MonstruoIA>();

    const string IDLE = "Idle", CAMINAR = "Caminar", CORRER = "Correr", BESTIA = "Correr_Bestia", ARANA = "Correr_Arana",
        BAJAR = "Bajar_a_Arana", SUBIR = "Subir_de_Arana", GRITAR = "Gritar", ATRAPAR = "Atrapar", ARRASTRARSE = "Arrastrarse";

    [Header("Referencias")]
    public ObjetivoMonstruo objetivo;
    public Animator animator;
    public Transform cabeza;
    public Camera camaraJugador;

    [Header("Patrulla")]
    public Transform[] puntosPatrulla;
    public bool patrullaAleatoria = true;
    public float radioDeambular = 12f;
    public Vector2 esperaEnPunto = new Vector2(1.5f, 4f);

    [Header("Velocidad de cada clip a velocidad 1 (m/s), no cambiar")]
    public float velCaminar = 0.31f;
    public float velCorrer = 2.96f;
    public float velBestia = 3.65f;
    public float velArana = 3.06f;
    public float velArrastrarse = 0.42f;

    [Header("Multiplicadores (la animación se acelera igual, los pies no patinan)")]
    [Range(0.5f, 3f)] public float multCaminar = 1.8f;
    [Range(0.5f, 2f)] public float multPersecucion = 1.1f;
    public ModoPersecucion modoPersecucion = ModoPersecucion.Arana;
    [Tooltip("Área del NavMesh para pasillos bajos o ductos; ahí usa Arrastrarse. Vacío = desactivado.")]
    public string areaAgachado = "";

    [Header("Vista")]
    public float distanciaVista = 18f;
    [Range(10f, 180f)] public float anguloVista = 110f;
    public float distanciaCercana = 2.5f;
    public LayerMask capasVista = ~0;
    public float segundosParaDetectar = 1.2f;
    public float olvidoSospecha = 0.2f;

    [Header("Oído")]
    public float multOido = 1f;

    [Header("Persecución")]
    public float distanciaAtrapar = 1.5f;
    public float memoria = 4f;
    public float tiempoBusqueda = 10f;
    public bool gritarAlDetectar = true;
    [Range(0f, 1f)] public float probabilidadGrito = 0.7f;
    public float distanciaMinimaGrito = 7f;

    [Header("Susto (Atrapar)")]
    public float distanciaSusto = 1.85f;
    public UnityEvent alAtraparInicio;
    public UnityEvent alAtraparFin;

    [Header("Sonidos 3D")]
    public AudioClip arrastre;
    public AudioClip respiracion;
    public AudioClip[] pasos;
    public AudioClip[] garras;
    public AudioClip[] rasgunos;
    public AudioClip[] huesos;
    public AudioClip[] grunidos;
    public AudioClip grito;
    public AudioClip golpeSusto;
    public AudioClip mordida;
    public Vector2 intervaloGrunido = new Vector2(6f, 15f);
    public float distanciaMaxSonido = 30f;

    public Estado EstadoActual { get; private set; } = Estado.Inactivo;
    public float Sospecha { get; private set; }
    public bool VeAlJugador { get; private set; }

    NavMeshAgent agente;
    AudioSource sUnaVez, sArrastre, sRespiracion;
    Coroutine rutina;
    string animActual = "";
    float velNominal, faseAnterior = -1f, tiempoEstado, sigPercepcion, ultimaPercepcion, sigGrunido, sigRuta, espera, pesoMirada;
    float extraCaminar = 1f, ultimaVezVisto = -999f;
    int indicePatrulla = -1, mascaraAgachado;
    Vector3 ultimaPosicion, puntoInteres;
    bool enArana, avisoNavMesh, iniciado;
    static Image negro;

    struct EventoFase
    {
        public float fase; public int tipo;
        public EventoFase(float f, int t) { fase = f; tipo = t; }
    }

    const int PASO = 0, GARRA = 1, RASGUNO = 2, HUESO = 3;

    static readonly Dictionary<string, EventoFase[]> Eventos = new Dictionary<string, EventoFase[]>
    {
        { CAMINAR, new[] { new EventoFase(0f, PASO), new EventoFase(0.5f, PASO), new EventoFase(0.32f, RASGUNO), new EventoFase(0.82f, RASGUNO) } },
        { CORRER, new[] { new EventoFase(0f, PASO), new EventoFase(0.5f, PASO) } },
        { BESTIA, new[] { new EventoFase(0f, PASO), new EventoFase(0.5f, PASO) } },
        { ARANA, new[] { new EventoFase(0f, GARRA), new EventoFase(0.5f, GARRA), new EventoFase(0.04f, PASO), new EventoFase(0.54f, PASO) } },
        { ARRASTRARSE, new[] { new EventoFase(0.3f, GARRA), new EventoFase(0.8f, GARRA) } },
        { IDLE, new[] { new EventoFase(0.47f, HUESO) } },
        { BAJAR, new[] { new EventoFase(0.15f, HUESO), new EventoFase(0.85f, GARRA) } },
        { SUBIR, new[] { new EventoFase(0.6f, HUESO) } },
    };

    void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        if (!animator) animator = GetComponentInChildren<Animator>();
        animator.applyRootMotion = false;
        if (!cabeza) cabeza = BuscarHueso(transform, "Head");
        if (!objetivo) objetivo = ObjetivoMonstruo.Principal;
#if UNITY_2023_1_OR_NEWER
        if (!objetivo) objetivo = FindAnyObjectByType<ObjetivoMonstruo>();
#else
        if (!objetivo) objetivo = FindObjectOfType<ObjetivoMonstruo>();
#endif
        sUnaVez = CrearFuente(false);
        sArrastre = CrearFuente(true);
        sRespiracion = CrearFuente(true);
        if (arrastre) { sArrastre.clip = arrastre; sArrastre.volume = 0f; sArrastre.Play(); }
        if (respiracion) { sRespiracion.clip = respiracion; sRespiracion.volume = 0.5f; sRespiracion.Play(); }
        if (!string.IsNullOrEmpty(areaAgachado))
        {
            int a = NavMesh.GetAreaFromName(areaAgachado);
            mascaraAgachado = a >= 0 ? 1 << a : 0;
        }
        sigGrunido = Time.time + Random.Range(intervaloGrunido.x, intervaloGrunido.y);
    }

    void OnEnable()
    {
        Todos.Add(this);
        ObjetivoMonstruo.AlHacerRuido += OirRuido;
    }

    void OnDisable()
    {
        Todos.Remove(this);
        ObjetivoMonstruo.AlHacerRuido -= OirRuido;
    }

    void Start()
    {
        ValidarEstados();
        if (!agente.isOnNavMesh && NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            agente.Warp(hit.position);
    }

    void Update()
    {
        if (!agente.isOnNavMesh)
        {
            if (!avisoNavMesh) { Debug.LogWarning("MonstruoIA: el monstruo no está sobre un NavMesh horneado.", this); avisoNavMesh = true; }
            return;
        }
        if (!iniciado) { iniciado = true; IrAPatrullar(); }
        if (EstadoActual == Estado.Atrapando || EstadoActual == Estado.Inactivo) { SincronizarAnimacion(); return; }

        tiempoEstado += Time.deltaTime;
        if (Time.time >= sigPercepcion) { Percibir(); sigPercepcion = Time.time + 0.1f; }

        switch (EstadoActual)
        {
            case Estado.Patrullar: Patrullar(); break;
            case Estado.Investigar: Investigar(); break;
            case Estado.Perseguir: Perseguir(); break;
            case Estado.Buscar: Buscar(); break;
        }

        SincronizarAnimacion();
        SonidosAmbiente();
    }

    void LateUpdate()
    {
        bool puedeMirar = VeAlJugador && objetivo &&
            (EstadoActual == Estado.Patrullar || EstadoActual == Estado.Investigar || EstadoActual == Estado.Buscar ||
             EstadoActual == Estado.Alerta || EstadoActual == Estado.Perseguir);
        float meta = puedeMirar ? (EstadoActual == Estado.Perseguir ? 0.3f : 0.65f) : 0f;
        pesoMirada = Mathf.MoveTowards(pesoMirada, meta, Time.deltaTime * 2f);
        if (!cabeza || pesoMirada <= 0.001f) return;

        Vector3 dir = objetivo.PuntoVista - cabeza.position;
        if (dir.sqrMagnitude < 0.01f) return;
        Quaternion delta = Quaternion.FromToRotation(transform.forward, dir.normalized);
        delta.ToAngleAxis(out float angulo, out Vector3 eje);
        if (angulo > 180f) angulo -= 360f;
        if (Mathf.Abs(angulo) < 0.01f || float.IsNaN(eje.x)) return;
        angulo = Mathf.Clamp(angulo, -75f, 75f) * pesoMirada;
        cabeza.rotation = Quaternion.AngleAxis(angulo, eje) * cabeza.rotation;
    }

    // ---------- Percepción ----------

    void Percibir()
    {
        float dt = Mathf.Min(Time.time - ultimaPercepcion, 0.5f);
        ultimaPercepcion = Time.time;
        VeAlJugador = PuedeVer(out float factor);

        if (VeAlJugador)
        {
            ultimaPosicion = objetivo.transform.position;
            ultimaVezVisto = Time.time;
            if (DistanciaJugador() <= distanciaCercana) Sospecha = 1f;
            else Sospecha = Mathf.Min(1f, Sospecha + dt * factor / segundosParaDetectar);
        }
        else if (EstadoActual != Estado.Perseguir)
        {
            Sospecha = Mathf.Max(0f, Sospecha - dt * olvidoSospecha);
        }
    }

    bool PuedeVer(out float factor)
    {
        factor = 0f;
        if (!objetivo || objetivo.Escondido) return false;
        Vector3 ojos = Ojos();
        float alcance = distanciaVista * objetivo.Visibilidad;
        Vector3 hacia = objetivo.PuntoVista - ojos;
        float dist = hacia.magnitude;
        if (dist > alcance) return false;
        Vector3 plano = new Vector3(hacia.x, 0f, hacia.z);
        if (dist > distanciaCercana && Vector3.Angle(transform.forward, plano) > anguloVista * 0.5f) return false;
        if (!LineaLibre(ojos, objetivo.PuntoVista) && !LineaLibre(ojos, objetivo.PuntoPecho)) return false;
        factor = Mathf.Lerp(3f, 0.5f, dist / alcance) * (objetivo.Velocidad.magnitude > 0.5f ? 1.4f : 1f);
        return true;
    }

    bool LineaLibre(Vector3 desde, Vector3 hasta)
    {
        Vector3 d = hasta - desde;
        float largo = d.magnitude;
        if (largo < 0.01f) return true;
        RaycastHit[] golpes = Physics.RaycastAll(desde, d / largo, largo, capasVista, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit g in golpes)
        {
            if (g.transform.IsChildOf(transform)) continue;
            if (objetivo && g.transform.IsChildOf(objetivo.transform)) continue;
            return false;
        }
        return true;
    }

    void OirRuido(Vector3 pos, float radio, bool delJugador)
    {
        if (EstadoActual == Estado.Atrapando || EstadoActual == Estado.Inactivo || EstadoActual == Estado.Alerta) return;
        if (delJugador && objetivo && objetivo.Escondido) return;

        float r = radio * multOido;
        if (!LineaLibre(transform.position + Vector3.up * 1.5f, pos + Vector3.up * 0.5f)) r *= 0.5f;
        float dist = Vector3.Distance(transform.position, pos);
        if (dist > r) return;

        if (EstadoActual == Estado.Perseguir || EstadoActual == Estado.Bajando || EstadoActual == Estado.Subiendo)
        {
            if (delJugador) { ultimaPosicion = pos; ultimaVezVisto = Mathf.Max(ultimaVezVisto, Time.time - memoria * 0.5f); }
            return;
        }

        if (delJugador && dist < 3f) { Sospecha = 1f; ultimaPosicion = pos; ultimaVezVisto = Time.time; return; }
        Sospecha = Mathf.Min(0.95f, Sospecha + 0.25f + 0.5f * (1f - dist / r));
        IrAInvestigar(pos);
    }

    // ---------- Estados ----------

    void CambiarEstado(Estado nuevo)
    {
        EstadoActual = nuevo;
        tiempoEstado = 0f;
        espera = 0f;
    }

    void IniciarRutina(IEnumerator r)
    {
        if (rutina != null) StopCoroutine(rutina);
        rutina = StartCoroutine(r);
    }

    void IrAPatrullar()
    {
        CambiarEstado(Estado.Patrullar);
        agente.updateRotation = true;
        SiguientePuntoPatrulla();
    }

    void Patrullar()
    {
        if (RevisarDeteccion()) return;
        if (espera > 0f)
        {
            espera -= Time.deltaTime;
            if (espera <= 0f) SiguientePuntoPatrulla();
            return;
        }
        ActualizarCaminata();
        if (Llego()) { Detener(IDLE); espera = Random.Range(esperaEnPunto.x, esperaEnPunto.y); }
    }

    void SiguientePuntoPatrulla()
    {
        Vector3 destino;
        if (puntosPatrulla != null && puntosPatrulla.Length > 0)
        {
            int n = puntosPatrulla.Length;
            if (patrullaAleatoria && n > 1)
            {
                int nuevo;
                do { nuevo = Random.Range(0, n); } while (nuevo == indicePatrulla);
                indicePatrulla = nuevo;
            }
            else indicePatrulla = (indicePatrulla + 1) % n;
            destino = puntosPatrulla[indicePatrulla].position;
        }
        else destino = PuntoAleatorio(transform.position, radioDeambular);
        Caminar(destino, 1f);
    }

    bool RevisarDeteccion()
    {
        if (Sospecha >= 1f) { Detectar(); return true; }
        if (Sospecha >= 0.35f && VeAlJugador) { IrAInvestigar(ultimaPosicion); return true; }
        return false;
    }

    void IrAInvestigar(Vector3 punto)
    {
        if (EstadoActual != Estado.Investigar) CambiarEstado(Estado.Investigar);
        agente.updateRotation = true;
        puntoInteres = punto;
        espera = 0f;
        Caminar(punto, 1.3f);
    }

    void Investigar()
    {
        if (Sospecha >= 1f) { Detectar(); return; }
        if (VeAlJugador && (puntoInteres - ultimaPosicion).sqrMagnitude > 1f)
        {
            puntoInteres = ultimaPosicion;
            espera = 0f;
            Caminar(puntoInteres, 1.3f);
        }
        if (espera > 0f)
        {
            espera -= Time.deltaTime;
            MirarHacia(puntoInteres, 90f);
            if (espera <= 0f)
            {
                if (Sospecha < 0.2f) IrAPatrullar();
                else IrABuscar(puntoInteres);
            }
            return;
        }
        ActualizarCaminata();
        if (Llego()) { Detener(IDLE); espera = Random.Range(2f, 3.5f); }
    }

    void Detectar()
    {
        Sospecha = 1f;
        CambiarEstado(Estado.Alerta);
        Detener(IDLE, 0.15f);
        agente.updateRotation = false;
        bool grita = gritarAlDetectar && DistanciaJugador() >= distanciaMinimaGrito && Random.value <= probabilidadGrito;
        IniciarRutina(RutinaAlerta(grita));
    }

    IEnumerator RutinaAlerta(bool grita)
    {
        Sonar(huesos);
        float t = 0f;
        if (grita)
        {
            Anim(GRITAR, 0.15f, true);
            float dur = Duracion(GRITAR, 3f);
            bool sono = false;
            while (t < dur * 0.8f)
            {
                t += Time.deltaTime;
                MirarHacia(objetivo.transform.position, 240f);
                if (!sono && t >= 0.6f) { sono = true; Sonar(grito, 1f); }
                if (t > 0.9f && DistanciaJugador() < distanciaMinimaGrito * 0.5f) break;
                yield return null;
            }
        }
        else
        {
            while (t < 0.45f)
            {
                t += Time.deltaTime;
                MirarHacia(objetivo.transform.position, 400f);
                yield return null;
            }
        }
        rutina = null;
        EmpezarPersecucion();
    }

    void EmpezarPersecucion()
    {
        if (modoPersecucion == ModoPersecucion.Arana && !enArana) { IniciarRutina(RutinaBajar()); return; }
        CambiarEstado(Estado.Perseguir);
        agente.updateRotation = true;
    }

    IEnumerator RutinaBajar()
    {
        CambiarEstado(Estado.Bajando);
        Anim(BAJAR, 0.12f, true);
        velNominal = 0f;
        agente.isStopped = false;
        agente.updateRotation = true;
        agente.acceleration = 30f;
        agente.angularSpeed = 600f;
        float dur = Duracion(BAJAR, 0.583f), t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            agente.speed = velArana * multPersecucion * Mathf.SmoothStep(0f, 0.7f, t / dur);
            if (Time.time >= sigRuta) { agente.SetDestination(MetaPersecucion()); sigRuta = Time.time + 0.15f; }
            yield return null;
        }
        enArana = true;
        rutina = null;
        CambiarEstado(Estado.Perseguir);
    }

    void Perseguir()
    {
        bool reciente = Time.time - ultimaVezVisto <= memoria;
        if (Time.time >= sigRuta)
        {
            agente.SetDestination(reciente ? MetaPersecucion() : ultimaPosicion);
            sigRuta = Time.time + 0.2f;
        }

        agente.acceleration = 30f;
        agente.angularSpeed = 600f;
        if (EnZonaAgachado()) Mover(velArrastrarse, 1f, ARRASTRARSE, 0.2f);
        else if (enArana) Mover(velArana, multPersecucion, ARANA, 0.15f);
        else if (modoPersecucion == ModoPersecucion.CorrerBestia) Mover(velBestia, multPersecucion, BESTIA, 0.2f);
        else Mover(velCorrer, multPersecucion, CORRER, 0.2f);

        if (objetivo && !objetivo.Escondido && DistanciaJugador() <= distanciaAtrapar && LineaLibre(Ojos(), objetivo.PuntoPecho))
        {
            IniciarRutina(RutinaAtrapar());
            return;
        }
        if (!reciente && Llego(1f)) PerderRastro();
    }

    void PerderRastro()
    {
        Sospecha = 0.6f;
        if (enArana) IniciarRutina(RutinaSubir());
        else IrABuscar(ultimaPosicion);
    }

    IEnumerator RutinaSubir()
    {
        CambiarEstado(Estado.Subiendo);
        Detener(SUBIR, 0.12f);
        float dur = Duracion(SUBIR, 0.667f), t = 0f;
        while (t < dur) { t += Time.deltaTime; yield return null; }
        enArana = false;
        rutina = null;
        IrABuscar(ultimaPosicion);
    }

    void IrABuscar(Vector3 centro)
    {
        CambiarEstado(Estado.Buscar);
        agente.updateRotation = true;
        puntoInteres = centro;
        Detener(IDLE);
        espera = Random.Range(1f, 2f);
    }

    void Buscar()
    {
        if (Sospecha >= 1f) { Detectar(); return; }
        if (tiempoEstado > tiempoBusqueda)
        {
            Sospecha = Mathf.Min(Sospecha, 0.2f);
            IrAPatrullar();
            return;
        }
        if (espera > 0f)
        {
            espera -= Time.deltaTime;
            if (espera <= 0f) Caminar(PuntoAleatorio(puntoInteres, 6f), 1.3f);
            return;
        }
        ActualizarCaminata();
        if (Llego()) { Detener(IDLE); espera = Random.Range(1.5f, 3f); }
    }

    IEnumerator RutinaAtrapar()
    {
        CambiarEstado(Estado.Atrapando);
        agente.ResetPath();
        agente.isStopped = true;
        agente.velocity = Vector3.zero;
        agente.updateRotation = false;
        velNominal = 0f;
        sArrastre.volume = 0f;
        if (objetivo) objetivo.Capturar(true);
        alAtraparInicio?.Invoke();

        Camera cam = camaraJugador ? camaraJugador : Camera.main;
        if (cam)
        {
            Vector3 haciaMonstruo = transform.position - cam.transform.position;
            haciaMonstruo.y = 0f;
            if (haciaMonstruo.sqrMagnitude < 0.01f) haciaMonstruo = cam.transform.forward;
            haciaMonstruo.y = 0f;
            haciaMonstruo.Normalize();
            Vector3 lugar = cam.transform.position + haciaMonstruo * distanciaSusto;
            lugar.y = transform.position.y;
            if (NavMesh.SamplePosition(lugar, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)) lugar = hit.position;
            agente.Warp(lugar);
            transform.rotation = Quaternion.LookRotation(-haciaMonstruo);
        }

        Anim(ATRAPAR, 0.08f, true);
        float dur = Duracion(ATRAPAR, 2.333f), t = 0f;
        bool hueso = false, golpe = false, grt = false, mord = false;
        while (t < dur)
        {
            t += Time.deltaTime;
            if (cam)
            {
                Vector3 cara = (cabeza ? cabeza.position : transform.position + Vector3.up * 1.6f) + Vector3.up * 0.12f;
                Quaternion mirar = Quaternion.LookRotation(cara - cam.transform.position);
                cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, mirar, 1f - Mathf.Exp(-8f * Time.deltaTime));
            }
            if (!hueso && t >= 0.05f) { hueso = true; Sonar(huesos); }
            if (!golpe && t >= 0.75f) { golpe = true; Sonar(golpeSusto, 1f); }
            if (!grt && t >= 1.1f) { grt = true; Sonar(grito, 1f); }
            if (!mord && t >= 2.1f) { mord = true; Sonar(mordida, 1f); }
            if (t >= 2.15f) PonerNegro(1f);
            yield return null;
        }
        PonerNegro(1f);
        yield return new WaitForSeconds(0.5f);
        rutina = null;
        CambiarEstado(Estado.Inactivo);
        alAtraparFin?.Invoke();
    }

    public void Reiniciar()
    {
        if (rutina != null) StopCoroutine(rutina);
        rutina = null;
        enArana = false;
        Sospecha = 0f;
        VeAlJugador = false;
        PonerNegro(0f);
        if (objetivo) objetivo.Capturar(false);
        iniciado = true;
        IrAPatrullar();
    }

    // ---------- Movimiento y animación ----------

    void Caminar(Vector3 destino, float extra)
    {
        extraCaminar = extra;
        agente.acceleration = 4f;
        agente.angularSpeed = 140f;
        ActualizarCaminata(true);
        if (agente.isOnNavMesh) agente.SetDestination(destino);
    }

    void ActualizarCaminata(bool forzar = false)
    {
        if (agente.isStopped && !forzar) return;
        if (EnZonaAgachado()) Mover(velArrastrarse, 1f, ARRASTRARSE, 0.25f);
        else Mover(velCaminar, multCaminar * extraCaminar, CAMINAR, 0.25f);
    }

    void Mover(float vNominal, float mult, string anim, float fundido)
    {
        agente.isStopped = false;
        velNominal = vNominal;
        agente.speed = vNominal * mult;
        Anim(anim, fundido);
    }

    void Detener(string anim, float fundido = 0.25f)
    {
        agente.isStopped = true;
        agente.velocity = Vector3.zero;
        velNominal = 0f;
        Anim(anim, fundido);
    }

    bool Llego(float margen = 0.4f)
    {
        if (agente.isStopped || agente.pathPending) return false;
        return agente.remainingDistance <= agente.stoppingDistance + margen;
    }

    void Anim(string nombre, float fundido = 0.2f, bool reiniciar = false)
    {
        if (!reiniciar && animActual == nombre) return;
        animActual = nombre;
        faseAnterior = -1f;
        animator.CrossFadeInFixedTime(nombre, fundido, 0, 0f);
    }

    void SincronizarAnimacion()
    {
        animator.speed = velNominal > 0f ? Mathf.Clamp(agente.velocity.magnitude / velNominal, 0.35f, 3f) : 1f;
        EventosDeFase();
        bool arrastra = animActual == CAMINAR || animActual == CORRER || animActual == BESTIA;
        float meta = arrastra && velNominal > 0f ? Mathf.Clamp01(agente.velocity.magnitude / (velNominal * 1.2f)) : 0f;
        sArrastre.volume = Mathf.MoveTowards(sArrastre.volume, meta, Time.deltaTime * 3f);
    }

    void EventosDeFase()
    {
        if (!Eventos.TryGetValue(animActual, out EventoFase[] lista)) return;
        AnimatorStateInfo info = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
        if (!info.IsName(animActual)) return;
        float fase = info.loop ? Mathf.Repeat(info.normalizedTime, 1f) : Mathf.Clamp01(info.normalizedTime);
        if (faseAnterior >= 0f || fase < 0.5f)
        {
            float previa = faseAnterior < 0f ? -0.001f : faseAnterior;
            foreach (EventoFase e in lista)
            {
                bool cruzo = previa <= fase ? (e.fase > previa && e.fase <= fase) : (e.fase > previa || e.fase <= fase);
                if (cruzo) SonarTipo(e.tipo);
            }
        }
        faseAnterior = fase;
    }

    void MirarHacia(Vector3 punto, float gradosPorSegundo)
    {
        Vector3 d = punto - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), gradosPorSegundo * Time.deltaTime);
    }

    // ---------- Sonido ----------

    AudioSource CrearFuente(bool bucle)
    {
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.loop = bucle;
        s.playOnAwake = false;
        s.spatialBlend = 1f;
        s.rolloffMode = AudioRolloffMode.Linear;
        s.minDistance = 1.5f;
        s.maxDistance = distanciaMaxSonido;
        s.dopplerLevel = 0f;
        return s;
    }

    void SonarTipo(int tipo)
    {
        switch (tipo)
        {
            case PASO: Sonar(pasos, 0.7f); break;
            case GARRA: Sonar(garras, 0.85f); break;
            case RASGUNO: Sonar(rasgunos, 0.8f); break;
            case HUESO: Sonar(huesos, 0.9f); break;
        }
    }

    void Sonar(AudioClip[] clips, float volumen = 1f)
    {
        if (clips == null || clips.Length == 0) return;
        AudioClip c = clips[Random.Range(0, clips.Length)];
        if (!c) return;
        sUnaVez.pitch = Random.Range(0.92f, 1.08f);
        sUnaVez.PlayOneShot(c, volumen);
    }

    void Sonar(AudioClip clip, float volumen)
    {
        if (!clip) return;
        sUnaVez.pitch = 1f;
        sUnaVez.PlayOneShot(clip, volumen);
    }

    void SonidosAmbiente()
    {
        bool persigue = EstadoActual == Estado.Perseguir || EstadoActual == Estado.Bajando;
        if (!persigue && Time.time >= sigGrunido)
        {
            Sonar(grunidos, 1f);
            sigGrunido = Time.time + Random.Range(intervaloGrunido.x, intervaloGrunido.y);
        }
        sRespiracion.volume = Mathf.MoveTowards(sRespiracion.volume, persigue ? 1f : 0.5f, Time.deltaTime);
        sRespiracion.pitch = Mathf.MoveTowards(sRespiracion.pitch, persigue ? 1.25f : 1f, Time.deltaTime * 0.5f);
    }

    static void PonerNegro(float alfa)
    {
        if (!negro)
        {
            if (alfa <= 0f) return;
            GameObject go = new GameObject("NegroSusto", typeof(Canvas), typeof(Image));
            Canvas c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 32767;
            negro = go.GetComponent<Image>();
            negro.raycastTarget = false;
        }
        negro.color = new Color(0f, 0f, 0f, alfa);
    }

    // ---------- Utilidades ----------

    public float DistanciaJugador()
    {
        return objetivo ? Vector3.Distance(transform.position, objetivo.transform.position) : float.MaxValue;
    }

    Vector3 Ojos()
    {
        return cabeza ? cabeza.position : transform.position + Vector3.up * 2f;
    }

    Vector3 MetaPersecucion()
    {
        if (!objetivo) return ultimaPosicion;
        Vector3 p = objetivo.transform.position + objetivo.Velocidad * 0.4f;
        if (NavMesh.SamplePosition(p, out NavMeshHit hit, 2f, NavMesh.AllAreas)) return hit.position;
        return objetivo.transform.position;
    }

    Vector3 PuntoAleatorio(Vector3 centro, float radio)
    {
        for (int i = 0; i < 12; i++)
        {
            Vector3 p = centro + Random.insideUnitSphere * radio;
            if (NavMesh.SamplePosition(p, out NavMeshHit hit, 2f, NavMesh.AllAreas)) return hit.position;
        }
        return centro;
    }

    bool EnZonaAgachado()
    {
        if (mascaraAgachado == 0) return false;
        return NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 0.6f, NavMesh.AllAreas) && (hit.mask & mascaraAgachado) != 0;
    }

    float Duracion(string nombre, float porDefecto)
    {
        RuntimeAnimatorController rac = animator ? animator.runtimeAnimatorController : null;
        if (rac == null) return porDefecto;
        foreach (AnimationClip c in rac.animationClips)
            if (c && (c.name == nombre || c.name.EndsWith("|" + nombre))) return c.length;
        return porDefecto;
    }

    void ValidarEstados()
    {
        if (!animator || !animator.runtimeAnimatorController)
        {
            Debug.LogWarning("MonstruoIA: falta el Animator Controller del monstruo.", this);
            return;
        }
        string faltan = "";
        foreach (string n in new[] { IDLE, CAMINAR, CORRER, BESTIA, ARANA, BAJAR, SUBIR, GRITAR, ATRAPAR, ARRASTRARSE })
            if (!animator.HasState(0, Animator.StringToHash(n)) && !animator.HasState(0, Animator.StringToHash("Base Layer." + n)))
                faltan += n + " ";
        if (faltan.Length > 0) Debug.LogWarning("MonstruoIA: faltan estados en el Animator: " + faltan, this);
    }

    static Transform BuscarHueso(Transform raiz, string nombre)
    {
        if (raiz.name == nombre) return raiz;
        foreach (Transform hijo in raiz)
        {
            Transform r = BuscarHueso(hijo, nombre);
            if (r) return r;
        }
        return null;
    }

    public float Peligro(Vector3 pos)
    {
        float cerca = Mathf.Clamp01(1f - Vector3.Distance(pos, transform.position) / 20f);
        switch (EstadoActual)
        {
            case Estado.Alerta:
            case Estado.Bajando:
            case Estado.Perseguir:
            case Estado.Atrapando:
                return Mathf.Max(0.75f, cerca);
            case Estado.Investigar:
            case Estado.Buscar:
            case Estado.Subiendo:
                return Mathf.Max(0.2f + 0.4f * Sospecha, cerca * 0.7f);
            default:
                return cerca * 0.5f + Sospecha * 0.3f;
        }
    }

    public float NivelAlerta
    {
        get
        {
            switch (EstadoActual)
            {
                case Estado.Alerta:
                case Estado.Bajando:
                case Estado.Perseguir:
                    return 2f;
                case Estado.Investigar:
                case Estado.Buscar:
                case Estado.Subiendo:
                    return 1f;
                case Estado.Atrapando:
                    return -1f;
                case Estado.Patrullar:
                    return Sospecha * 0.9f;
                default:
                    return 0f;
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        Vector3 ojos = cabeza ? cabeza.position : transform.position + Vector3.up * 2f;
        Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.8f);
        Vector3 izq = Quaternion.Euler(0f, -anguloVista * 0.5f, 0f) * transform.forward;
        Vector3 der = Quaternion.Euler(0f, anguloVista * 0.5f, 0f) * transform.forward;
        Gizmos.DrawLine(ojos, ojos + izq * distanciaVista);
        Gizmos.DrawLine(ojos, ojos + der * distanciaVista);
        Gizmos.DrawWireSphere(transform.position, distanciaCercana);
        Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, distanciaAtrapar);
        if (Application.isPlaying && EstadoActual != Estado.Patrullar)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(ultimaPosicion, 0.25f);
        }
#if UNITY_EDITOR
        UnityEditor.Handles.Label(transform.position + Vector3.up * 2.7f, EstadoActual + "  sospecha " + Sospecha.ToString("0.00"));
#endif
    }
}
