using UnityEngine;
using UnityEngine.Rendering;

public class FlashlightController : MonoBehaviour
{
    [Header("Configuración de la Luz")]
    public Light spotLight;
    public float normalIntensity = 2f;
    public float flickerIntensity = 0.5f;
    public float flickerSpeed = 10f;

    [Header("Terror Psicológico (Solo prueba)")]
    public bool isFlickering = false;
    private float timer = 0f;

    void Update()
    {
        if (spotLight == null) return;

        // Efecto de parpadeo (Flicker)
        if (isFlickering)
        {
            timer += Time.deltaTime * flickerSpeed;
            // Usamos Mathf.PerlinNoise para un parpadeo orgánico, no matemático
            spotLight.intensity = Mathf.Lerp(flickerIntensity, normalIntensity, Mathf.PerlinNoise(timer, 0f));
        }
        else
        {
            spotLight.intensity = normalIntensity;
        }

        // Encender/Apagar la linterna con la tecla 'F'
        if (Input.GetKeyDown(KeyCode.F))
        {
            spotLight.enabled = !spotLight.enabled;
        }
    }
}