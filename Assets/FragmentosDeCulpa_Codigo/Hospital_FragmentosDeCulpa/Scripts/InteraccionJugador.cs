using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

public class InteraccionJugador : MonoBehaviour
{
    public Camera camara;
    public float distancia = 2.3f;
    public float radio = 0.06f;
    public LayerMask capas = ~0;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
    public Key tecla = Key.E;
#else
    public KeyCode tecla = KeyCode.E;
#endif

    [Header("Texto en pantalla (desactívalo si usas tu propia UI con AlCambiarTexto)")]
    public bool dibujarTexto = true;
    public Color colorTexto = new Color(0.9f, 0.87f, 0.8f);

    public IInteractuable Actual { get; private set; }
    public string TextoActual { get; private set; } = "";
    public event Action<string> AlCambiarTexto;

    string aviso;
    float avisoHasta;
    GUIStyle estilo;
    ObjetivoMonstruo objetivo;
    readonly RaycastHit[] golpes = new RaycastHit[12];

    void Awake()
    {
        if (!camara) camara = GetComponentInChildren<Camera>();
        if (!camara) camara = Camera.main;
        objetivo = GetComponentInParent<ObjetivoMonstruo>();
    }

    void Update()
    {
        bool atrapado = objetivo && objetivo.Atrapado;
        Actual = atrapado ? null : Buscar();
        string texto = Time.time < avisoHasta ? aviso
            : Actual != null ? $"[{tecla}] {Actual.TextoInteraccion}" : "";
        if (texto != TextoActual)
        {
            TextoActual = texto;
            AlCambiarTexto?.Invoke(texto);
        }
        if (Actual != null && !atrapado && Presionado()) Actual.Interactuar(this);
    }

    // Funciona en 1ra y 3ra persona: lanza el rayo desde la cámara activa, ignora los colliders
    // del propio jugador y solo acepta objetos a "distancia" de sus ojos.
    IInteractuable Buscar()
    {
        Camera cam = camara && camara.isActiveAndEnabled ? camara : Camera.main;
        if (!cam) return null;
        Vector3 origen = cam.transform.position;
        Vector3 ojos = objetivo ? objetivo.PuntoVista : origen;
        float alcance = distancia + Vector3.Distance(origen, ojos);
        int n = Physics.SphereCastNonAlloc(origen, radio, cam.transform.forward, golpes, alcance, capas, QueryTriggerInteraction.Ignore);

        Transform jugador = objetivo ? objetivo.transform : transform;
        int mejor = -1;
        for (int i = 0; i < n; i++)
        {
            var g = golpes[i];
            if (g.distance <= 0f || g.collider.transform.IsChildOf(jugador)) continue;
            if (mejor < 0 || g.distance < golpes[mejor].distance) mejor = i;
        }
        if (mejor < 0 || Vector3.Distance(golpes[mejor].point, ojos) > distancia + 0.25f) return null;

        var interactuable = golpes[mejor].collider.GetComponentInParent<IInteractuable>();
        var comp = interactuable as Behaviour;
        return comp && comp.isActiveAndEnabled ? interactuable : null;
    }

    bool Presionado()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Keyboard.current != null && Keyboard.current[tecla].wasPressedThisFrame;
#else
        return Input.GetKeyDown(tecla);
#endif
    }

    public void Avisar(string texto, float segundos = 1.8f)
    {
        aviso = texto;
        avisoHasta = Time.time + segundos;
    }

    void OnGUI()
    {
        if (!dibujarTexto || string.IsNullOrEmpty(TextoActual)) return;
        if (estilo == null)
            estilo = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        estilo.fontSize = Mathf.Max(14, Mathf.RoundToInt(Screen.height * 0.026f));
        var r = new Rect(0f, Screen.height * 0.6f, Screen.width, estilo.fontSize * 2f);
        estilo.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
        GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), TextoActual, estilo);
        estilo.normal.textColor = colorTexto;
        GUI.Label(r, TextoActual, estilo);
    }
}
