# 📘 Tutorial Súper Fácil — SlashKBM v2.0.0 (Para Principiantes)

**SlashKBM** convierte los controles de **cualquier Hack & Slash de PC** en un sistema moderno y cómodo de **Teclado + Ratón** (sin tocar ni modificar los archivos del juego, sin riesgo de ban y 100% portable).

Viene con **9 juegos listos nada más abrirlo** (*DMC4/SE*, *DMC3*, *DMC1*, *DMC2*, *DmC*, *Bayonetta*, *Ninja Gaiden Master Collection*, *Metal Gear Rising: Revengeance* y *NieR:Automata*) y te deja añadir **cualquier otro juego** con plantillas `.ini`.

---

## 🚀 Paso 1: Descargar y Abrir (30 segundos)

1. Descarga **`SlashKBM_Standalone_v2.0.0.zip`** desde [Releases de GitHub](https://github.com/aanderdc/dmc-kbm-mod/releases/latest) (o la edición **AHK v2** en texto plano si prefieres AutoHotkey).
2. **Descomprime toda la carpeta** (es importante mantener la carpeta **`profiles/`** al lado de `SlashKBM.exe`).
3. Haz doble clic en **`SlashKBM.exe`**.
   - Si Windows muestra *"Windows protegió su PC"* (SmartScreen), pulsa **Más información → Ejecutar de todas formas** (ocurre en programas indie sin firma de pago; el código es 100% abierto).
   - Si tu juego se ejecuta como Administrador, pulsa el botón **`Modo Admin`** arriba a la derecha.

---

## 🎮 Paso 2: Abre tu Juego (Auto-detección mágica)

1. Deja `SlashKBM` abierto en segundo plano (puedes minimizarlo a la bandeja del sistema).
2. Abre tu juego (por ejemplo **Devil May Cry 4 SE**, **Bayonetta**, **NieR:Automata**, **Ninja Gaiden** o **MGR**).
3. **SlashKBM detecta automáticamente qué juego has abierto**, cambia los controles, habilidades, personajes y cámara para ESE juego exacto, y te muestra un pequeño aviso flotante.
   - Al salir con **`Alt + Tab`**, el ratón se libera automáticamente para usar Windows normal.

---

## ⌨️ Paso 3: Los 4 Atajos Mágicos dentro del Juego

| Tecla (Editable) | Qué hace |
|---|---|
| **`F1`** | **Activa / Pausa** SlashKBM al instante (útil para menús). |
| **`F2`** | **Cambia de Esquema (Preset)** del juego actual (ej. en DMC4: *Estilo DMC5* ↔ *Clásico*; en Bayonetta: *Estándar* ↔ *Esquiva RMB*). |
| **`F3`** | **Enciende / Apaga la cámara por ratón**. |
| **`F4`** | **Cambia de Personaje** del juego actual (ej. en DMC4: *Nero → Dante → Vergil → Lady → Trish*; en NieR: *2B → 9S → A2*; en Bayonetta: *Bayonetta → Jeanne → Rosa*). |

> 💡 ¿Usas trainers como `dmc4_hook` o `DDMK` que también usan `F1`? Ve a la pestaña **Personaje, Toggle y Atajos** y cambia `F1/F2/F3/F4` a cualquier otra tecla (ej. `F8`–`F11`).

---

## 🖱️ Paso 4: Personalizar Controles y Modo Toggle Hold

1. **Cambiar cualquier botón**: En la pestaña **Controles**, elige tu juego arriba, haz clic en el botón de la acción que quieras cambiar y pulsa la nueva tecla o botón de ratón (`Supr` para borrar, `Esc` para cancelar). ¡Se guarda automáticamente en `profiles/<juego>.ini`!
2. **Activar Toggle Hold (descansa tus dedos)**: Ve a **Personaje, Toggle y Atajos** y marca cualquier acción para que **1 clic la mantenga pulsada y un 2º clic la suelte**.
   - Por defecto ya viene activo en **Pistola** para *Nero/Vergil* (Blue Rose Charge Shot / Espadas Invocadas), **Disparo del Pod** para *2B* en *NieR:Automata* y **Lock-On** para *Rosa* en *Bayonetta*.

---

## 🧩 Paso 5: ¿Quieres añadir otro juego?

- Pulsa **`+ Nuevo Juego`** arriba a la derecha, o lee la guía paso a paso con ejemplos listos en [CREAR_PLANTILLAS.md](CREAR_PLANTILLAS.md).

---

## ❓ Solución rápida de problemas

- **No responde dentro del juego:** Pulsa **`Modo Admin`** en SlashKBM y comprueba que arriba pone `MOD: ACTIVO (F1)`.
- **En DMC4/DMC3 la cámara va muy rápido o lento:** Ve a **Cámara y Ratón**, ajusta **Sensibilidad X/Y** o activa **Cámara proporcional velocidad variable**.
- **Quiero probar sin abrir el juego:** Ve a la última pestaña **Probador en Vivo**, pulsa **`▶ Activar Modo Prueba Local`** y mueve/haz clic dentro del radar.
