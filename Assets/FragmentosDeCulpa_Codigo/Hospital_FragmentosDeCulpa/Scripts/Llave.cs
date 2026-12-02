using UnityEngine;
using UnityEngine.Events;

public class Llave : MonoBehaviour, IInteractuable
{
    [Tooltip("Debe coincidir con 'llaveNecesaria' de la Puerta.")]
    public string id = "salida";
    public string nombreVisible = "Llave";
    public AudioClip sonidoRecoger;
    [Range(0f, 1f)] public float volumen = 0.8f;
    public UnityEvent alRecoger;

    public string TextoInteraccion => "Recoger " + nombreVisible.ToLower();

    public void Interactuar(InteraccionJugador jugador)
    {
        InventarioJugador.Agregar(id);
        if (sonidoRecoger) AudioSource.PlayClipAtPoint(sonidoRecoger, transform.position, volumen);
        if (jugador) jugador.Avisar("Recogiste: " + nombreVisible);
        alRecoger.Invoke();
        gameObject.SetActive(false);
    }
}
