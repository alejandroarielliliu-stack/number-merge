# <img src="Assets/_NumberDrop/Art/Icons/AppIcon.png" width="40" align="absmiddle" alt="Number Drop icon" /> Number Drop (Number Merge)

Juego de puzzle arcade **5×6** para **Android** desarrollado en **Unity 6 (`6000.5.4f1`, URP 2D)** con arquitectura limpia en C#, audio procedural musical, respuesta háptica nativa, animaciones calibradas a **60 FPS** y suite automatizada de **133 pruebas unitarias**.

[![Release v0.1.6](https://img.shields.io/badge/Release-v0.1.6%20APK-29A443?style=for-the-badge&logo=android&logoColor=white)](https://github.com/alejandroarielliliu-stack/number-merge/releases/latest)
[![Unity 6000.5](https://img.shields.io/badge/Unity-6000.5.4f1%20URP%202D-17181C?style=for-the-badge&logo=unity&logoColor=white)](#compilar-desde-unity)
[![Tests 133/133](https://img.shields.io/badge/Tests-133%2F133%20PASS-56CCF2?style=for-the-badge)](#pruebas-y-validación)

---

## Descargar APK (Android)

Descarga la última versión lista para instalar en dispositivos **Android 8.0+ (API 26+, ARM64)**:

- **Último Release (`v0.1.6`):** [Descargar `NumberDrop-v0.1.6.apk` (~50 MB)](https://github.com/alejandroarielliliu-stack/number-merge/releases/download/v0.1.6/NumberDrop-v0.1.6.apk)
- **Todas las versiones:** [GitHub Releases](https://github.com/alejandroarielliliu-stack/number-merge/releases)

---

## Capturas

| Menú de inicio | Partida en curso (5×6) | Continuar partida | Secuencia Game Over |
| :---: | :---: | :---: | :---: |
| <img src="Assets/_NumberDrop/Documentation/Screenshots/ReferenceRedesignV4/720x1600_Menu_Hard.png" width="190" alt="Menú de inicio" /> | <img src="Assets/_NumberDrop/Documentation/Screenshots/ReferenceRedesignV4/720x1600_ReferenceComparison.png" width="190" alt="Gameplay 5x6" /> | <img src="Assets/_NumberDrop/Documentation/Screenshots/ReferenceRedesignV4/720x1600_ContinueModal.png" width="190" alt="Modal continuar" /> | <img src="Assets/_NumberDrop/Documentation/Screenshots/ReferenceRedesignV4/720x1600_GameOver_Phase4_Complete.png" width="190" alt="Game Over" /> |

---

## Características principales

- **Tablero 5×6 con fusiones en cascada y *Overflow Merge*:**
  - Los bloques con el mismo valor que se tocan ortogonalmente se combinan y duplican su valor en cascada (`2 → 4 → 8 → ... → 1024 → 2048 → 8192 → 16k+` con soporte `BigInteger`).
  - **Overflow Merge:** si una columna está llena pero el bloque superior coincide con la ficha actual, aún puedes soltarlo para fusionarlo y abrir espacio.
- **10 Deshacer (Undo) por partida:**
  - Historial determinista de hasta **10 turnos consecutivos**, persistido entre sesiones y restaurado al iniciar una nueva partida.
- **3 Dificultades independientes (`Fácil`, `Medio`, `Difícil`):**
  - Selector interactivo en el menú inicial con mascota animada.
  - **1 slot de partida guardada independiente por dificultad** con modal *"¿Continuar tu juego anterior?"*.
  - Récords separados por dificultad: **HOY** (diario con reinicio automático por fecha), **SEMANA** (ISO-8601) y **RÉCORD** global.
- **Animaciones y VFX calibrados a 60 FPS:**
  - Caída a velocidad lineal constante (`~62 ms/fila`) con estela recortada limpiamente al borde superior del tablero y retracción física al aterrizar.
  - Aterrizaje rígido sin squash-and-stretch + chispas orgánicas en el borde inferior.
  - Absorción translúcida en merge, pop `1.15×` en paralelo con la gravedad, nube compacta de cuadrados ahumados multi-tono + estrellitas blancas y vuelo translúcido `Next → Current`.
  - Secuencia de Game Over con desaturación progresiva del tablero, lluvia de cuadrados y tarjeta crema con píldoras escalonadas y corona.
- **Audio procedural y háptica nativa Android:**
  - 16 efectos WAV sintetizados a **44.1 kHz PCM** (clics de UI, caída, aterrizaje, escala pentatónica de Do mayor ascendente por nivel de combo, Undo, nuevo récord y Game Over).
  - Vibración háptica corta nativa (**Android API 26+ `VibrationEffect.createOneShot`**) diferenciada para aterrizaje y niveles de combo, configurable desde Ajustes.
- **Generador determinista PCG32** y guardado atómico JSON con checksum SHA-256, backup de respaldo y migración retrocompatible.

---

## Tabla de dificultades

| Dificultad | Rango inicial | Pesos iniciales | Progresión de fichas altas |
| :--- | :---: | :---: | :--- |
| **Fácil** | `2 .. 16` | `{35, 30, 22, 13}` | Escala suavemente según tu bloque máximo |
| **Medio** | `2 .. 32` | `{26, 26, 22, 16, 10}` | Balance clásico con desbloqueo progresivo |
| **Difícil** | `2 .. 64` | `{20, 24, 22, 18, 11, 5}` | Ritmo intenso desde el primer turno |

---

## Arquitectura del proyecto

El código sigue una separación modular por capas bajo `Assets/_NumberDrop/`:

```text
Assets/_NumberDrop/
├── Config/                  # ScriptableObjects (Board, Animation, Audio, VisualTheme, GameConfig)
├── Runtime/
│   ├── Domain/              # Reglas puras 5×6, BoardState, MergeResolver, GravityResolver, PCG32, BigInteger
│   ├── Application/         # GameSession, historial Undo (10), comandos Save/Load, récords diarios/semanales
│   ├── Infrastructure/      # Persistencia atómica JSON + checksum, migración de saves, UserSettings, Audio/Haptics
│   └── Presentation/        # BoardView, AnimationCoordinator, MergeFeedbackPool, HUD, Menú, Game Over, Input
├── Editor/                  # Setup/reparación automática de escenas y prefabs, SFX generator, Validador y Android Build
├── Tests/
│   ├── EditMode/            # Pruebas de dominio, generador, Undo, presentación y animaciones
│   ├── Infrastructure/      # Pruebas de serialización, checksums, corrupción, slots por dificultad y migración
│   └── PlayMode/            # Pruebas de integración en escena
└── Scenes/                  # Boot.unity y Game.unity
```

---

## Compilar desde Unity

### Requisitos
- **Unity `6000.5.4f1`** con módulo **Android Build Support** (SDK, NDK y OpenJDK incluidos).

### Pasos
1. Clona el repositorio y ábrelo en **Unity Hub**:
   ```bash
   git clone https://github.com/alejandroarielliliu-stack/number-merge.git
   ```
2. En el menú superior de Unity tienes todas las utilidades automatizadas:
   - `Tools → Number Drop → Build or Repair Project`: regenera configuración, fuentes SDF, sprites, clips SFX, prefabs y escenas (`Boot` y `Game`).
   - `Tools → Number Drop → Run All EditMode Tests`: ejecuta las pruebas EditMode + Infrastructure.
   - `Tools → Number Drop → Build Android Release APK`: compila el APK Release IL2CPP ARM64 en `Builds/Android/`.

---

## Pruebas y validación

- **Suite automatizada:** `131 / 131` pruebas pasando (`NumberDrop.Tests.EditMode` + `NumberDrop.Tests.Infrastructure`).
- **Validador estructural:** `NumberDropProjectValidator.ValidateAllBatch` verifica escenas, prefabs, `CanvasScaler`, `AudioSource` pool, configuración Android (Portrait, IL2CPP, ARM64, API 26+) y parámetros de animación.

---

## Autor

Desarrollado por **Alejandro Li** — [github.com/alejandroarielliliu-stack](https://github.com/alejandroarielliliu-stack)
