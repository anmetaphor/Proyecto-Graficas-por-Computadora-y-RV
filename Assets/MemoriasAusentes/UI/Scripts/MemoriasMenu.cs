using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif
public class MemoriasMenu : MonoBehaviour {
 public bool menuPrincipal;
 public string primeraEscena="Casa", escenaMenu="MenuPrincipal";
 [TextArea(3,12)] public string creditos="Desarrollo y diseño\nEquipo de Memorias Ausentes\n\nModelado y ambientación\nEquipo del proyecto\n\nAgradecimientos especiales\nGracias por jugar";
 public Behaviour[] controlesJugador;
 public static float Sensibilidad => PlayerPrefs.GetFloat("MA_sens",1f);
 Canvas canvas; RectTransform root; Font font; bool pausa; string pantalla; bool[] estados; float tiempoAnterior=1; CursorLockMode bloqueo; bool cursorAnterior;
 Color marfil=new Color32(218,204,175,255), oscuro=new Color32(13,17,19,255), borde=new Color32(112,96,74,255);
 void Start(){
 #if UNITY_2022_2_OR_NEWER
 font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
 #else
 font=Resources.GetBuiltinResource<Font>("Arial.ttf");
 #endif
 AudioListener.volume=PlayerPrefs.GetFloat("MA_vol",0.8f); QualitySettings.SetQualityLevel(Mathf.Clamp(PlayerPrefs.GetInt("MA_quality",QualitySettings.GetQualityLevel()),0,QualitySettings.names.Length-1)); Screen.fullScreen=PlayerPrefs.GetInt("MA_full",Screen.fullScreen?1:0)==1;
 if(FindObjectOfType<EventSystem>()==null){var e=new GameObject("EventSystem",typeof(EventSystem));
 #if ENABLE_INPUT_SYSTEM
 e.AddComponent<InputSystemUIInputModule>();
 #else
 e.AddComponent<StandaloneInputModule>();
 #endif
 }
 var g=new GameObject("Memorias UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)); g.transform.SetParent(transform,false); canvas=g.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=100; var s=g.GetComponent<CanvasScaler>(); s.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;s.referenceResolution=new Vector2(1920,1080);s.matchWidthOrHeight=.5f; root=g.GetComponent<RectTransform>();
 if(menuPrincipal){Time.timeScale=1;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;Inicio();}else g.SetActive(false);
 }
 void Update(){bool esc=false;
 #if ENABLE_INPUT_SYSTEM
 esc=Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame;
 #else
 esc=Input.GetKeyDown(KeyCode.Escape);
 #endif
 if(!esc)return; if(menuPrincipal){if(pantalla!="inicio")Inicio();}else if(!pausa)Pausar();else if(pantalla=="pausa")Reanudar();else Pausa(); }
 RectTransform Rect(string n,Transform p,Vector2 pos,Vector2 size){var g=new GameObject(n,typeof(RectTransform));var r=g.GetComponent<RectTransform>();r.SetParent(p,false);r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.sizeDelta=size;r.anchoredPosition=pos;return r;}
 Image Img(RectTransform r,Color c){var i=r.gameObject.AddComponent<Image>();i.color=c;return i;}
 Text Txt(Transform p,string t,float x,float y,float w,float h,int size){var r=Rect("Texto",p,new Vector2(x,y),new Vector2(w,h));var a=r.gameObject.AddComponent<Text>();a.font=font;a.text=t;a.fontSize=size;a.color=marfil;a.alignment=TextAnchor.MiddleCenter;a.raycastTarget=false;return a;}
 void Btn(string t,float x,float y,UnityEngine.Events.UnityAction action){var r=Rect(t,root,new Vector2(x,y),new Vector2(560,64));var im=Img(r,new Color32(35,39,39,240));var b=r.gameObject.AddComponent<Button>();b.targetGraphic=im;var c=b.colors;c.normalColor=Color.white;c.highlightedColor=new Color32(190,160,115,255);c.selectedColor=c.highlightedColor;c.pressedColor=new Color32(140,65,65,255);b.colors=c;b.onClick.AddListener(action);Txt(r,t,0,0,550,60,28);}
 void Base(string id,string title){pantalla=id;foreach(Transform c in root){c.gameObject.SetActive(false);Destroy(c.gameObject);}var bg=Rect("Fondo",root,Vector2.zero,Vector2.zero);bg.anchorMin=Vector2.zero;bg.anchorMax=Vector2.one;Img(bg,menuPrincipal?new Color(0.035f,.05f,.055f,.88f):new Color(0,0,0,.82f));var panel=Rect("Marco",root,Vector2.zero,new Vector2(850,920));Img(panel,new Color(oscuro.r,oscuro.g,oscuro.b,.85f));Txt(root,"MEMORIAS AUSENTES",0,390,830,85,52);Img(Rect("Linea",root,new Vector2(0,335),new Vector2(650,2)),borde);Txt(root,title,0,275,780,70,38);}
 void Inicio(){Base("inicio","MENÚ PRINCIPAL");Btn("Nueva partida",0,155,()=>Cargar(primeraEscena));Btn("Configuración",0,65,Config);Btn("Créditos",0,-25,Creditos);Btn("Salir",0,-115,()=>Confirmar(false));}
 void Pausar(){pausa=true;tiempoAnterior=Time.timeScale;bloqueo=Cursor.lockState;cursorAnterior=Cursor.visible;Time.timeScale=0;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;estados=new bool[controlesJugador==null?0:controlesJugador.Length];for(int i=0;i<estados.Length;i++)if(controlesJugador[i]!=null && controlesJugador[i]!=this){estados[i]=controlesJugador[i].enabled;controlesJugador[i].enabled=false;}canvas.gameObject.SetActive(true);Pausa();}
 void Pausa(){Base("pausa","PAUSA");Btn("Reanudar",0,155,Reanudar);Btn("Configuración",0,65,Config);Btn("Volver al menú principal",0,-25,()=>Confirmar(true));Btn("Salir al escritorio",0,-115,()=>Confirmar(false));}
 void Reanudar(){pausa=false;canvas.gameObject.SetActive(false);Time.timeScale=tiempoAnterior;Cursor.lockState=bloqueo;Cursor.visible=cursorAnterior;for(int i=0;i<estados.Length;i++)if(controlesJugador[i]!=null && controlesJugador[i]!=this)controlesJugador[i].enabled=estados[i];}
 void Volver(){if(menuPrincipal)Inicio();else Pausa();}
 void Creditos(){Base("creditos","CRÉDITOS");Txt(root,creditos,0,-10,730,460,28);Btn("Volver",0,-330,Inicio);}
 void Confirmar(bool volver){Base("confirmar",volver?"¿Abandonar la partida?":"¿Salir del juego?");Txt(root,"El progreso no guardado se perderá.",0,100,750,60,25);Btn("Confirmar",0,0,()=>{if(volver)Cargar(escenaMenu);else Application.Quit();});Btn("Cancelar",0,-90,Volver);}
 void Cargar(string escena){if(!Application.CanStreamedLevelBeLoaded(escena)){Base("error","ESCENA NO DISPONIBLE");Txt(root,"Agrega la escena '"+escena+"' a la lista de escenas del build.",0,60,750,130,26);Btn("Volver",0,-130,Volver);return;}Time.timeScale=1;SceneManager.LoadScene(escena);}
 void Barra(string nombre,float y,float min,float max,float val,UnityEngine.Events.UnityAction<float> change){Txt(root,nombre,-175,y,300,60,25);var r=Rect(nombre,root,new Vector2(160,y),new Vector2(300,34));var sl=r.gameObject.AddComponent<Slider>();var track=Rect("Track",r,Vector2.zero,new Vector2(280,8));Img(track,borde);var area=Rect("Handle area",r,Vector2.zero,new Vector2(280,34));var handle=Rect("Handle",area,Vector2.zero,new Vector2(24,34));var hi=Img(handle,marfil);sl.handleRect=handle;sl.targetGraphic=hi;sl.minValue=min;sl.maxValue=max;sl.value=val;var label=Txt(root,val.ToString("0.00"),345,y,70,50,20);sl.onValueChanged.AddListener(v=>{label.text=v.ToString("0.00");change(v);PlayerPrefs.Save();});}
 void Config(){Base("config","CONFIGURACIÓN");Barra("Volumen general",170,0,1,AudioListener.volume,v=>{AudioListener.volume=v;PlayerPrefs.SetFloat("MA_vol",v);});Barra("Sensibilidad",85,.25f,3,Sensibilidad,v=>PlayerPrefs.SetFloat("MA_sens",v));Btn("Calidad: "+QualitySettings.names[QualitySettings.GetQualityLevel()],0,-10,()=>{int q=(QualitySettings.GetQualityLevel()+1)%QualitySettings.names.Length;QualitySettings.SetQualityLevel(q);PlayerPrefs.SetInt("MA_quality",q);PlayerPrefs.Save();Config();});Btn("Pantalla completa: "+(Screen.fullScreen?"Sí":"No"),0,-100,()=>{bool f=PlayerPrefs.GetInt("MA_full",Screen.fullScreen?1:0)==0;Screen.fullScreen=f;PlayerPrefs.SetInt("MA_full",f?1:0);PlayerPrefs.Save();Config();});Btn("Volver",0,-260,Volver);}
}
