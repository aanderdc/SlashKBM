# ⚔️ SlashKBM v2.0.0 — Motor Universal de Teclado y Ratón para Hack & Slash en PC

> **[🇬🇧 Read in English](README.md)** | **[📘 Tutorial Fácil para Principiantes](TUTORIAL_FACIL.md)** | **[🧩 Guía para Crear Plantillas (.ini)](CREAR_PLANTILLAS.md)**

**SlashKBM** (antes *DMC KBM Mod*) es un motor abierto, ligero y sin inyección de DLLs diseñado para jugar **cualquier Hack & Slash o juego de acción en PC con Teclado y Ratón** de forma moderna y totalmente personalizable.

A diferencia de mods fijos para un solo juego, **SlashKBM v2.0.0** funciona 100% mediante **plantillas `.ini` editables** dentro de la carpeta `profiles/`. **Detecta automáticamente qué juego estás ejecutando**, muestra en pantalla **solo las acciones, esquemas (`F2`), personajes (`F4`), Toggle Hold y cámara de ESE juego**, y permite que cualquiera de la comunidad cree o comparta perfiles para cualquier juego en 2 minutos.

---

## 🎮 9 Perfiles de Juegos Incluidos de Serie (`profiles/*.ini`)

| Archivo `.ini` | Juegos Detectados | Personajes (`F4`) | Destacado |
|---|---|---|---|
| `dmc4se.ini` | **Devil May Cry 4 / Special Edition** | Nero, Dante, Vergil, Lady, Trish | Cámara ratón 360°, Toggle Pistola en Nero/Vergil, LMB Disparo en Lady, Estilos 1–4 nativos |
| `dmc3.ini` | **DMC3 (HD Collection y 2006 SE)** | Dante, Vergil | Cámara horizontal por ratón, Toggle Espadas Invocadas en Vergil |
| `dmc1.ini` | **Devil May Cry 1 (HD Collection)** | Dante | Esquema Clásico por defecto (`LMB` Espada / `RMB` Pistola), acción `Examinar` |
| `dmc2.ini` | **Devil May Cry 2 (HD Collection)** | Dante, Lucia | Acción `Esquivar` dedicada, cámara fija respetada |
| `dmc_2013.ini` | **DmC: Devil May Cry (2013)** | Dante, Vergil | Opcional (respeta cámara nativa; añade botones laterales para Ángel/Demonio y Toggle Hold) |
| `bayonetta.ini` | **Bayonetta (PC)** | Bayonetta, Jeanne, Rosa | Puño/Patada/Tiempo Brujo, esquema alternativo Esquiva RMB, Toggle Lock-On en Rosa |
| `ninja_gaiden.ini` | **Ninja Gaiden: Master Collection** (Sigma 1, 2 y 3RE) | Ryu Hayabusa, Rachel, Ayane, Momiji | Cámara por ratón para los 3 juegos, Shuriken/Arco en botones laterales |
| `mgr_revengeance.ini` | **Metal Gear Rising: Revengeance** | Raiden, Jetstream Sam, Blade Wolf | Modo Espada, Carrera Ninja, Modo Destripador, Zandatsu |
| `nier_automata.ini` | **NieR:Automata** | 2B, 9S, A2 | **Toggle Disparo del Pod ON** en 2B (¡un toque mantiene el Pod disparando mientras haces combos!) |
| `_TEMPLATE.ini` | **¡Tu Propio Juego!** | A tu gusto | Copia el archivo, quita el `_`, edita en Bloc de Notas y pulsa **Recargar .ini** |

---

## ✨ Características Principales

- **Auto-detección Inteligente por Juego:** Al abrir tu juego, SlashKBM cambia automáticamente a sus controles, personajes, esquemas y configuración de cámara.
- **Plantillas Comunitarias `.ini` (Sin Programar):** Crea perfiles para *God Hand*, *Darksiders*, *Hi-Fi RUSH*, *Soulstice*, *Sifu*, *Castlevania LoS* o emuladores (`PCSX2`, `RPCS3`) desde **`+ Nuevo Juego`** o en el Bloc de Notas. Consulta **[CREAR_PLANTILLAS.md](CREAR_PLANTILLAS.md)**.
- **DirectInput ScanCodes Reales (`KEYEVENTF_SCANCODE`):** Compatible con ports clásicos exigentes sin tocar archivos del juego ni inyectar DLLs.
- **Toggle Hold Dinámico e Intercambios por Personaje:** Marca cualquier acción de cualquier juego como Toggle Hold (1 toque mantiene, 2º suelta) con protección anti-repetición y liberación automática al hacer `Alt+Tab`.
- **Cámara por Ratón Continua y Proporcional (`WM_INPUT`):** Movimiento fluido en ports con cámara por flechas, y desactivada automáticamente en juegos que ya tienen cámara nativa por ratón.
- **Dos Ediciones Compatibles con la misma carpeta `profiles/`:**
  1. **`SlashKBM_Standalone_v2.0.0.zip`** — Aplicación nativa Windows (`SlashKBM.exe`) con **Editor de Perfiles** y **Probador en Vivo**.
  2. **`SlashKBM_AHK_v2.0.0.zip`** — Edición 100% texto plano en **AutoHotkey v2** (`SlashKBM.ahk`), cero ejecutables, lee exactamente los mismos `profiles/*.ini`.
- **Blindado y Bilingüe (`ES / EN`):** Protección nativa de `Alt+Tab` / `Alt+F4`, atajos globales reasignables (`F1–F4`, sin conflictos con `dmc4_hook` / `DDMK`), y 79 tests automatizados superados con 0 fallos.

---

## 📥 Descarga y Uso Rápido

1. Descarga el ZIP desde **[GitHub Releases](https://github.com/aanderdc/dmc-kbm-mod/releases/latest)**.
2. Descomprime la carpeta completa (mantén **`profiles/`** junto a `SlashKBM.exe` o `SlashKBM.ahk`).
3. Ejecuta `SlashKBM.exe` (o `SlashKBM.ahk` con AutoHotkey v2) y abre tu juego.

---

## 🛠️ Compilar y Probar desde Código Fuente

```powershell
# Compilar SlashKBM.exe (solo requiere Windows .NET 4.x integrado)
powershell -ExecutionPolicy Bypass -File .\build.ps1

# Ejecutar los 79 tests automatizados + validación visual + escaneo Windows Defender
powershell -ExecutionPolicy Bypass -File .\tests\test_suite.ps1
```

---

## 📄 Licencia
Licencia MIT — libre para usar, modificar y compartir perfiles `.ini` con la comunidad.
