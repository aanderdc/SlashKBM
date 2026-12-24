# 📘 Guía Fácil Paso a Paso — SlashKBM v2.1.0 (Sin Saber Programar)

¿Nunca has instalado un mod o te lían las carpetas de Steam? **Tranquilo: con SlashKBM NO tienes que tocar ni copiar nada dentro de la carpeta del juego.**

**SlashKBM** es un programa externo que funciona con **archivos de perfil `.ini` separados por juego** (cada entrega de Devil May Cry y cada Hack & Slash viejo tiene su propio `.ini` dedicado).

---

## 📦 Paso 1: Descomprimir el ZIP (¡Muy importante!)

1. Haz **clic derecho** en el archivo `.zip` que descargaste → **Extraer todo...** (o con WinRAR / 7-Zip → *Extraer aquí*).
2. Te quedará una carpeta normal (puedes ponerla en tu Escritorio o Documentos). Dentro verás:
   - **`SlashKBM.ahk`** (si bajaste la versión de Nexus Mods) o **`SlashKBM.exe`** (si bajaste la versión Standalone de GitHub).
   - La carpeta **`profiles/`** (aquí viven los archivos `.ini` de cada juego).
   - ⚠️ **NO saques `SlashKBM` fuera de esa carpeta.** La carpeta `profiles/` tiene que estar siempre al lado para que lea los juegos.

---

## ▶️ Paso 2: Cómo abrirlo

### Si descargaste desde Nexus Mods (Edición AutoHotkey v2 — 100% texto plano)
1. Instala **AutoHotkey v2** (gratis y oficial): https://www.autohotkey.com/ *(descarga v2.0 y dale a Instalar, tarda 10 segundos)*.
2. Haz doble clic en **`SlashKBM.ahk`**. ¡Listo!

### Si descargaste desde GitHub (Edición Standalone `.exe`)
1. Haz doble clic directamente en **`SlashKBM.exe`** (no requiere instalar nada extra).
   - Si Windows muestra *"Windows protegió su PC"*, pulsa **Más información → Ejecutar de todas formas**.

> 💡 **¿El juego no responde a los clics?** Pulsa el botón **`Modo Admin`** arriba a la derecha dentro de SlashKBM.

---

## 🎮 Paso 3: Cada Juego Tiene su Propio `.ini` (Auto-detección)

Dentro de la carpeta `profiles/` ya vienen incluidos perfiles dedicados para cada entrega:
- **Devil May Cry (1 `.ini` para cada juego):**
  - `dmc4se.ini` → DMC4 / Special Edition (*Nero, Dante, Vergil, Lady, Trish*)
  - `dmc3.ini` → DMC3 HD Collection y DMC3 (2006) (*Dante, Vergil*)
  - `dmc1.ini` → DMC1 HD Collection (*Dante*, esquema Clásico automático)
  - `dmc2.ini` → DMC2 HD Collection (*Dante, Lucia*)
  - `dmc_2013.ini` → DmC: Devil May Cry (opcional)
- **Clásicos Hack & Slash SIN soporte de ratón en PC:**
  - `castlevania_los.ini` → *Castlevania: Lords of Shadow*
  - `onimusha_warlords.ini` → *Onimusha: Warlords*
  - `dynasty_warriors_8.ini` → *Dynasty Warriors 8: Xtreme Legends*
  - `chaos_legion.ini` → *Chaos Legion (2003)*
  - `god_hand_pcsx2.ini` → *God Hand (PCSX2)*
- **Bonus Acción Moderna:** `ninja_gaiden.ini`, `bayonetta.ini`, `mgr_revengeance.ini`, `nier_automata.ini`.

**¿Qué tengo que hacer para jugar a otro DMC o a otro juego?**
- **¡Nada!** Deja SlashKBM abierto (siempre visible en tu barra de tareas y en el Administrador de Tareas como `SlashKBM`; al cerrarlo con la `X` se apaga por completo) y abre tu juego. **SlashKBM detecta automáticamente el juego que abriste** y carga su `.ini` con sus habilidades, personajes y cámara.
- Y si alguien te pasa un archivo `.ini` de otro juego, solo pulsa **`Importar .ini`** dentro del programa y lo carga automáticamente (ni siquiera tienes que buscar carpetas).

---

## ⌨️ Paso 4: Los 4 Atajos dentro del Juego

| Tecla (Puedes cambiarla) | Qué hace |
|---|---|
| **`F1`** | **Activa / Pausa** SlashKBM (útil si entras a un menú). |
| **`F2`** | **Cambia de Esquema** del juego actual (ej. en DMC4: *Estilo DMC5* ↔ *Clásico*). |
| **`F3`** | **Activa / Apaga la cámara por ratón**. |
| **`F4`** | **Cambia de Personaje** del juego actual (ej. *Nero → Dante → Vergil → Lady → Trish*). |

- **Para cambiar cualquier botón:** Abre la pestaña **Controles**, elige tu juego arriba, haz clic en el botón que quieres cambiar y pulsa la nueva tecla o botón de ratón (`Supr` borra, `Esc` cancela).
- **Para no cansarte el dedo (Toggle Hold):** En **Toggle Hold y Atajos**, marca una acción para que **1 clic la mantenga pulsada y otro clic la suelte** (ya viene activado de serie en *Pistola* de Nero/Vergil, *Absorber Almas* de Samanosuke y *Pod* de 2B).

---

## 🧩 ¿Quieres jugar a un Hack & Slash viejo que NO está en la lista?
Lee nuestra guía súper sencilla sin código en **[CREAR_PLANTILLAS.md](CREAR_PLANTILLAS.md)** — en 2 minutos y solo con el Bloc de Notas puedes añadir **cualquier juego viejo sin ratón**.
