using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;

public static class ConfigurarMonstruo
{
    static readonly string[] Bucles = { "Idle", "Caminar", "Correr", "Correr_Bestia", "Correr_Arana", "Arrastrarse" };

    [MenuItem("Fragmentos de Culpa/1. Configurar FBX del monstruo")]
    static void Configurar()
    {
        string ruta = AssetDatabase.GetAssetPath(Selection.activeObject);
        ModelImporter imp = AssetImporter.GetAtPath(ruta) as ModelImporter;
        if (imp == null)
        {
            EditorUtility.DisplayDialog("Monstruo", "Selecciona Monstruo_Unity.fbx en la ventana Project y vuelve a intentarlo.", "OK");
            return;
        }

        imp.animationType = ModelImporterAnimationType.Generic;
        imp.importAnimation = true;
        ModelImporterClipAnimation[] clips = imp.defaultClipAnimations;
        foreach (ModelImporterClipAnimation c in clips)
        {
            string nombre = c.takeName.Contains("|") ? c.takeName.Substring(c.takeName.LastIndexOf('|') + 1) : c.takeName;
            bool bucle = Bucles.Contains(nombre);
            c.name = nombre;
            c.loopTime = bucle;
            c.loopPose = false;
            // El último fotograma de los bucles repite el primero; se quita para que no haya saltito.
            if (bucle && c.lastFrame - c.firstFrame > 2f) c.lastFrame -= 1f;
        }
        imp.clipAnimations = clips;
        imp.SaveAndReimport();

        AnimationClip[] anims = AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<AnimationClip>()
            .Where(a => !a.name.StartsWith("__preview__")).ToArray();
        string rutaCtrl = RutaController(ruta);
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(rutaCtrl);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState inicial = null;
        foreach (AnimationClip a in anims)
        {
            AnimatorState st = sm.AddState(a.name);
            st.motion = a;
            if (a.name == "Idle") inicial = st;
        }
        if (inicial != null) sm.defaultState = inicial;
        AssetDatabase.SaveAssets();
        EditorGUIUtility.PingObject(ctrl);
        EditorUtility.DisplayDialog("Monstruo",
            "Listo:\n• Rig en Generic\n• " + anims.Length + " clips (los de bucle con Loop Time)\n• Animator creado en:\n" + rutaCtrl, "OK");
    }

    [MenuItem("Fragmentos de Culpa/2. Crear monstruo en la escena")]
    static void CrearEnEscena()
    {
        string ruta = AssetDatabase.GetAssetPath(Selection.activeObject);
        GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(RutaController(ruta));
        if (modelo == null || ctrl == null)
        {
            EditorUtility.DisplayDialog("Monstruo", "Selecciona Monstruo_Unity.fbx y primero usa \"1. Configurar FBX del monstruo\".", "OK");
            return;
        }

        GameObject raiz = new GameObject("Monstruo");
        GameObject cuerpo = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
        cuerpo.transform.SetParent(raiz.transform, false);

        Animator anim = cuerpo.GetComponent<Animator>();
        if (!anim) anim = cuerpo.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        NavMeshAgent agente = raiz.AddComponent<NavMeshAgent>();
        agente.radius = 0.45f;
        agente.height = 2.4f;
        agente.stoppingDistance = 0.2f;
        agente.autoBraking = true;

        MonstruoIA ia = raiz.AddComponent<MonstruoIA>();
        ia.animator = anim;

        if (SceneView.lastActiveSceneView != null)
            raiz.transform.position = SceneView.lastActiveSceneView.pivot;
        Undo.RegisterCreatedObjectUndo(raiz, "Crear monstruo");
        Selection.activeGameObject = raiz;
    }

    [MenuItem("Fragmentos de Culpa/1. Configurar FBX del monstruo", true)]
    [MenuItem("Fragmentos de Culpa/2. Crear monstruo en la escena", true)]
    static bool EsFbx()
    {
        return Selection.activeObject != null && AssetDatabase.GetAssetPath(Selection.activeObject).ToLower().EndsWith(".fbx");
    }

    static string RutaController(string rutaFbx)
    {
        return System.IO.Path.ChangeExtension(rutaFbx, null) + "_Animator.controller";
    }
}
