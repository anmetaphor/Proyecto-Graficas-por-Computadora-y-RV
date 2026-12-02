# Hospital – Fragmentos de Culpa (v3)

## Qué cambió en el .blend
- **Puertas rehechas (07_Puertas).** Los vanos medían 4.1 × 6 m, así que cada uno lleva ahora un relleno de muro, un marco metálico con ventanilla arriba y hojas de tamaño humano: 1.30 × 2.50 m (sencillas) y 2.10 × 2.60 m (dobles). Caben el jugador y el monstruo (2.4 m).
  - Cada hoja tiene su **origen en la bisagra**.
  - Jerarquía: `Puerta_<Piso>_<Cuarto>` (raíz) → `_Hoja_A` / `_Hoja_B`.
  - Detalles de las hojas: manijas, placas de patada, bisagras y vidrio.
  - Salida: doble puerta metálica con barra antipánico, cadena y candado.
- **Se quitó lo roto del script V2:**
  - Puertas duplicadas que giraban desde su centro y atravesaban los muros.
  - Sillas de ruedas sobre el techo o bajo el piso.
  - Sangre vertical y muebles flotando.
  - La puerta gigante de 6 m de la salida.
- **12_Ambientacion_Terror:**
  - Sillas de ruedas bien hechas (una volcada), portasueros y una camilla abandonada.
  - Rastro de sangre arrastrada hacia la 204, marcas de garras en el suelo (sus brazos arrastrando) y escritura en la pared de la 204.
  - Espejo roto en el baño, escombros, papeles y una silla volcada en Terapia.
  - Vidrios rotos del tragaluz en el atrio.
- **Otras mejoras:**
  - Pasamanos en los pasillos.
  - Tragaluz de vidrio con estructura sobre el atrio.
  - Porche con escalones y terreno afuera de la salida (antes era vacío).
  - Letreros bajados a altura legible.
- **Marcadores corregidos.** `Spawn_Jugador` estaba encima de la salida; ahora está en el vestíbulo. `Spawn_Monstruo` está dentro de la 204, y las notas quedaron sobre sus papeles.
- **Colisiones nuevas** en `11_Colisiones` (prefijo `COL_`).
- **Luces:**
  - Algunas se renombraron con `_Parpadeo` (parpadean en Unity).
  - Otras se apagaron (`_Apagada`).

## Instalación en Unity
Necesitas también el paquete **IA_Monstruo**, porque las puertas y las luces reaccionan al monstruo.

1. Arrastra la carpeta `Hospital_FragmentosDeCulpa` completa a `Assets`.
2. Menú **Fragmentos de Culpa → 3. Configurar FBX y materiales del hospital**.
   - Crea los materiales (Built-in, URP o HDRP, lo detecta solo) con sus texturas.
   - Deja la escala en 1 unidad = 1 m.
3. Menú **4. Crear hospital en la escena**.
   - Los `COL_` se vuelven MeshCollider invisibles.
   - Las puertas reciben el script `Puerta`, en la capa "Puertas".
   - Las llaves se vuelven recogibles.
   - Se crean luces en cada lámpara.
   - Se crea la zona de salida.
   - Si hay jugador y monstruo en la escena, ofrece moverlos a sus marcadores y le pone `InteraccionJugador` al jugador.
4. (Opcional) Menú **5. Ambiente de terror**: niebla oscura y luz de luna.
5. **NavMesh:** hornéalo **sin la capa "Puertas"**.
   - Con NavMeshSurface: Include Layers sin "Puertas" y Use Geometry = Physics Colliders.
   - Con la ventana Navigation vieja no hay que hacer nada, porque las puertas no son estáticas.

## Cómo funcionan las puertas
- El jugador abre o cierra con **E** (InteraccionJugador). La puerta siempre gira **alejándose de quien la abre**.
- **Ruido:**
  - Si el jugador va corriendo, la puerta azota y hace mucho ruido (`ruidoPortazo`).
  - Si va agachado, casi no hace ruido.
  - Ese ruido le llega a la IA del monstruo.
- El **monstruo** las abre solo al acercarse (de golpe si te está persiguiendo).
  - Las puertas con llave lo bloquean: en el NavMesh se recortan con NavMeshObstacle.
  - Por eso la Dirección es un cuarto seguro mientras siga cerrada.
- **Estado inicial** (se cambia en el inspector o en la tabla de `ConfigurarHospital.cs`):

| Puerta | Estado |
|---|---|
| Salida | cerrada con cadena, llave `salida`; el monstruo no la abre |
| P1_Direccion | cerrada con llave `direccion` |
| P1_Vestibulo | abierta 75° |
| P1_Archivos | 40° |
| P2_Banos | 30° |
| P2_Habitacion201 | 60° |
| P2_Habitacion203 | 25° |
| P2_Habitacion204 | entreabierta 18° |
| Las demás | cerradas sin llave |

- **Llaves (propuesta de recorrido):**
  - `Llave_direccion` está en el piso de la Hab. 204, junto a la cama (donde aparece el monstruo).
  - `Llave_salida` está en el escritorio de Dirección.
  - Así se juega en 3 pasos: el jugador ve la salida encadenada → sube a la 204 → baja a Dirección → escapa.
- `ZonaSalida.alEscapar` se dispara al pisar el porche; ahí conectan su pantalla final.

## Sonidos que conviene que Fer agregue
- **Puerta:**
  - abrir (2–3 variantes)
  - cerrar / clic
  - portazo
  - cerrada (manija trabada)
  - desbloquear (llave + cadena)
- **Otros:**
  - recoger llave
  - zumbido de fluorescente (opcional, en `LuzParpadeante.zumbido`)

## Ajustes útiles
| Script | Campo | Para qué |
|---|---|---|
| Puerta | anguloMaximo / velocidadNormal / velocidadPortazo | qué tanto y qué tan rápido abre |
| Puerta | distanciaMonstruo | a qué distancia la abre el monstruo |
| Puerta | ruidoAbrir / ruidoPortazo / ruidoAgachado | radios de ruido para la IA |
| InteraccionJugador | distancia / tecla | alcance para interactuar |
| LuzParpadeante | probabilidadApagon / distanciaMonstruo | cuánto parpadea; a qué distancia del monstruo se vuelve loca |
