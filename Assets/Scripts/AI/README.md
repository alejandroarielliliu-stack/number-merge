# Number Drop AI

## Resultado de la auditoría

La lógica completa de una partida ya estaba separada de Unity:

- `NumberDrop.Domain.BoardState` mantiene el tablero lógico 5x8 y calcula la celda de caída.
- `NumberDrop.Domain.MergeResolver` detecta componentes ortogonales, resuelve grupos simultáneos por oleada, conserva el superviviente preferido y aplica `V * 2^(n-1)`.
- `NumberDrop.Domain.GravityResolver` estabiliza cada columna después de cada oleada.
- `NumberDrop.Domain.ScoreCalculator` aplica `floor(resultValue * (wave + 3) / 4)`.
- `NumberDrop.Domain.TileGenerator` contiene las distribuciones Normal/Hard y los desbloqueos históricos.
- `NumberDrop.Application.GameSession.Drop()` ejecuta un turno lógico completo de forma síncrona: coloca, fusiona, aplica gravedad/cascadas, suma score, avanza `Current/Next` y evalúa game over.
- `NumberDrop.Presentation.SessionCoordinator` sólo envía el comando.
- `GamePresentationController` y `AnimationCoordinator` consumen el `TurnResult` después de que la lógica ya terminó.

Por tanto, `NumberDropSimulation` es un adaptador de `GameSession`; no contiene una segunda implementación de las reglas.

Línea base antes de AI:

- EditMode: 95/95.
- PlayMode: 68/68.

## Contrato de entrenamiento

- Observaciones: 44 floats.
  - Índices 0-39: tablero row-major, fila superior a inferior y columna izquierda a derecha.
  - Índice 40: ficha actual.
  - Índice 41: ficha siguiente.
  - Índice 42: máximo desbloqueado por el generador.
  - Índice 43: dificultad (`0=Normal`, `1=Hard`).
- Las fichas se codifican como exponente base 2 y se normalizan con `e/(e+16)`.
- Acciones: una rama discreta `[5]`, una acción por columna.
- Se enmascaran columnas llenas. Un tablero terminal cierra el episodio antes de otra decisión.
- Recompensa por turno: `ScoreGained / rewardScale`.
- Único término adicional: `terminalPenalty` al llegar a game over.
- Valores por defecto: `rewardScale=1024`, `terminalPenalty=-1`.
- `Max Step=0`: el episodio termina por el game over real, no por un límite artificial.

## Versiones

El proyecto usa Unity `6000.5.4f1`.

El release estable `com.unity.ml-agents 4.0.0` no compila en esta versión porque `GetInstanceID()` pasó a ser un error desde Unity 6000.3. `Packages/manifest.json` fija el commit oficial `960137726cb4585c32342b4abce9f803cf570731`, identificado por Unity como ML-Agents `4.0.3`; incluye el cambio oficial a `GetEntityId()` y usa Inference Engine `2.6.1`, ya presente en el proyecto.

Para el trainer de Python se mantiene el protocolo de Release 23. El entorno local validado usa:

- Python `3.10.11` x64 (compatible con el rango oficial `>=3.10.1, <=3.10.12`);
- `mlagents 1.1.0` y `mlagents-envs 1.1.0`;
- PyTorch `2.1.2+cpu` (ML-Agents requiere `>=2.1.1`);
- TensorBoard `2.20.0`;
- `setuptools 80.9.0`, fijado porque ML-Agents 1.1.0 todavía importa `pkg_resources`.

El Python base también está instalado de forma privada en `.python-3.10.11`; no modifica el Python global, `PATH`, el launcher ni las asociaciones de Windows.

Activa el entorno desde la raíz del proyecto:

```powershell
. .\Tools\AI\ActivateTrainingEnvironment.ps1
```

Los comandos `python --version`, `mlagents-learn --help`, `tensorboard --version` y `pip check` están validados. No se ejecutó PPO ni se conectó el trainer al build durante esta preparación.

## Entrenar en el Editor

1. Abre `Assets/Scenes/NumberDropTraining.unity`.
2. En PowerShell, desde la raíz del proyecto:

```powershell
.\.venv-mlagents\Scripts\Activate.ps1
mlagents-learn config/number_drop_ppo.yaml --run-id=numberdrop-ppo-v1
```

3. Cuando el trainer indique que espera a Unity, pulsa Play.

`NumberDropTrainingRoot` crea 32 entornos lógicos paralelos. No usa `Game.unity`, cámara, HUD, sprites, audio, partículas, guardado, animaciones, coroutines ni esperas de presentación.

Los Behavior Parameters creados en runtime son:

- Behavior Name: `NumberDrop`
- Vector Observation Size: `44`
- Stacked Vectors: `1`
- Continuous Actions: `0`
- Discrete Branches: `[5]`
- Behavior Type: `Default`
- Decision Period: `1`
- Max Step: `0`

## Entrenar headless

Construye un player que contiene exclusivamente la escena de entrenamiento:

```powershell
& 'C:\Program Files\Unity\Hub\Editor\6000.5.4f1\Editor\Unity.exe' `
  -batchmode -nographics `
  -projectPath 'C:\Users\Aleja\OneDrive\Documents\drop game\number drop' `
  -executeMethod NumberDrop.Editor.NumberDropAISetup.BuildHeadlessTrainingPlayer `
  -numberDropTrainingOutput 'C:\Users\Aleja\OneDrive\Documents\drop game\number drop\Builds\Training\NumberDropTraining.exe' `
  -quit `
  -logFile 'C:\Users\Aleja\OneDrive\Documents\drop game\number drop\Logs\AI-Headless-Build.log'
```

Entrena con el ejecutable:

```powershell
.\Tools\AI\StartTraining.ps1
```

Puedes indicar otro run-id con `.\Tools\AI\StartTraining.ps1 -RunId otro-id`. Reanuda el run predeterminado con `.\Tools\AI\ResumeTraining.ps1` y abre las métricas con `.\Tools\AI\StartTensorBoard.ps1`.

El ejecutable ya contiene 32 agentes; aumenta `parallelEnvironments` sólo después de medir CPU y memoria.

## Cargar y evaluar un modelo

1. Copia `results/<run-id>/NumberDrop.onnx` a `Assets/Scripts/AI/Models/NumberDrop.onnx`.
2. Abre `Assets/Scenes/NumberDropTraining.unity`.
3. Selecciona `NumberDropTrainingRoot`.
4. En `NumberDropTrainingBootstrap`, asigna el asset ONNX a `Inference Model`.
5. Activa `Evaluation Mode`, define `Evaluation Games` y `Evaluation Seed Start`, y guarda la escena.
6. Pulsa Play.

El informe `number-drop-evaluation.json` compara:

- política aleatoria;
- heurística determinista;
- modelo entrenado;

usando exactamente las mismas semillas. Incluye media, mediana, desviación estándar, percentiles 10/90, turnos, máxima ficha y tasas de alcanzar 512/1024/2048/4096.

Para evaluar un build con el modelo ya asignado en la escena:

```powershell
.\Builds\Training\NumberDropTraining.exe `
  -batchmode -nographics `
  --numberdrop-evaluation-output 'C:\temp\number-drop-evaluation.json' `
  --numberdrop-evaluation-quit `
  -logFile 'C:\temp\number-drop-evaluation.log'
```

`Game.unity` no se modifica. Conectar el modelo al juego humano debe hacerse en una fase posterior mediante un coordinador que traduzca la acción elegida a `SessionCoordinator.TryDrop`; no se debe reutilizar el entorno de entrenamiento como una segunda partida dentro de esa escena.

## Validaciones

```powershell
& 'C:\Program Files\Unity\Hub\Editor\6000.5.4f1\Editor\Unity.exe' `
  -batchmode -nographics `
  -projectPath 'C:\Users\Aleja\OneDrive\Documents\drop game\number drop' `
  -executeMethod NumberDrop.Editor.NumberDropAISetup.ValidateTrainingScene `
  -quit
```

Smoke del player headless, sin trainer:

```powershell
.\Builds\Training\NumberDropTraining.exe `
  -batchmode -nographics `
  --numberdrop-smoke-episodes 2 `
  -logFile 'C:\temp\number-drop-smoke.log'
```

En smoke, los agentes usan la heurística y el proceso se cierra con código 0 después del número indicado de episodios lógicos completos.

## AI Showcase y diagnóstico cualitativo

La escena `Assets/Scenes/NumberDropAIShowcase.unity` es una copia aislada de
presentación. No forma parte de las escenas normales del juego y no modifica
`Game.unity`. Consume directamente `GameSession.Drop()` y el mismo encoder de
44 observaciones y máscara de cinco columnas usados durante el entrenamiento.

Los modelos preservados son:

- `Assets/Models/NumberDrop/PPO-8M.onnx`;
- `Assets/Models/NumberDrop/PPO-10M.onnx`.

Abre el player manual desde la raíz del proyecto:

```powershell
.\Tools\AI\StartAIShowcase.ps1
```

Opciones:

```powershell
.\Tools\AI\StartAIShowcase.ps1 -Policy ppo8m -Speed 5
.\Tools\AI\StartAIShowcase.ps1 -Policy heuristic -Instant
.\Tools\AI\StartAIShowcase.ps1 -Policy random -DiagnosticsOff
```

La ventana permite iniciar/reiniciar, pausar/reanudar, avanzar un turno,
seleccionar X1/X2/X5, alternar el modo instantáneo, cambiar entre PPO-8M,
PPO-10M, heurístico y aleatorio, introducir una semilla y mostrar u ocultar el
diagnóstico. Cambiar de política reinicia la misma semilla para que la
comparación sea reproducible.

Cada partida escribe una traza CSV nueva, sin sobrescribir trazas anteriores.
Incluye el tablero antes/después, bloque actual/siguiente, máscara, acción,
score, cascadas, diagnóstico contrafactual, probabilidades y sondas de
simetría. Las tandas de Fase 3 están en
`Artifacts/AI/phase-3-diagnostic/`.
