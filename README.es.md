# DMC KBM Mod (DMC4 / DMC4SE, DMC HD Collection y DmC)

> 🌐 **Idioma:** [English](README.md) | **Español**  
> 📖 **¿Primera vez? Lee el [Tutorial Fácil Paso a Paso](TUTORIAL_FACIL.md) ([Easy Guide in English](EASY_GUIDE.md))**

Mod ligero y portable de **Teclado y Ratón (KBM)** para **Devil May Cry 4**, **Devil May Cry 4 Special Edition**, **Devil May Cry HD Collection (DMC1, DMC2 y DMC3)**, **Devil May Cry 3 SE (2006)** y **DmC: Devil May Cry (2013)** en Windows.

Funciona en segundo plano sin modificar ni sobrescribir ningún archivo de los juegos, por lo que es **100% compatible** con mods basados en `dinput8.dll` como **DDMK**, **DMC3 Crimson**, **dmc4_hook** y **LauncherFix**.

---

## Características principales (v1.3.0)

- **Detección automática del juego activo** (solo actúa mientras el juego está en primer plano):
  - `DevilMayCry4SpecialEdition.exe` (DMC4 SE) y `DevilMayCry4_DX9.exe` / `DevilMayCry4_DX10.exe` (DMC4 2008)
  - `dmc1.exe`, `dmc2.exe`, `dmc3.exe` (DMC HD Collection — deja libre `dmcLauncher.exe`) y `dmc3se.exe` (DMC3 2006 PC)
  - `DMC-DevilMayCry.exe` (DmC 2013 — opcional; respeta su cámara nativa por ratón)
- **Reasignación en vivo completa** (entrada Principal y Secundaria en ambos presets, desduplicación automática y teclas internas editables por juego).
- **Switch instantáneo (`F2`)** entre **Estilo DMC5** y **Estilo Clásico**.
- **Perfiles por Personaje (`F4`)**: **General / Nero / Dante / Vergil / Lady / Trish** con Toggle Hold por personaje e intercambio LMB-Disparo para Lady.
- **Modo Toggle Hold**: **Toggle Lock-On** y **Toggle Pistola** con un solo toque (ideal para *Charge Shot* de Nero y *Espadas Invocadas* de Vergil sin cansar los dedos).
- **Atajos Globales Reasignables (`F1/F2/F3/F4`)**: evita cualquier conflicto con `dmc4_hook`, `DDMK` u otros trainers.
- **Cámara con Ratón (`WM_INPUT`)**: modo continuo y **modo proporcional velocidad variable**, sensibilidad X/Y, zona muerta, inversión, solo horizontal para DMC3 y confinamiento del cursor.
- **Blindado y portable**: protección nativa `Alt+Tab`/`Alt+F4`, Auto-Pausa opcional con `Esc`, parser INI a prueba de errores, Exportar/Importar perfiles `.ini`, buscador de actualizaciones en GitHub, interfaz **ES / EN** y **Probador en Vivo**.

---

## Controles por defecto

Movimiento (`W, A, S, D`) y Estilos de Dante (`1, 2, 3, 4` en DMC4 / DDMK) funcionan de forma nativa.

| Acción | Estilo DMC5 | Estilo Clásico | DMC4 / SE | DMC1/2/3 HDC | DmC (2013) |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Espada / Melee** | `Clic Izq` | `Clic Izq` | `I` | `I` | `LMB` (nativo) |
| **Estilo / Buster / Especial** | `Clic Der` | `Ratón Lat. 4` / `Clic Medio` | `L` | `L` | `F` (Especial/Lanzar) |
| **Pistola / Disparo** | `Ratón Lat. 4` / `Clic Medio` | `Clic Der` | `J` | `J` | `RMB` |
| **Saltar** | `Espacio` | `Espacio` | `K` | `K` | `Espacio` (nativo) |
| **Lock-On / Esquivar (DmC)** | `Shift Izq` | `Shift Izq` | `Espacio` | `Espacio` | `Shift Izq` (nativo) |
| **Devil Trigger** | `F` | `F` | `N` | `F` | `V` |
| **Pistola / Exceed / Ángel** | `Q` / `Rueda Arriba` | `Q` / `Rueda Arriba` | `Q` | `Q` | `Q` (Modo Ángel) |
| **Arma Melee / Demonio** | `E` / `Rueda Abajo` | `E` / `Rueda Abajo` | `E` | `E` | `E` (Modo Demonio) |
| **Centrar Cámara** | `Ratón Lat. 5` / `R` | `Ratón Lat. 5` / `R` | `P` | `C` | `C` |
| **Cambiar Objetivo** | `Tab` / `C` | `Tab` / `C` | `O` | `O` | `Tab` |
| **Burla (Taunt)** | `V` | `V` | `M` | `M` | `T` |
| **Mover Cámara** | `Ratón` | `Ratón` | `Flechas` | `Flechas` (H en DMC3) | Ratón nativo |

> Todos los controles de ambos esquemas y las teclas internas de cada juego se pueden reasignar desde la interfaz o editando `dmc_kbm_config.ini`.

---

## Atajos en juego

- **`F1`**: Activar / Pausar el mod (útil en menús o si quieres usar el ratón libremente).
- **`F2`**: Cambiar al vuelo entre **Estilo DMC5** y **Estilo Clásico** (muestra un aviso discreto en la esquina sin sacar el foco del juego).
- **`F3`**: Activar / Desactivar la cámara con ratón (mantiene activos los botones del ratón).

---

## Dos ediciones disponibles

1. **Edición AutoHotkey v2 en texto plano (`ahk/DMC_KBM_Mod.ahk`)** — *Archivo principal en Nexus Mods (0 binarios compilados, 0/67 VirusTotal)*:
   - Requiere [AutoHotkey v2](https://www.autohotkey.com/) oficial y hacer doble clic en `DMC_KBM_Mod.ahk`.
   - Incluye interfaz oscura EN/ES, switch `F2` DMC5/Clásico, cámara por ratón `WM_INPUT`, códigos DirectInput y menú en bandeja.
2. **Edición C# Portable (`.exe`) (`DMC_KBM_Mod.exe`)** — *Disponible en [GitHub Releases](https://github.com/aanderdc/dmc-kbm-mod/releases)*:
   - Sin instalar programas externos (usa .NET Framework 4 integrado en Windows), incluye editor visual de teclas y Probador en Vivo, o se puede compilar desde el código fuente con `build.ps1`.

---

## Cómo usarlo

1. Descarga **`DMC_KBM_Mod.exe`** desde [Releases](https://github.com/aanderdc/dmc-kbm-mod/releases) y ejecútalo (no requiere instalación).
2. Elige **Estilo DMC5** o **Estilo Clásico** en la parte superior (o cámbialo cuando quieras con `F2`).
3. *(Opcional)* Abre la pestaña **Probador en Vivo** y pulsa **Activar Modo Prueba Local** para probar clics, rueda, teclado y movimiento de cámara ahora mismo sin tener el juego instalado.
4. Cuando instales DMC4 / DMC4SE o DMC HD Collection, deja `DMC_KBM_Mod.exe` abierto (puedes minimizarlo a la bandeja del sistema) y abre el juego con sus controles de teclado por defecto.

---

## Solución de problemas y compilación

- **El juego no recibe los clics o teclas del mod:** si lanzas DMC4 o Steam como Administrador, Windows bloquea la entrada desde apps sin privilegios (UIPI). Pulsa el botón **"Reiniciar Admin"** en la barra superior de `DMC_KBM_Mod.exe`.
- **Cambiaste las teclas dentro de las opciones del juego:** abre la pestaña **Perfiles por Juego** y ajusta las teclas reales que espera ese juego concreto.
- **Recompilar desde el código fuente:** ejecuta `powershell -ExecutionPolicy Bypass -File build.ps1` (usa el compilador `csc.exe` integrado en Windows, no requiere Visual Studio).
- **Ejecutar pruebas automáticas:** ejecuta `powershell -ExecutionPolicy Bypass -File tests\test_suite.ps1`.
