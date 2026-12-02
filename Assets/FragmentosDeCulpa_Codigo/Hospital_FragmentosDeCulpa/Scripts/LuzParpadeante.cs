using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Light))]
public class LuzParpadeante : MonoBehaviour
{
    [Tooltip("Malla de la lámpara cuyo brillo (emisión) se apaga junto con la luz.")]
    public Renderer lampara;
    public float velocidad = 8f;
    [Range(0f, 1f)] public float variacion = 0.3f;
    [Tooltip("Apagones por segundo (aprox).")]
    [Range(0f, 2f)] public float probabilidadApagon = 0.12f;
    public Vector2 duracionApagon = new Vector2(0.04f, 0.4f);

    [Header("Reacción al monstruo")]
    public bool reaccionarAlMonstruo = true;
    public float distanciaMonstruo = 12f;

    [Header("Zumbido opcional")]
    public AudioSource zumbido;

    Light luz;
    float intensidadBase, volumenBase, semilla, apagadoHasta, cercania, proximaRevision;
    MaterialPropertyBlock bloque;
    readonly List<int> indices = new List<int>();
    readonly List<Color> emisiones = new List<Color>();
    static readonly int idEmision = Shader.PropertyToID("_EmissionColor");

    void Awake()
    {
        luz = GetComponent<Light>();
        intensidadBase = luz.intensity;
        semilla = Random.Range(0f, 100f);
        if (zumbido) volumenBase = zumbido.volume;
        if (!lampara) return;
        bloque = new MaterialPropertyBlock();
        var mats = lampara.sharedMaterials;
        for (int i = 0; i < mats.Length; i++)
        {
            if (!mats[i] || !mats[i].HasProperty(idEmision)) continue;
            Color c = mats[i].GetColor(idEmision);
            if (c.maxColorComponent < 0.01f) continue;
            indices.Add(i);
            emisiones.Add(c);
        }
    }

    void Update()
    {
        if (reaccionarAlMonstruo && Time.time >= proximaRevision)
        {
            proximaRevision = Time.time + 0.2f;
            cercania = Cercania();
        }
        float k = 1f - variacion * Mathf.PerlinNoise(semilla, Time.time * velocidad);
        float prob = probabilidadApagon + cercania * 4f;
        k *= 1f - 0.6f * cercania;
        if (Time.time < apagadoHasta) k = 0.02f;
        else if (Random.value < prob * Time.deltaTime)
            apagadoHasta = Time.time + Random.Range(duracionApagon.x, duracionApagon.y);

        luz.intensity = intensidadBase * k;
        if (zumbido) zumbido.volume = volumenBase * Mathf.Clamp01(k);
        for (int j = 0; j < indices.Count; j++)
        {
            lampara.GetPropertyBlock(bloque, indices[j]);
            bloque.SetColor(idEmision, emisiones[j] * k);
            lampara.SetPropertyBlock(bloque, indices[j]);
        }
    }

    float Cercania()
    {
        float min = float.MaxValue;
        var lista = MonstruoIA.Todos;
        for (int i = 0; i < lista.Count; i++)
            if (lista[i] && lista[i].isActiveAndEnabled)
                min = Mathf.Min(min, Vector3.Distance(lista[i].transform.position, transform.position));
        return min >= distanciaMonstruo ? 0f : 1f - min / distanciaMonstruo;
    }
}
