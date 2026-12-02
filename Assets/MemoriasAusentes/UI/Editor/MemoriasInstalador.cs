using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Linq;
public static class MemoriasInstalador {
 [MenuItem("Memorias Ausentes/Crear escena de inicio")]
 static void Crear(){if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;const string path="Assets/MemoriasAusentes/MenuPrincipal.unity";if(System.IO.File.Exists(path)){EditorSceneManager.OpenScene(path);return;}var s=EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Single);var g=new GameObject("Menu Memorias Ausentes");g.AddComponent<MemoriasMenu>().menuPrincipal=true;var cam=Camera.main;if(cam!=null){cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.06f,.08f,.09f);}EditorSceneManager.SaveScene(s,path);EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)}.Concat(EditorBuildSettings.scenes.Where(x=>x.path!=path)).ToArray();Selection.activeGameObject=g;}
 [MenuItem("Memorias Ausentes/Agregar pausa a escena actual")]
 static void Pausa(){if(Object.FindObjectOfType<MemoriasMenu>()!=null){EditorUtility.DisplayDialog("Memorias Ausentes","Ya existe un controlador en esta escena.","OK");return;}var g=new GameObject("Menu de pausa");Undo.RegisterCreatedObjectUndo(g,"Agregar pausa");g.AddComponent<MemoriasMenu>();Selection.activeGameObject=g;EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());}
}
