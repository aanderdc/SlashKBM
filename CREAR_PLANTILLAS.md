# 🧩 Cómo Añadir Cualquier Hack & Slash Viejo sin Ratón (Sin Saber Programar)

¿Tienes un Hack & Slash antiguo en PC (como *Ninja Blade*, *X-Blades*, *Bujingai*, *Samurai Warriors*, *Bleach*, *Knights Contract*, *Castlevania*, o un juego de PS2/PS3 en emulador) que **solo deja jugar con teclado** (`J/K/L/I` y flechas) y **ignora el ratón**?

Con **AnderDracoKBM** puedes darle soporte completo de **Ratón + Cámara por ratón** en **3 pasos sencillos**, sin saber nada de programación ni de carpetas de mods.

---

## 🤔 Primero: ¿Qué es un archivo `.ini`?
Un `.ini` es **un simple archivo de texto**, exactamente igual que una nota del **Bloc de Notas** de Windows.
- Cada juego tiene el suyo dentro de la carpeta **`profiles/`** (que está justo al lado de `AnderDracoKBM.exe` o `AnderDracoKBM.ahk`).
- Cuando abres el juego, AnderDracoKBM lee ese archivo de texto y dice: *"¡Ah! El usuario abrió este juego viejo. Cuando pulse Clic Izquierdo le enviaré la tecla `J` al juego, y cuando mueva el ratón le enviaré las Flechas de cámara"*.

---

## 🚀 Cómo crear una plantilla para un juego viejo (Paso a Paso)

Vamos a hacerlo con un ejemplo real: imagina que quieres jugar a ***Ninja Blade*** (un Hack & Slash antiguo de PC de 2009 con controles de teclado malísimos).

### Paso 1: Mira qué teclas usa el juego en su propio menú
Abre el juego viejo, entra en **Opciones → Controles de teclado** y apúntate en un papel qué teclas usa el juego por defecto. Por ejemplo:
- Espada rápida = **`J`**
- Espada fuerte = **`I`**
- Shuriken / Ninjutsu = **`L`**
- Saltar = **`K`**
- Bloquear / Esquivar = **`Shift Izquierdo`**
- Mover cámara = **Flechas (`Up`, `Down`, `Left`, `Right`)**

### Paso 2: Averigua el "nombre interno" del juego (30 segundos)
1. Con el juego abierto, pulsa **`Ctrl + Shift + Esc`** para abrir el **Administrador de tareas** de Windows.
2. Pulsa en la pestaña **Detalles** (icono de lista a la izquierda en Windows 11, o pestaña arriba en Windows 10).
3. Busca tu juego en la lista y mira cómo acaba su nombre, por ejemplo: **`NinjaBlade.exe`**.
4. Quédate con el nombre **sin `.exe`** → **`NinjaBlade`**.

### Paso 3: Crea tu archivo `.ini` (elige la forma que te sea más fácil)

#### Opción A (La más fácil — con botones, sin tocar archivos)
1. Abre **`AnderDracoKBM.exe`** y pulsa el botón morado **`+ Nuevo Juego`**.
2. Escribe el nombre (*Ninja Blade*), el proceso (*NinjaBlade*) y el personaje (*Ken Ogawa*), marca **"Activar cámara de ratón a flechas"** y pulsa **Crear Perfil**.
3. Ve a la pestaña **Editor de Perfiles (.ini)** y asigna las teclas del juego que apuntaste en el Paso 1.
4. Ve a la pestaña **Controles** y haz clic para elegir tus botones de ratón favoritos. ¡Listo!

#### Opción B (Con el Bloc de Notas — vale tanto para `AnderDracoKBM.ahk` como para `.exe`)
1. Abre la carpeta **`profiles/`** (está justo al lado de `AnderDracoKBM`).
2. Haz clic derecho en **`_TEMPLATE.ini`** → **Copiar** → **Pegar**.
3. Cambia el nombre de la copia a **`ninja_blade.ini`**.
   - ⚠️ **MUY IMPORTANTE:** Quita el guion bajo `_` del principio. Los archivos que empiezan por `_` son solo ejemplos y el programa los ignora.
4. Haz doble clic en **`ninja_blade.ini`** (se abre con el Bloc de Notas), borra lo de dentro y pega esto cambiando los nombres por los de tu juego:

```ini
[Game]
Id=ninja_blade
Name=Ninja Blade (2009 PC)
Author=TuNombre
Notes=Hack & Slash antiguo con ratón y cámara añadidos | Old PC port with mouse combat & camera
Processes=NinjaBlade
EnableMouseCamera=true
HorizontalOnlyCamera=false
DefaultPreset=ModernKBM
DefaultCharacter=Ken
CameraKeys=Up,Down,Left,Right

; ======================================================================
; [Actions] = Lista de acciones DEL JUEGO
; Formato:  NombreCorto = Nombre en Inglés | Nombre en Español | TeclaQueUsaElJuego
; ======================================================================
[Actions]
LightAttack=Fast Sword | Espada Rápida | J
HeavyAttack=Heavy Sword | Espada Fuerte | I
Ninjutsu=Shuriken / Ninjutsu | Shuriken / Ninjutsu | L
Jump=Jump | Saltar | K
Guard=Block / Dodge | Bloquear / Esquivar | LShift
Vision=Ninja Vision | Visión Ninja | Q
SwitchWeapon=Switch Sword | Cambiar Espada | E

; ======================================================================
; [Preset.Nombre] = Qué botón de TU RATÓN/TECLADO quieres pulsar tú
; Formato:  NombreCorto = BotónPrincipal, BotónSecundario (o None)
; ======================================================================
[Preset.ModernKBM]
Label=Modern KBM | KBM Moderno
LightAttack=LMB,None
HeavyAttack=RMB,None
Ninjutsu=Mouse4,F
Jump=Space,None
Guard=Shift,Mouse5
Vision=Q,MMB
SwitchWeapon=E,WheelDown

; ======================================================================
; [Character.Nombre] = Personajes del juego (se cambian con F4)
; ======================================================================
[Character.Ken]
Name=Ken Ogawa
Hint=LMB Espada · RMB Fuerte · Lat4 Ninjutsu · Ratón mueve cámara
; Si quieres que alguna acción funcione con 1 clic (Toggle), pon su NombreCorto aquí:
ToggleActions=
```

5. Guarda el archivo en el Bloc de Notas (`Ctrl + S`).
6. En AnderDracoKBM pulsa **`Recargar .ini`** → ¡tu juego antiguo aparecerá automáticamente en la lista!

---

## ⌨️ Chuleta de Nombres de Botones (Para copiar y pegar en el `.ini`)

No hace falta memorizar nada, usa esta tabla:

| Lo que pulsas en tu PC | Qué escribir en el `.ini` |
|---|---|
| Clic Izquierdo del ratón | `LMB` |
| Clic Derecho del ratón | `RMB` |
| Clic en la rueda (botón central) | `MMB` |
| Botón lateral atrás del ratón | `Mouse4` |
| Botón lateral adelante del ratón | `Mouse5` |
| Girar rueda arriba / abajo | `WheelUp` / `WheelDown` |
| Tecla Shift / Ctrl / Alt (izquierda) | `Shift` / `Ctrl` / `Alt` |
| Barra espaciadora | `Space` |
| Cualquier letra o número | `A`..`Z`, `0`..`9` |
| Flechas de dirección | `Up`, `Down`, `Left`, `Right` |
| No asignar botón secundario | `None` |

---

## 🌟 Trucos Opcionales por Personaje (Muy útiles en Hack & Slash)

Dentro de `[Character.Nombre]` puedes añadir cualquiera de estas líneas:
- **`ToggleActions=Gun`** → Hace que con **1 solo toque** esa tecla se quede mantenida (perfecto para *Charge Shot* de Nero, *Absorber Almas* en Onimusha, o el *Pod* en NieR). Con otro toque se suelta.
- **`SwapActions=Melee:Gun`** → Intercambia dos botones automáticamente al elegir ese personaje (así funciona **Lady** en DMC4SE para disparar con Clic Izquierdo).
- **`EnableMouseCamera=true`** (en `[Game]`) → Pon `true` si el juego mueve la cámara con flechas y NO soporta ratón. Pon `false` si el juego tiene cámara fija (como DMC1, Onimusha o Castlevania LoS).

---

## 📤 Cómo compartir tu plantilla con otros jugadores
Si creas un `.ini` para un Hack & Slash antiguo y funciona bien:
1. Envía solo ese archivo `.ini` (pesa menos de 3 KB) a un amigo o súbelo a [GitHub](https://github.com/aanderdc/dmc-kbm-mod).
2. La otra persona solo tiene que pulsar **`Importar .ini`** dentro de AnderDracoKBM y jugar al instante.
