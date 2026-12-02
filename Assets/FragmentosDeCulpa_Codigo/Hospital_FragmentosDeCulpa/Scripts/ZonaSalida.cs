using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class ZonaSalida : MonoBehaviour
{
    public UnityEvent alEscapar;
    public bool soloUnaVez = true;
    bool usada;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider otro)
    {
        if (usada && soloUnaVez) return;
        if (!otro.GetComponentInParent<ObjetivoMonstruo>() && !otro.CompareTag("Player")) return;
        usada = true;
        alEscapar.Invoke();
    }
}
