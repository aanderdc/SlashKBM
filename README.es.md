# ⚔️ SlashKBM v2.1.0 — Motor Universal de Teclado y Ratón para Hack & Slash en PC

> **[🇬🇧 Read in English](README.md)** | **[📘 Guía Fácil Sin Saber Programar](TUTORIAL_FACIL.md)** | **[🧩 Añadir Cualquier Hack & Slash Viejo (.ini)](CREAR_PLANTILLAS.md)**

**SlashKBM** (antes *DMC KBM Mod*) es un motor abierto, ligero y sin inyección de DLLs pensado especialmente para **rescatar Hack & Slash clásicos de PC que NO se pueden jugar con ratón** (y dar a cada entrega de Devil May Cry su propio archivo `.ini` dedicado y personalizado).

- **NO toca archivos del juego ni carpetas de Steam** — descomprimes en cualquier carpeta y juegas.
- **1 archivo `.ini` dedicado por juego** dentro de `profiles/` — al abrir tu juego, SlashKBM detecta automáticamente cuál es y carga sus acciones, esquemas (`F2`), personajes (`F4`), Toggle Hold y cámara.
- **¿Quieres jugar a otro DMC o a otro Hack & Slash viejo?** Solo carga o importa su `.ini` con 1 clic (**`Importar .ini`**), sin saber programar.

---

## 🎮 14 Perfiles de Juegos Incluidos de Serie (`profiles/*.ini`)

### 🔥 Saga Devil May Cry (1 `.ini` Dedicado por Entrega)
| Archivo `.ini` | Juego Detectado | Personajes (`F4`) | Personalización Dedicada |
|---|---|---|---|
| `dmc4se.ini` | **Devil May Cry 4 / Special Edition** | Nero, Dante, Vergil, Lady, Trish | Cámara ratón 360°, Toggle Pistola en Nero/Vergil, LMB Disparo en Lady, Estilos 1–4 nativos |
| `dmc3.ini` | **DMC3 (HD Collection y 2006 SE)** | Dante, Vergil | Cámara horizontal por ratón, Toggle Espadas Invocadas en Vergil |
| `dmc1.ini` | **Devil May Cry 1 (HD Collection)** | Dante | Esquema Clásico automático (`LMB` Espada / `RMB` Pistola), acción `Examinar` |
| `dmc2.ini` | **Devil May Cry 2 (HD Collection)** | Dante, Lucia | Acción `Esquivar` dedicada, cámara fija respetada |
| `dmc_2013.ini` | **DmC: Devil May Cry (2013)** | Dante, Vergil | Opcional (respeta cámara nativa; añade botones laterales y Toggle Hold) |

### 🗡️ Hack & Slash Clásicos de PC SIN Soporte de Ratón (¡Rescatados!)
| Archivo `.ini` | Juego Detectado | Personajes (`F4`) | Qué añade SlashKBM |
|---|---|---|---|
| `castlevania_los.ini` | **Castlevania: Lords of Shadow (UE)** | Gabriel Belmont | Combate completo LMB/RMB con Látigo, esquiva Shift/RMB, Magias Luz/Sombra en Q/E |
| `onimusha_warlords.ini` | **Onimusha: Warlords (PC)** | Samanosuke, Kaede | Espada/Guardia/Issen con ratón + **Toggle Absorber Almas ON** en Samanosuke |
| `dynasty_warriors_8.ini` | **Dynasty Warriors 8: Xtreme Legends** | Oficial | Combate completo con ratón + **Cámara 360° por ratón** (el port PC original no soporta ratón) |
| `chaos_legion.ini` | **Chaos Legion (2003 PC)** | Sieg, Arcia | Espada/Invocar Legión con ratón + Cámara por ratón para el clásico de Capcom |
| `god_hand_pcsx2.ini` | **God Hand (Emulador PCSX2)** | Gene | Juega al clásico de PS2 en PC con combos LMB/RMB, Esquiva Shift y Giro 180° en Q |

### ⚡ Bonus — Acción Moderna (También incluidos)
- `ninja_gaiden.ini` (*Ninja Gaiden: Master Collection* — Sigma 1, Sigma 2 y 3RE con cámara ratón)
- `bayonetta.ini` (*Bayonetta PC* — Bayonetta, Jeanne, Rosa)
- `mgr_revengeance.ini` (*Metal Gear Rising: Revengeance* — Raiden, Sam, Blade Wolf)
- `nier_automata.ini` (*NieR:Automata* — 2B, 9S, A2 con Toggle Disparo del Pod ON)
- `_TEMPLATE.ini` — Plantilla lista para copiar y adaptar a **cualquier otro juego viejo**.

---

## 📦 Dos Ediciones (Comparten la Misma Carpeta `profiles/*.ini`)

1. **`SlashKBM_Standalone_v2.1.0.zip`** *(GitHub)* — App nativa de Windows (`SlashKBM.exe`), sin dependencias, incluye **Probar Controles** con radar, asistente **`+ Nuevo Juego`** y aparece como `SlashKBM` en el Administrador de Tareas.
2. **`SlashKBM_AHK_v2.1.0.zip`** *(Nexus Mods y GitHub)* — Script 100% texto plano en **AutoHotkey v2** (`SlashKBM.ahk`), cero ejecutables, verificado `Safe to use ✓` en Nexus Mods; mismo motor de combate/cámara y mismos `profiles/*.ini` (interfaz más sencilla; plantillas nuevas en Bloc de Notas).

---

## 🛠️ Compilar y Probar desde Código Fuente

```powershell
# Compilar SlashKBM.exe
powershell -ExecutionPolicy Bypass -File .\build.ps1

# Ejecutar suite completa de pruebas + verificación visual + Windows Defender
powershell -ExecutionPolicy Bypass -File .\tests\test_suite.ps1
```

---

## 📄 Licencia
Licencia MIT — libre para usar, modificar y compartir perfiles `.ini` con la comunidad.
