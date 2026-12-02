# IA del monstruo — Fragmentos de Culpa

## Qué hace

El monstruo funciona como una máquina de estados:

| Estado | Qué hace | Animación |
|---|---|---|
| Patrullar | Camina entre puntos (o deambula), se detiene y espera | Caminar / Idle |
| Investigar | Oyó algo o te vio de reojo: va a revisar | Caminar más rápido / Idle |
| Alerta | Te vio: truena el cuello y a veces grita | Gritar / Idle |
| Perseguir | Se tira al piso como araña y te persigue | Bajar_a_Arana → Correr_Arana |
| Buscar | Te perdió: se para y busca alrededor de donde te vio | Subir_de_Arana → Caminar / Idle |
| Atrapar | El susto: te voltea la cámara, se lanza, te muerde y corta a negro | Atrapar |

- **Vista:** tiene un cono de visión desde los ojos con un rayo que respeta paredes. No te detecta de golpe: se llena una barra de **sospecha** que sube más rápido si estás cerca, te mueves o traes la linterna prendida. Agachado se llena más lento, y si estás escondido no te ve.
- **Oído:** caminar, correr y los objetos que hagan ruido lo atraen. A través de paredes oye la mitad de lejos. Agachado casi no hace ruido.
- **Memoria:** después de perderte de vista sigue sabiendo dónde estás unos segundos. Así no se pierde con solo dar la vuelta a una esquina.
- **Velocidad sincronizada:** la velocidad del NavMeshAgent sale de cada clip y la animación se acelera o frena con la velocidad real, así los pies no patinan.
- **Sonidos en el momento exacto:** pasos, garras, rasguños y huesos suenan en la fase correcta de cada animación, sin tener que editar los clips. Funciona a cualquier fps.
- **Música dinámica:** `DirectorMusica` cambia entre suspenso, tensión y persecución según lo que hace el monstruo.
- **Latido y respiración del jugador:** suben cuando el monstruo está cerca o te persigue.

---

## Instalación

1. Copia la carpeta `IA_Monstruo` dentro de `Assets`.
2. Instala el paquete **AI Navigation** desde el Package Manager (Unity 2022 o más nuevo). En versiones viejas se usa la ventana *Navigation*.
3. Importa `Monstruo_Unity.fbx`, selecciónalo en la ventana Project y usa el menú **Fragmentos de Culpa → 1. Configurar FBX del monstruo**. Esto:
   - Pone el rig en *Generic*.
   - Nombra los clips sin el prefijo `Armature|` y activa *Loop Time* en los clips de bucle.
   - Crea el `Monstruo_Unity_Animator.controller` con todos los estados.
4. Con el FBX todavía seleccionado, usa **Fragmentos de Culpa → 2. Crear monstruo en la escena**. Crea un objeto `Monstruo` con NavMeshAgent, MonstruoIA y el Animator ya armado.
5. Hornea el NavMesh: agrega un **NavMeshSurface** al piso del nivel y dale *Bake*. Si quieres que no pase por lugares de menos de 2.4 m de alto, crea un Agent Type con *Height* 2.4 y *Radius* 0.45.
6. Al **jugador** (el objeto que se mueve, con su CharacterController) agrégale `ObjetivoMonstruo`:
   - **cabeza:** la cámara del jugador.
   - **desactivarAlSerAtrapado:** sus scripts de movimiento, de mirar con el mouse y de interacción. Se apagan durante el susto.
   - Desde su controlador, actualiza `agachado`, `escondido` y `linternaEncendida`:
     ```csharp
     objetivo.agachado = estaAgachado;
     objetivo.escondido = dentroDelLocker;
     ```
7. Pon unos objetos vacíos como **puntos de patrulla** y arrástralos a `puntosPatrulla`. Si no pones ninguno, deambula en un radio de 12 m.
8. En `alAtraparFin` conecta lo que pasa al morir; por ejemplo, recargar la escena. Al recargarse se quita la pantalla negra sola. Si en vez de recargar quieres seguir, llama `MonstruoIA.Reiniciar()`.
9. Crea un objeto vacío **Musica** con `DirectorMusica` y ponle sus audios.

### Ruido de objetos
Cualquier script puede hacer ruido para atraer al monstruo:
```csharp
ObjetivoMonstruo.HacerRuido(transform.position, 8f);
```
Por ejemplo una puerta que azota, una botella que se cae o un objeto que avienta el jugador. El número es el radio en metros.

---

## Dónde va cada audio

| Audio que tienen | Dónde va |
|---|---|
| caminar | MonstruoIA → `pasos` |
| correr | MonstruoIA → `garras`, porque son los golpecitos de la araña |
| gruñido | MonstruoIA → `grunidos` (suena al azar mientras patrulla o busca) |
| grito | MonstruoIA → `grito` (al detectarte y en el susto) |
| respiración del monstruo | MonstruoIA → `respiracion` (en bucle, se agita al perseguir) |
| respiración del personaje | ObjetivoMonstruo → `respiracionAgitada` (AudioSource 2D con el clip) |
| suspenso, tensión, persecución | DirectorMusica → `suspenso`, `tension`, `persecucion` |
| viento | DirectorMusica → `viento` |

Los que faltan y ya tienen lugar: `arrastre` (raspón de brazos en bucle), `rasgunos`, `huesos`, `golpeSusto`, `mordida` y el `latido` en ObjetivoMonstruo. Si un campo está vacío no pasa nada; ese sonido simplemente no suena.

---

## Ajustes útiles

| Campo | Valor inicial | Para qué |
|---|---|---|
| `multCaminar` | 1.8 | Patrulla más rápida o más lenta; la animación se ajusta sola |
| `multPersecucion` | 1.1 | Qué tan rápido te persigue (1 = 3.06 m/s como araña) |
| `modoPersecucion` | Arana | `Correr` o `CorrerBestia` si quieren que persiga arrastrando los brazos |
| `distanciaVista` / `anguloVista` | 18 m / 110° | Qué tan lejos y qué tan ancho ve |
| `segundosParaDetectar` | 1.2 | Más alto = más tiempo para esconderte antes de que te detecte |
| `memoria` | 4 s | Cuánto te sigue después de perderte de vista |
| `distanciaAtrapar` | 1.5 m | A qué distancia empieza el susto |
| `probabilidadGrito` | 0.7 | Qué tan seguido grita al verte (solo si estás a más de 7 m) |
| `areaAgachado` | vacío | Nombre de un área del NavMesh (ductos, pasillos bajos) donde usa Arrastrarse |

Para probar, selecciona el monstruo en la escena mientras juegas: se ve su cono de visión, su estado actual y su nivel de sospecha.

## Notas
- El monstruo no se mueve con la animación (sin *root motion*): lo mueve el NavMeshAgent con la velocidad de cada clip.
- Si tienen varios monstruos, cada uno funciona solo, y la música y el latido toman al más peligroso.
- Si la cámara se pelea con su script durante el susto, revisa que ese script esté en `desactivarAlSerAtrapado`.
