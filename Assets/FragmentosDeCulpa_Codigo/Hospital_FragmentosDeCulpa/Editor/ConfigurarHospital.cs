using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class ConfigurarHospital
{
    const string NombreFbx = "Hospital_FragmentosDeCulpa";

    struct ConfPuerta
    {
        public float apertura;
        public bool conLlave;
        public string llave;
        public bool monstruoAbre;

        public ConfPuerta(float apertura, bool conLlave = false, string llave = "", bool monstruoAbre = true)
        {
            this.apertura = apertura;
            this.conLlave = conLlave;
            this.llave = llave;
            this.monstruoAbre = monstruoAbre;
        }
    }

    // Estado inicial de cada puerta. Las que no aparecen quedan cerradas y sin llave.
    static readonly Dictionary<string, ConfPuerta> ConfigPuertas = new Dictionary<string, ConfPuerta>
    {
        { "Salida", new ConfPuerta(0f, true, "salida", false) },
        { "P1_Direccion", new ConfPuerta(0f, true, "direccion") },
        { "P1_Vestibulo", new ConfPuerta(75f) },
        { "P1_Archivos", new ConfPuerta(40f) },
        { "P2_Banos", new ConfPuerta(30f) },
        { "P2_Habitacion201", new ConfPuerta(60f) },
        { "P2_Habitacion203", new ConfPuerta(25f) },
        { "P2_Habitacion204", new ConfPuerta(18f) },
    };

    static readonly Dictionary<string, string> NombresLlaves = new Dictionary<string, string>
    {
        { "salida", "Llave del candado" },
        { "direccion", "Llave de Dirección" },
    };

    [Serializable]
    class DatosMat
    {
        public string nombre;
        public float[] color;
        public float rugosidad;
        public float metalico;
        public float[] emision;
        public bool transparente;
        public string texBase, texNormal, texMetalSuave, texAO;
    }

    [Serializable]
    class ListaMats
    {
        public DatosMat[] materiales;
    }

    // ---------------------------------------------------------------- 3
    [MenuItem("Fragmentos de Culpa/3. Configurar FBX y materiales del hospital")]
    static void ConfigurarFbx()
    {
        string ruta = BuscarFbx();
        if (ruta == null) return;
        var imp = (ModelImporter)AssetImporter.GetAtPath(ruta);
        string carpetaPaquete = Path.GetDirectoryName(Path.GetDirectoryName(ruta)).Replace('\\', '/');
        string carpetaTex = carpetaPaquete + "/Texturas";
        string carpetaMat = carpetaPaquete + "/Materiales";

        var json = AssetDatabase.LoadAssetAtPath<TextAsset>(carpetaTex + "/materiales.json");
        if (json == null)
        {
            EditorUtility.DisplayDialog("Hospital", "No encontré " + carpetaTex + "/materiales.json.\nCopia la carpeta Texturas completa junto a Modelos.", "OK");
            return;
        }
        var datos = JsonUtility.FromJson<ListaMats>(json.text).materiales;
        ConfigurarTexturas(carpetaTex, datos);
        if (!AssetDatabase.IsValidFolder(carpetaMat))
            AssetDatabase.CreateFolder(carpetaPaquete, "Materiales");

        int tipo;
        Shader shader = ShaderLit(out tipo);
        var creados = new Dictionary<string, Material>();
        foreach (var d in datos)
            creados[d.nombre] = CrearMaterial(d, carpetaTex, carpetaMat, shader, tipo);
        AssetDatabase.SaveAssets();

        imp.globalScale = 1f;
        imp.useFileScale = true;
        imp.importCameras = false;
        imp.importLights = false;
        imp.importAnimation = false;
        imp.animationType = ModelImporterAnimationType.None;
        imp.addCollider = false;
        imp.isReadable = false;
        imp.importNormals = ModelImporterNormals.Import;
        imp.meshCompression = ModelImporterMeshCompression.Off;
#if UNITY_2020_1_OR_NEWER
        imp.bakeAxisConversion = true;
#endif
#if UNITY_2019_3_OR_NEWER
        imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
#else
        imp.importMaterials = true;
#endif
        imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
        foreach (var kv in creados)
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
        imp.SaveAndReimport();

        string[] pipelines = { "Built-in (Standard)", "URP (Lit)", "HDRP (Lit)" };
        EditorUtility.DisplayDialog("Hospital",
            "Listo:\n• Escala 1 unidad = 1 metro\n• " + creados.Count + " materiales en " + carpetaMat +
            "\n• Shader: " + pipelines[tipo] + "\n\nAhora usa \"4. Crear hospital en la escena\".", "OK");
    }

    static void ConfigurarTexturas(string carpeta, DatosMat[] datos)
    {
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var d in datos)
            {
                Ajustar(carpeta, d.texNormal, ti => ti.textureType = TextureImporterType.NormalMap);
                Ajustar(carpeta, d.texMetalSuave, ti =>
                {
                    ti.sRGBTexture = false;
                    ti.alphaSource = TextureImporterAlphaSource.FromInput;
                });
                Ajustar(carpeta, d.texAO, ti => ti.sRGBTexture = false);
                if (d.nombre.StartsWith("Rotulo_"))
                    Ajustar(carpeta, d.texBase, ti => ti.wrapMode = TextureWrapMode.Clamp);
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
    }

    static void Ajustar(string carpeta, string archivo, Action<TextureImporter> cambio)
    {
        if (string.IsNullOrEmpty(archivo)) return;
        var ti = AssetImporter.GetAtPath(carpeta + "/" + archivo) as TextureImporter;
        if (ti == null) return;
        cambio(ti);
        ti.SaveAndReimport();
    }

    static Shader ShaderLit(out int tipo)
    {
        var rp = GraphicsSettings.currentRenderPipeline;
        string n = rp ? rp.GetType().Name : "";
        if (n.Contains("Universal"))
        {
            tipo = 1;
            return Shader.Find("Universal Render Pipeline/Lit");
        }
        if (n.Contains("HD"))
        {
            tipo = 2;
            return Shader.Find("HDRP/Lit");
        }
        tipo = 0;
        return Shader.Find("Standard");
    }

    static Material CrearMaterial(DatosMat d, string carpetaTex, string carpetaMat, Shader shader, int tipo)
    {
        string ruta = carpetaMat + "/" + NombreArchivo(d.nombre) + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        bool nuevo = mat == null;
        if (nuevo) mat = new Material(shader);
        else mat.shader = shader;
        mat.enableInstancing = true;

        Func<string, Texture2D> tex = f => string.IsNullOrEmpty(f) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(carpetaTex + "/" + f);
        Texture2D tb = tex(d.texBase), tn = tex(d.texNormal), tms = tex(d.texMetalSuave), tao = tex(d.texAO);
        // Los colores vienen de Blender en espacio lineal; los materiales de Unity esperan sRGB.
        Color col = new Color(d.color[0], d.color[1], d.color[2]).gamma;
        col.a = d.transparente ? 0.35f : 1f;

        if (tipo == 1)
        {
            mat.SetColor("_BaseColor", col);
            if (tb) mat.SetTexture("_BaseMap", tb);
            if (tn) { mat.SetTexture("_BumpMap", tn); mat.EnableKeyword("_NORMALMAP"); }
            if (tms) { mat.SetTexture("_MetallicGlossMap", tms); mat.EnableKeyword("_METALLICSPECGLOSSMAP"); mat.SetFloat("_Smoothness", 1f); }
            else mat.SetFloat("_Smoothness", 1f - d.rugosidad);
            mat.SetFloat("_Metallic", d.metalico);
            if (tao) { mat.SetTexture("_OcclusionMap", tao); mat.EnableKeyword("_OCCLUSIONMAP"); }
        }
        else if (tipo == 2)
        {
            mat.SetColor("_BaseColor", col);
            if (tb) mat.SetTexture("_BaseColorMap", tb);
            if (tn) { mat.SetTexture("_NormalMap", tn); mat.EnableKeyword("_NORMALMAP"); }
            mat.SetFloat("_Smoothness", 1f - d.rugosidad);
            mat.SetFloat("_Metallic", d.metalico);
        }
        else
        {
            mat.SetColor("_Color", col);
            if (tb) mat.SetTexture("_MainTex", tb);
            if (tn) { mat.SetTexture("_BumpMap", tn); mat.EnableKeyword("_NORMALMAP"); }
            if (tms) { mat.SetTexture("_MetallicGlossMap", tms); mat.EnableKeyword("_METALLICGLOSSMAP"); mat.SetFloat("_GlossMapScale", 1f); }
            else mat.SetFloat("_Glossiness", 1f - d.rugosidad);
            mat.SetFloat("_Metallic", d.metalico);
            if (tao) mat.SetTexture("_OcclusionMap", tao);
        }

        if (d.emision != null && d.emision.Length == 3 && d.emision.Sum() > 0.01f)
        {
            var e = new Color(d.emision[0], d.emision[1], d.emision[2]);
            mat.SetColor(tipo == 2 ? "_EmissiveColor" : "_EmissionColor", e);
            if (tb && tipo != 2) mat.SetTexture("_EmissionMap", tb);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        if (d.transparente) HacerTransparente(mat, tipo);

        if (nuevo) AssetDatabase.CreateAsset(mat, ruta);
        else EditorUtility.SetDirty(mat);
        return mat;
    }

    static void HacerTransparente(Material m, int tipo)
    {
        if (tipo == 1)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_Cull", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.SetShaderPassEnabled("ShadowCaster", false);
            m.renderQueue = (int)RenderQueue.Transparent;
        }
        else if (tipo == 0)
        {
            m.SetFloat("_Mode", 3f);
            m.SetFloat("_SrcBlend", (float)BlendMode.One);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHABLEND_ON");
            m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)RenderQueue.Transparent;
        }
        else
        {
            Debug.LogWarning("HDRP: pon el material " + m.name + " en Surface Type = Transparent desde el inspector.");
        }
    }

    static string NombreArchivo(string n)
    {
        foreach (char c in Path.GetInvalidFileNameChars()) n = n.Replace(c, '_');
        return n;
    }

    // ---------------------------------------------------------------- 4
    [MenuItem("Fragmentos de Culpa/4. Crear hospital en la escena")]
    static void CrearEnEscena()
    {
        string ruta = BuscarFbx();
        if (ruta == null) return;
        var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        var raiz = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
        PrefabUtility.UnpackPrefabInstance(raiz, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        raiz.name = NombreFbx;
        Undo.RegisterCreatedObjectUndo(raiz, "Crear hospital");

        int capaPuertas = CrearCapa("Puertas");
        var contLuces = new GameObject("Luces_Generadas").transform;
        contLuces.SetParent(raiz.transform, false);

        var todos = raiz.GetComponentsInChildren<Transform>(true);
        var dinamicos = new HashSet<Transform> { contLuces };
        int nCol = 0, nPuertas = 0, nLlaves = 0, nLuces = 0;
        foreach (var t in todos)
        {
            string n = t.name;
            if (n.StartsWith("COL_"))
            {
                ConvertirEnColision(t.gameObject);
                nCol++;
            }
            else if (EsRaizDePuerta(t))
            {
                ConfigurarPuerta(t, capaPuertas, raiz.transform.position);
                foreach (var h in t.GetComponentsInChildren<Transform>(true)) dinamicos.Add(h);
                nPuertas++;
            }
            else if (n.StartsWith("Llave_"))
            {
                ConfigurarLlave(t.gameObject);
                dinamicos.Add(t);
                nLlaves++;
            }
        }
        foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(true))
            if (CrearLuz(r, contLuces)) nLuces++;

        var salida = BuscarHijo(raiz.transform, "Salida_Principal");
        if (salida)
        {
            var bc = salida.gameObject.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.center = new Vector3(0f, 1.5f, 0f);
            bc.size = new Vector3(5f, 3f, 5f);
            salida.gameObject.AddComponent<ZonaSalida>();
            dinamicos.Add(salida);
        }

        foreach (var t in todos)
            if (t && !dinamicos.Contains(t) && !t.name.StartsWith("COL_"))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, FlagsEstaticos());

        ColocarPersonajes(raiz.transform);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = raiz;
        EditorUtility.DisplayDialog("Hospital",
            "Hospital creado:\n• " + nCol + " colisiones (MeshCollider, sin render)\n• " + nPuertas + " puertas con script Puerta (capa \"Puertas\")\n• " +
            nLlaves + " llaves\n• " + nLuces + " luces (todas parpadean cuando el monstruo se acerca)\n• Zona de salida en el porche\n\n" +
            "Falta: hornear el NavMesh excluyendo la capa \"Puertas\" (ver LEEME_Hospital).", "OK");
    }

    static bool EsRaizDePuerta(Transform t)
    {
        if (!t.name.StartsWith("Puerta_") || t.name.Contains("_Hoja_") || t.name.EndsWith("_Cadena")) return false;
        foreach (Transform c in t)
            if (c.name.Contains("_Hoja_")) return true;
        return false;
    }

    static void ConvertirEnColision(GameObject go)
    {
        var mf = go.GetComponent<MeshFilter>();
        if (mf && mf.sharedMesh)
        {
            var mc = go.GetComponent<MeshCollider>();
            if (!mc) mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
        }
        var mr = go.GetComponent<MeshRenderer>();
        if (mr) Object.DestroyImmediate(mr);
        if (mf) Object.DestroyImmediate(mf);
    }

    static void ConfigurarPuerta(Transform t, int capa, Vector3 centro)
    {
        var hojas = new List<Transform>();
        foreach (Transform c in t)
            if (c.name.Contains("_Hoja_")) hojas.Add(c);
        foreach (var h in hojas)
            if (!h.GetComponent<Collider>()) h.gameObject.AddComponent<BoxCollider>();

        var p = t.GetComponent<Puerta>();
        if (!p) p = t.gameObject.AddComponent<Puerta>();
        p.hojas = hojas.ToArray();
        p.referenciaApertura = centro;

        string clave = t.name.Substring("Puerta_".Length);
        ConfPuerta conf;
        if (ConfigPuertas.TryGetValue(clave, out conf))
        {
            p.aperturaInicial = conf.apertura;
            p.cerradaConLlave = conf.conLlave;
            p.llaveNecesaria = conf.llave;
            p.monstruoPuedeAbrir = conf.monstruoAbre;
        }
        var cadena = t.Find(t.name + "_Cadena");
        if (cadena) p.ocultarAlDesbloquear = new[] { cadena.gameObject };
        if (clave == "Salida") p.anguloMaximo = 85f;

        foreach (var h in t.GetComponentsInChildren<Transform>(true))
        {
            if (capa > 0) h.gameObject.layer = capa;
            GameObjectUtility.SetStaticEditorFlags(h.gameObject, 0);
        }
    }

    static void ConfigurarLlave(GameObject go)
    {
        var sc = go.GetComponent<SphereCollider>();
        if (!sc) sc = go.AddComponent<SphereCollider>();
        sc.radius = 0.15f;
        var ll = go.GetComponent<Llave>();
        if (!ll) ll = go.AddComponent<Llave>();
        ll.id = go.name.Substring("Llave_".Length).ToLowerInvariant();
        string visible;
        ll.nombreVisible = NombresLlaves.TryGetValue(ll.id, out visible) ? visible : "Llave";
        GameObjectUtility.SetStaticEditorFlags(go, 0);
    }

    static bool CrearLuz(MeshRenderer r, Transform contenedor)
    {
        string n = r.name;
        bool emergencia = n.Contains("Luz_emergencia");
        bool lampara = n.Contains("Luminaria") || n.Contains("Lampara_interior");
        if (!emergencia && !lampara) return false;
        if (n.Contains("_Apagada")) return false;
        bool parpadeo = n.Contains("_Parpadeo");
        string mats = string.Join(",", r.sharedMaterials.Where(m => m).Select(m => m.name).ToArray());
        if (mats.Contains("apagado") && !parpadeo) return false;

        var go = new GameObject("Luz_" + n);
        go.transform.SetParent(contenedor, false);
        var l = go.AddComponent<Light>();
        Vector3 c = r.bounds.center;
        if (emergencia)
        {
            go.transform.position = c + Vector3.down * 0.15f;
            l.type = LightType.Point;
            l.color = new Color(1f, 0.16f, 0.08f);
            l.range = 7f;
            l.intensity = 1.6f;
        }
        else
        {
            bool fria = mats.Contains("frio") || mats.Contains("apagado");
            go.transform.position = c + Vector3.down * 0.25f;
            go.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            l.type = LightType.Spot;
            l.spotAngle = 125f;
            l.range = 11f;
            l.intensity = fria ? 1.8f : 2.2f;
            l.color = fria ? new Color(0.72f, 0.84f, 1f) : new Color(1f, 0.8f, 0.55f);
        }
        l.shadows = parpadeo ? LightShadows.Soft : LightShadows.None;
        var lp = go.AddComponent<LuzParpadeante>();
        lp.lampara = r;
        if (!parpadeo)
        {
            lp.probabilidadApagon = 0f;
            lp.variacion = 0.03f;
        }
        return true;
    }

    static void ColocarPersonajes(Transform raiz)
    {
        var spawnJ = BuscarHijo(raiz, "Spawn_Jugador");
        var spawnM = BuscarHijo(raiz, "Spawn_Monstruo");
        var jugador = BuscarEnEscena<ObjetivoMonstruo>();
        var monstruo = BuscarEnEscena<MonstruoIA>();
        if (jugador)
        {
            if (!jugador.GetComponent<InteraccionJugador>())
                Undo.AddComponent<InteraccionJugador>(jugador.gameObject);
            if (spawnJ && EditorUtility.DisplayDialog("Hospital", "¿Mover al jugador al marcador Spawn_Jugador (vestíbulo, mirando hacia el atrio)?", "Sí", "No"))
            {
                Undo.RecordObject(jugador.transform, "Mover jugador");
                jugador.transform.position = spawnJ.position;
                Vector3 dir = raiz.position - spawnJ.position;
                dir.y = 0f;
                jugador.transform.rotation = Quaternion.LookRotation(dir);
            }
        }
        if (monstruo && spawnM && EditorUtility.DisplayDialog("Hospital", "¿Mover al monstruo al marcador Spawn_Monstruo (Habitación 204)?", "Sí", "No"))
        {
            Undo.RecordObject(monstruo.transform, "Mover monstruo");
            monstruo.transform.position = spawnM.position;
        }
    }

    // ---------------------------------------------------------------- 5
    [MenuItem("Fragmentos de Culpa/5. Ambiente de terror (niebla y luz de luna)")]
    static void Ambiente()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.045f;
        RenderSettings.fogColor = new Color(0.015f, 0.017f, 0.022f);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.03f, 0.034f, 0.045f);
        RenderSettings.reflectionIntensity = 0.35f;

        var luces = EnEscena<Light>();
        var luna = luces.FirstOrDefault(x => x.type == LightType.Directional);
        if (!luna)
        {
            var go = new GameObject("Luna");
            luna = go.AddComponent<Light>();
            luna.type = LightType.Directional;
            Undo.RegisterCreatedObjectUndo(go, "Luna");
        }
        else Undo.RecordObject(luna, "Luna");
        luna.intensity = 0.12f;
        luna.color = new Color(0.55f, 0.65f, 1f);
        luna.shadows = LightShadows.Soft;
        luna.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
        RenderSettings.sun = luna;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Hospital", "Niebla oscura, luz ambiental baja y luna azulada aplicadas.\n(En HDRP la niebla se hace con un Volume.)", "OK");
    }

    // ---------------------------------------------------------------- utilidades
    static string BuscarFbx()
    {
        string ruta = Selection.activeObject ? AssetDatabase.GetAssetPath(Selection.activeObject) : "";
        if (!(AssetImporter.GetAtPath(ruta) is ModelImporter))
        {
            var guid = AssetDatabase.FindAssets(NombreFbx + " t:Model").FirstOrDefault();
            ruta = guid != null ? AssetDatabase.GUIDToAssetPath(guid) : null;
        }
        if (ruta == null)
            EditorUtility.DisplayDialog("Hospital", "No encontré " + NombreFbx + ".fbx en el proyecto. Arrastra la carpeta Hospital_FragmentosDeCulpa a Assets.", "OK");
        return ruta;
    }

    static Transform BuscarHijo(Transform raiz, string nombre)
    {
        foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
            if (t.name == nombre) return t;
        return null;
    }

    // Recorre la escena abierta en vez de usar FindObjectOfType/FindFirstObjectByType,
    // que Unity va marcando como obsoletos según la versión.
    static T[] EnEscena<T>() where T : Component
    {
        return SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();
    }

    static T BuscarEnEscena<T>() where T : Component
    {
        return EnEscena<T>().FirstOrDefault();
    }

    static StaticEditorFlags FlagsEstaticos()
    {
#pragma warning disable 618
        var f = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic |
                StaticEditorFlags.ReflectionProbeStatic;
#if UNITY_2019_2_OR_NEWER
        f |= StaticEditorFlags.ContributeGI;
#else
        f |= StaticEditorFlags.LightmapStatic;
#endif
#if !UNITY_2022_2_OR_NEWER
        f |= StaticEditorFlags.NavigationStatic | StaticEditorFlags.OffMeshLinkGeneration;
#endif
#pragma warning restore 618
        return f;
    }

    static int CrearCapa(string nombre)
    {
        int existente = LayerMask.NameToLayer(nombre);
        if (existente >= 0) return existente;
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var capas = tm.FindProperty("layers");
        for (int i = 8; i < capas.arraySize; i++)
        {
            var p = capas.GetArrayElementAtIndex(i);
            if (!string.IsNullOrEmpty(p.stringValue)) continue;
            p.stringValue = nombre;
            tm.ApplyModifiedProperties();
            return i;
        }
        Debug.LogWarning("No hay capas libres para \"" + nombre + "\"; las puertas quedan en Default.");
        return 0;
    }
}
