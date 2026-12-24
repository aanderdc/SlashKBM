# 🧩 Cómo Crear o Editar Plantillas de Juegos (`.ini`) en SlashKBM

Con **SlashKBM v2.0.0** no necesitas saber programar para añadir **cualquier juego Hack & Slash o de acción en PC** (como *God Hand*, *Darksiders*, *Hi-Fi RUSH*, *Soulstice*, *Ultra Age*, *Castlevania: Lords of Shadow*, *Wanted: Dead*, emuladores PCSX2/RPCS3, etc.).

Todo funciona con archivos `.ini` dentro de la carpeta **`profiles/`**. Tanto `SlashKBM.exe` como `SlashKBM.ahk` leen exactamente los mismos archivos.

---

## ⚡ Forma Súper Rápida (En 2 minutos, sin tocar código)

### Opción A: Desde la propia ventana de SlashKBM
1. Abre `SlashKBM.exe` y pulsa el botón morado **`+ Nuevo Juego`**.
2. Escribe el nombre del juego, el nombre del proceso `.exe` y los personajes separados por comas.
3. ¡Listo! SlashKBM crea el archivo `profiles/tu_juego.ini` y te permite reasignar teclas y añadir acciones desde la pestaña **Controles** y **Editor de Perfiles (.ini)**.

### Opción B: Copiando la plantilla con el Bloc de Notas
1. Abre la carpeta **`profiles/`**.
2. Copia el archivo **`_TEMPLATE.ini`** y renómbralo con el nombre de tu juego (por ejemplo, `darksiders.ini`).
   - ⚠️ **Importante:** Quita el guion bajo `_` del principio. Los archivos que empiezan por `_` son plantillas de ejemplo y SlashKBM los ignora.
3. Ábrelo con el Bloc de Notas, cambia los valores y guárdalo.
4. En SlashKBM pulsa **`Recargar .ini`** (ni siquiera hace falta reiniciar el programa).

---

## 🔍 Paso 1: ¿Cómo averiguo el nombre del proceso (`Processes=`) de mi juego?

1. Abre tu juego y pulsa **`Alt + Tab`** (o `Ctrl + Shift + Esc`) para abrir el **Administrador de tareas**.
2. Ve a la pestaña **Detalles** (o **Procesos** → haz clic derecho en el juego → *Ir a detalles*).
3. Mira la columna **Nombre**, por ejemplo: `Darksiders1.exe` o `Hi-Fi-RUSH.exe`.
4. En tu `.ini`, pon ese nombre **sin `.exe`** (puedes poner varios separados por coma si el juego tiene versión DX9/DX10 o remaster):
   ```ini
   Processes=DarksidersPC,Darksiders1
   ```

---

## 📖 Paso 2: Anatomía de una plantilla `.ini`

Un perfil tiene solo **4 bloques** muy claros:

### 1. `[Game]` — Datos del juego
```ini
[Game]
Id=darksiders
Name=Darksiders: Warmastered Edition
Author=TuNombre
Notes=Controls tuned for War | Controles ajustados para Guerra
Processes=darksiders1
EnableMouseCamera=false
HorizontalOnlyCamera=false
DefaultPreset=ActionKBM
DefaultCharacter=War
CameraKeys=Up,Down,Left,Right
```
- `Notes`: Puedes escribir `Texto en Inglés | Texto en Español` (o solo un idioma sin `|`).
- `EnableMouseCamera`: Pon `true` si el juego mueve la cámara con teclas de flecha (como DMC4/DMC3/Ninja Gaiden), o `false` si el juego ya tiene cámara nativa con el ratón (como Bayonetta, NieR o Darksiders).
- `HorizontalOnlyCamera`: Pon `true` si la cámara del juego solo gira en horizontal (izquierda/derecha).

### 2. `[Actions]` — Las habilidades reales del juego
Cada línea define una acción única de ese juego:
```ini
; Formato: ID_Interno = Nombre Inglés | Nombre Español | TeclaRealDelJuego
[Actions]
Sword=Chaoseater Sword | Espada Devoracaos | MouseLeft
Secondary=Secondary Weapon | Arma Secundaria | MouseRight
Dash=Dash / Dodge | Esquivar / Dash | LShift
Jump=Jump | Saltar | Space
LockOn=Lock-On | Fijar Objetivo | Tab
Wrath=Wrath Ability | Poder de Cólera | Q
ChaosForm=Chaos Form | Forma del Caos | V
```
- **ID_Interno**: Un identificador corto sin espacios (`Sword`, `Dash`, `PodFire`...).
- **TeclaRealDelJuego**: La tecla que el juego espera recibir según su propio menú de Opciones.

### 3. `[Preset.Nombre]` — Esquemas intercambiables con `F2`
Puedes crear **1, 2, 3 o los presets que quieras**:
```ini
[Preset.ActionKBM]
Label=Modern KBM | KBM Moderno
; Formato: ID_Interno = EntradaPrincipal, EntradaSecundaria
Sword=LMB,None
Secondary=RMB,None
Dash=Shift,Mouse5
Jump=Space,None
LockOn=Tab,MMB
Wrath=Mouse4,Q
ChaosForm=F,V
```
- Si no quieres entrada secundaria, pon `None`.

### 4. `[Character.Nombre]` — Personajes intercambiables con `F4`
Cada personaje puede tener sus propios trucos:
```ini
[Character.Nero]
Name=Nero
Hint=Charge Shot with 1 tap | Charge Shot con 1 toque
ToggleActions=Gun
```
Opciones especiales por personaje:
- **`ToggleActions=Gun,LockOn`**: Convierte cualquier acción (separadas por coma) en **Toggle Hold** (1 toque la mantiene pulsada sin cansarte el dedo; 2º toque la suelta). Ideal para *Charge Shot* de Nero, *Espadas Invocadas* de Vergil o el *Pod* en NieR:Automata.
- **`SwapActions=Melee:Gun`**: Intercambia los botones de dos acciones automáticamente al cambiar a ese personaje (como hace **Lady** en DMC4SE para disparar con Clic Izquierdo).
- **`ForcePreset=Classic`**: Fuerza un preset concreto al seleccionar ese personaje.
- **`Override.Dash=RMB,Shift`**: Cambia el botón de una acción concreta **solo** para ese personaje.

---

## ⌨️ Lista de nombres de teclas válidos (Alias amigables)

Puedes usar tanto los nombres largos como los atajos cortos:

| Botón físico | Nombres válidos en `.ini` |
|---|---|
| Clic Izquierdo | `LMB`, `MouseLeft`, `LButton` |
| Clic Derecho | `RMB`, `MouseRight`, `RButton` |
| Clic Central (Rueda) | `MMB`, `MouseMiddle`, `MButton` |
| Botón Lateral 4 (Atrás) | `Mouse4`, `Side4`, `MouseX1`, `XButton1` |
| Botón Lateral 5 (Adelante) | `Mouse5`, `Side5`, `MouseX2`, `XButton2` |
| Rueda Arriba / Abajo | `WheelUp` / `WheelDown` (o `MouseWheelUp` / `MouseWheelDown`) |
| Shift / Ctrl / Alt Izq | `Shift` (`LShift`), `Ctrl` (`LCtrl`), `Alt` (`LAlt`) |
| Letras y números | `A`-`Z`, `0`-`9` (o `D0`-`D9`), `Num0`-`Num9` |
| Especiales | `Space`, `Tab`, `Enter`, `Backspace`, `CapsLock`, `Insert`, `Delete`, `Home`, `End`, `PageUp`, `PageDown` |
| Flechas y Función | `Up`, `Down`, `Left`, `Right`, `F1`-`F12` |
| Sin asignar | `None` |

---

## 🎮 Ejemplos Listos para Copiar y Pegar

### Ejemplo 1: *Hi-Fi RUSH* (`profiles/hifi_rush.ini`)
```ini
[Game]
Id=hifi_rush
Name=Hi-Fi RUSH
Author=Comunidad SlashKBM
Notes=Rhythm action layout with side-button Parry/Partner | Esquema rítmico con Parry y Compañeros en botones laterales
Processes=Hi-Fi-RUSH
EnableMouseCamera=false
HorizontalOnlyCamera=false
DefaultPreset=RhythmKBM
DefaultCharacter=Chai

[Actions]
Light=Light Attack | Ataque Ligero | MouseLeft
Heavy=Heavy Attack | Ataque Fuerte | MouseRight
Jump=Jump | Saltar | Space
Dash=Dash / Dodge | Esquivar | LShift
Parry=Parry | Parry | R
Magnet=Magnet Grapple | Gancho Magnético | Q
Partner=Call Partner | Llamar Compañero | E
Special=Special Attack | Ataque Especial | F

[Preset.RhythmKBM]
Label=Rhythm Pro (Side4 Parry) | Ritmo Pro (Lat4 Parry)
Light=LMB,None
Heavy=RMB,None
Jump=Space,None
Dash=Shift,None
Parry=Mouse4,R
Magnet=Q,Mouse5
Partner=E,MMB
Special=F,None

[Character.Chai]
Name=Chai
Hint=Parry on Side 4 for effortless beat timing | Parry en Ratón Lat. 4 para clavar el ritmo
ToggleActions=
```

### Ejemplo 2: *God Hand* en emulador PCSX2 (`profiles/god_hand.ini`)
```ini
[Game]
Id=god_hand
Name=God Hand (PCSX2)
Author=Comunidad SlashKBM
Notes=Map PCSX2 DualShock buttons to J/K/L/I/Shift/Space/Q/E | Asigna los botones de PCSX2 a J/K/L/I/Shift/Space/Q/E
Processes=pcsx2-qt,pcsx2
EnableMouseCamera=false
HorizontalOnlyCamera=false
DefaultPreset=Brawler
DefaultCharacter=Gene

[Actions]
Combo=Square (Main Combo) | Cuadrado (Combo Principal) | J
LowKick=Triangle (Guard Break) | Triángulo (Rompeguardia) | I
Upper=Cross (Launcher) | Equis (Lanzador) | K
Backfist=Circle (Special Kick) | Círculo (Patada Especial) | L
DodgeBack=Right Stick Back (Duck/Backflip) | Esquiva Atrás | LShift
QuickTurn=Quick 180 Turn | Giro Rápido 180° | Q
Roulette=God Roulette | Ruleta | R
Unleash=God Hand Unleash | Liberar God Hand | F

[Preset.Brawler]
Label=KBM Brawler | Brawler KBM
Combo=LMB,None
LowKick=RMB,None
Upper=Mouse4,Space
Backfist=Mouse5,E
DodgeBack=Shift,None
QuickTurn=Q,MMB
Roulette=R,None
Unleash=F,None

[Character.Gene]
Name=Gene
Hint=LMB Combo + RMB Guard Break + Shift Backflip | LMB Combo + RMB Rompeguardia + Shift Esquiva
ToggleActions=
```

---

## 🤝 Comparte tus plantillas con la comunidad
¿Has creado una plantilla buenísima para otro Hack & Slash (*Soulstice*, *Wanted: Dead*, *Castlevania LoS*, *Scarlet Nexus*, *Nioh*, *Sekiro*, *Sifu*, *Lollipop Chainsaw*)?
1. En SlashKBM ve a **Editor de Perfiles (.ini)** → **`Exportar .ini`**.
2. Sube el archivo como Pull Request o Issue en [github.com/aanderdc/dmc-kbm-mod](https://github.com/aanderdc/dmc-kbm-mod) para incluirlo en futuras versiones oficiales.
