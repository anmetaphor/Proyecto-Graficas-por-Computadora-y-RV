# Fragmentos de Culpa – todo el código junto (revisado)

## Cómo instalarlo (importante)
**Sobrescriban** cada archivo donde ya lo tienen, sin crear copias. Por ejemplo, abran su `PlayerMovement.cs` y peguen el contenido nuevo, o reemplácenlo desde el explorador de Windows.

No arrastren esta carpeta completa a `Assets` como una carpeta nueva. Si quedan dos `PlayerMovement.cs`, Unity marca el error CS0101 (clase duplicada).

Al reemplazar el archivo, Unity conserva las referencias del inspector, porque el `.meta` sigue siendo el mismo.

| Carpeta del zip | Dónde va en el proyecto |
|---|---|
| `Jugador/` | Donde tengan sus scripts del jugador |
| `IA_Monstruo/` | `Assets/IA_Monstruo/` |
| `Hospital_FragmentosDeCulpa/` | `Assets/Hospital_FragmentosDeCulpa/` (solo código; el FBX y las texturas no cambian) |

## Qué se revisó y corrigió

### FirstPersonLook
- **Error principal.** El mouse se multiplicaba por `Time.deltaTime`. El mouse ya da el movimiento de cada cuadro, así que con más FPS la cámara giraba **más lento**: a 30 fps se sentía el doble de rápida que a 60. Ahora es igual a cualquier FPS.
- `mouseSensitivity` (300) se reemplazó por **`sensitivity`** (2.5). El 300 de antes equivalía a ~5 jugando a 60 fps, así que ajústenlo entre 2 y 5 a su gusto.
- **Cursor:** si el cursor se libera (Esc en el editor), la cámara deja de girar y se vuelve a bloquear al hacer clic. No se bloquea si el clic es sobre un botón del menú.
- **Al reactivarse** (al volver de 3ra persona) toma la rotación actual y ya no "brinca".
- **Captura:** se pausa mientras el monstruo te atrapa, para que la animación de susto controle la cámara.
- Se agregaron `invertY` y `verticalLimit`.

### PlayerMovement
- **Un solo `controller.Move` por cuadro.** Antes eran dos, lo que hace menos confiable el `isGrounded`.
- **Diagonal:** el input en diagonal daba 1.41 al Animator ("Speed"), lo que podía activar la animación de correr caminando en diagonal. Ahora se limita a 1.
- **Agacharse (Ctrl)**, que antes no existía:
  - Baja el CharacterController y la cámara.
  - No te deja pararte si tienes algo encima.
  - Le avisa a la IA (`ObjetivoMonstruo.agachado`): haces menos ruido y eres menos visible.
  - Bool opcional `IsCrouching` en el Animator.
- **Aceleración suave**, en vez de pasar de 0 a 5.5 m/s instantáneamente.
- **Stamina:** se recupera después de `staminaRegenDelay` segundos sin correr. El umbral de 20 para volver a correr se puede ajustar (`exhaustedRecoverAt`).
- **Pasos con sonido:** `footstepSource`, `walkFootsteps` y `runFootsteps`, con clips cortos de un solo paso.
- **Caídas:** al caer desde alto hace ruido que el monstruo oye.
- **Captura:** si te atrapan, se bloquea el control.
- Expone `Stamina`, `IsExhausted`, `IsCrouching` e `IsRunning` para su UI.

### CameraManager
- **Comprobaciones de `null`:** antes, si faltaba asignar una cámara, salía un NullReferenceException.
- **Captura:** si el monstruo te atrapa estando en 3ra persona, cambia solo a 1ra, porque la animación de susto está hecha para esa cámara. No deja cambiar de cámara durante la captura.
- **Modelo en 1ra persona:** `shadowOnlyInFirstPerson`. El modelo se vuelve invisible pero **sigue proyectando su sombra** (ves tu sombra en el piso) y no se apaga el Animator. Si prefieren lo de antes, desactívenlo.

### FlashlightController
- Se quitó un `using` que no se usaba.
- **Sincronía con la IA:** la linterna ahora avisa a la IA si está encendida. Con la linterna prendida el monstruo te ve más fácil; antes `linternaEncendida` nunca cambiaba.
- **Parpadeo con el monstruo:** parpadea **sola cuando el monstruo se acerca** y a menos de 5 m se apaga por instantes. `isFlickering` sigue funcionando para pruebas o eventos.
- **Sonido opcional de clic** al prender y apagar.
- **Captura:** durante la captura no se puede apagar.

### Scripts del monstruo y del hospital
- **ObjetivoMonstruo:** se agregaron `Atrapado` y el evento `AlCambiarCaptura` (los usan los scripts de arriba).
- **InteraccionJugador:**
  - Ahora también funciona en **3ra persona**, ignorando el collider del propio jugador.
  - Se desactiva mientras te atrapan.
- **Los errores de la consola:** ya quedaron corregidos (`InPrefab` y los `Find...` obsoletos).

## Cómo debe quedar armado el jugador
```
Jugador  (CharacterController, PlayerMovement, ObjetivoMonstruo, InteraccionJugador, CameraManager)
 ├─ CamaraPrimeraPersona  (Camera, tag MainCamera, AudioListener, FirstPersonLook → playerBody = Jugador)
 │   └─ Linterna  (Spot Light + FlashlightController → spotLight)
 ├─ CamaraTerceraPersona  (Camera, AudioListener, ThirdPersonOrbit)
 └─ ModeloBase  (Animator)
```
- **ObjetivoMonstruo:**
  - `cabeza` → CamaraPrimeraPersona.
  - `latido` y `respiracionAgitada`: un AudioSource cada uno, con sus audios.
- **MonstruoIA:**
  - `objetivo` → Jugador.
  - **`camaraJugador` → CamaraPrimeraPersona**. Asígnenla; así la animación de susto siempre usa esa cámara.
- **Linterna en 3ra persona:** si la linterna es hija de la cámara de 1ra persona, se apaga al cambiar a 3ra, porque esa cámara se desactiva. Si quieren linterna en 3ra persona, pónganla como hija del Jugador o de la mano del modelo.

## Los dos archivos de URP que mandaron
`UniversalAdditionalCameraData.cs` y `UniversalAdditionalLightData.cs` **no son de ustedes**. Son parte del paquete de Unity (URP) y viven en `Library/PackageCache`. **No hay que editarlos** ni copiarlos a Assets; Unity los reemplaza solo.

Revisé los dos y no tienen nada raro. Si la consola marca errores dentro de ellos:
1. Cierren Unity.
2. Borren la carpeta `Library/PackageCache` del proyecto.
3. Vuelvan a abrirlo; Unity descarga el paquete de nuevo.

Ojo: si alguien copió esos archivos a Assets, sí van a salir errores de clases duplicadas. En ese caso borren la copia de Assets.

## Falta
- `ThirdPersonOrbit.cs` no venía en lo que mandaron. CameraManager lo usa, así que debe seguir en el proyecto. Si quieren que lo revise, mándenlo.
- Los scripts usan el Input clásico (`Input.GetKey`, como ya lo hacían). En **Project Settings → Player → Active Input Handling** debe estar en "Input Manager (Old)" o en "Both".
