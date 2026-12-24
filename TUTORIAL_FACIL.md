# Tutorial Fácil de DMC KBM Mod (Paso a Paso Sin Complicaciones)

> 🌐 [Read the Easy Guide in English](EASY_GUIDE.md)

¿Quieres jugar a **Devil May Cry 4 / SE**, **DMC HD Collection (DMC1, DMC2, DMC3)** o **DMC3 (2006)** con teclado y ratón como si fuera un juego moderno y no sabes por dónde empezar? Sigue estos pasos exactos.

---

## Paso 1: ¿Qué archivo me descargo?

Ve a la página de **[Releases en GitHub](https://github.com/aanderdc/dmc-kbm-mod/releases/latest)** y elige **UNA** de estas dos opciones (hacen exactamente lo mismo):

- **Opción A — La más fácil (Sin instalar nada extra):**
  Descarga **`DMC_KBM_Mod_Standalone_EXE_v1.3.0.zip`** (o directamente **`DMC_KBM_Mod.exe`**).
  - Descomprime en cualquier carpeta (por ejemplo, en el Escritorio o en Documentos).
  - **NO** tienes que meter nada dentro de la carpeta del juego en Steam.
  - Haz doble clic en **`DMC_KBM_Mod.exe`**. *(Si Windows SmartScreen te avisa porque es una app gratis sin firma de pago, pulsa **"Más información" → "Ejecutar de todas formas"**).*

- **Opción B — Si prefieres archivo 100% texto plano (AutoHotkey v2):**
  1. Instala **AutoHotkey v2** desde https://www.autohotkey.com/ *(asegúrate de bajar la **v2**, no la v1)*.
  2. Descarga **`DMC_KBM_Mod_AHK_v1.3.0.zip`** y descomprímelo donde quieras.
  3. Haz doble clic en **`DMC_KBM_Mod.ahk`**.

---

## Paso 2: Elegir tu estilo de botones (1 clic)

Cuando abras el programa verás arriba:
1. Un botón azul **`ES / EN`** por si quieres cambiar el idioma entre español e inglés.
2. Un botón verde **`MOD: ACTIVO (F1)`** (significa que ya está encendido).
3. Dos botones grandes para elegir cómo quieres disparar y usar el estilo/brazo:
   - **Estilo DMC5:** `Clic Izq` = Espada · `Clic Der` = Estilo / Devil Bringer (Buster) · `Botón Lateral 4 o Clic Medio` = Pistola.
   - **Estilo Clásico:** `Clic Izq` = Espada · `Clic Der` = Pistola · `Botón Lateral 4 o Clic Medio` = Estilo / Devil Bringer.

> **Truco:** Puedes cambiar entre Estilo DMC5 y Estilo Clásico **en mitad de la pelea** pulsando **`F2`** sin salir del juego.

---

## Paso 3: Abrir el juego y jugar

1. **Deja el mod abierto** (si te molesta la ventana, dale a minimizar `—` y se esconderá junto al reloj de Windows).
2. **Abre el juego** en Steam (`DMC4SE`, `DMC4`, `DMC HD Collection`...).
3. **IMPORTANTE la primera vez:** deja las **teclas del juego por defecto** (no cambies `I, J, K, L, Espacio...` dentro del juego). El mod se encarga de traducir tu ratón y teclado automáticamente.
4. En cuanto entres al juego, el mod detectará la ventana solo y empezará a funcionar.

### Controles básicos mientras juegas
| Qué quieres hacer | Tecla / Botón |
| :--- | :--- |
| Moverte | `W`, `A`, `S`, `D` |
| Atacar con Espada | `Clic Izquierdo` |
| Estilo / Buster (Nero) o Pistola | `Clic Derecho` (según el estilo elegido) |
| Saltar | `Espacio` |
| Fijar enemigo (Lock-On) | `Shift Izquierdo` |
| Devil Trigger | `F` |
| Exceed (Nero) / Cambiar Pistola | `Q` o `Rueda Arriba` |
| Cambiar Espada | `E` o `Rueda Abajo` |
| Mover la cámara | `Mueve el ratón` |
| Centrar la cámara | `R` o `Botón Lateral 5` |
| Estilos de Dante (DMC4 / DDMK) | `1`, `2`, `3`, `4` |

---

## Paso 4: Los 4 atajos mágicos dentro del juego

- **`F1`** → **Pausar / Reanudar el mod** (útil si estás en un menú y quieres usar el ratón normal).
- **`F2`** → **Cambiar entre Estilo DMC5 y Estilo Clásico** al vuelo.
- **`F3`** → **Encender / Apagar la cámara con ratón** (por si en alguna zona fija prefieres solo botones).
- **`F4`** → **Cambiar de Personaje** (`General` → `Nero` → `Dante` → `Vergil` → `Lady` → `Trish`).

### ¿Para qué sirve cambiar de Personaje (`F4`)? (Se adapta a cada juego)
A partir de **`v1.4.0`**, el mod sabe **en qué DMC estás** y `F4` solo rota entre los personajes que existen en ESE juego (y recuerda tu último personaje por juego):
- **En DMC1 (`Dante`):** como DMC1 **no tiene Estilos** (la tecla `L` es solo examinar puertas), el mod fuerza automáticamente el **Estilo Clásico** (`Clic Izq` Espada / `Clic Der` Pistola) aunque en DMC3/DMC4 uses Estilo DMC5.
- **En DMC2 (`Dante` / `Lucia`):** `L` es la esquiva dedicada (voltereta) y `F4` cambia entre Dante y Lucia.
- **En DMC3 (`Dante` / `Vergil`):** `F4` solo rota entre **Dante** (1 Estilo activo en `Clic Der`) y **Vergil** (*Trick* en `Clic Der` + **Toggle Pistola ON** para *Espadas Invocadas*).
- **En DMC4 / DMC4SE (`Nero` / `Dante` / `Vergil` / `Lady` / `Trish`):**
  - **Nero:** activa **Toggle Pistola** para cargar la *Blue Rose* al nivel 3 con 1 solo toque mientras atacas con espada.
  - **Dante:** desactiva Toggle Pistola para disparos rápidos y 4 estilos al vuelo con `1-4`.
  - **Vergil:** activa **Toggle Pistola** para *Espadas Invocadas*.
  - **Lady:** intercambia `Clic Izq` a Pistola porque combate casi todo el rato disparando.
  - **Trish:** lista para *Round Trip* (`Clic Der`) y combos.

---

## Paso 5: Personalizar lo que no te guste (en 2 clics)

- **Cambiar cualquier botón o tecla:**
  Ve a la pestaña **Controles**, haz clic en el botón que quieras cambiar y pulsa tu nueva tecla o botón del ratón. *(Pulsa `Supr` para borrar o `Esc` para cancelar).*
- **Ajustar la cámara del ratón:**
  Ve a la pestaña **Cámara y Ratón**. Puedes subir/bajar sensibilidad, invertir eje Y o activar **Cámara proporcional velocidad variable** si quieres giros más suaves al mover despacio el ratón.
- **No aguantar `Shift` pulsado (Toggle Lock-On):**
  Ve a la pestaña **Personajes, Toggle y Atajos** y marca **Toggle Lock-On**: con 1 toque fijas al enemigo y con otro lo sueltas.
- **¿Usas `dmc4_hook` o `DDMK` y te choca la tecla `F1`?**
  En **Personajes, Toggle y Atajos → Atajos Globales Reasignables**, haz clic en `F1` y cámbialo por ejemplo a `F9` o `Insert`.
- **Guardar o compartir tu configuración:**
  Usa los botones **Exportar Perfil (.ini)** e **Importar Perfil (.ini)** en la pestaña **Personajes, Toggle y Atajos**.
- **Probar todo sin abrir el juego (solo en la edición `.exe`):**
  Abre la pestaña **Probador en Vivo** y pulsa **Activar Modo Prueba Local**.

---

## Solución rápida si algo no va

1. **Entro al juego y el ratón/teclas no hacen nada:**
   Si Steam o DMC4 se abren como Administrador, Windows bloquea el mod por seguridad. Pulsa el botón **`Modo Admin`** arriba a la derecha del mod y vuelve al juego.
2. **En los menús de DMC4SE no puedo hacer clic:**
   DMC4SE no tiene menús con ratón. Usa `W/S` para moverte, **`Espacio` o `Enter`** para aceptar y **`Esc`** para volver atrás (o pulsa **`F1`** para pausar el mod).
3. **Al hacer `Alt + Tab` se queda una tecla pulsada:**
   En `v1.3.0` el mod suelta todas las teclas automáticamente al cambiar de ventana o pulsar `F1`.
4. **Cambié las teclas dentro del propio menú del juego y ahora no coinciden:**
   Ve a la pestaña **Perfiles por Juego** (o **Teclas del Juego** en AHK) y pon las mismas teclas que configuraste dentro del juego.
