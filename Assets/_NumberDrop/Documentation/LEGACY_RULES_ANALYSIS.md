# NUMBER DROP — análisis de reglas del proyecto Pygame

Fecha del análisis: 2026-07-22  
Proyecto fuente (solo lectura): `C:\Users\Aleja\OneDrive\Documents\drop game 2.0`  
Destino previsto: Unity 6000.5.4f1, Universal 2D, Android Portrait

## 1. Alcance y criterio de autoridad

Este documento extrae el contrato funcional del juego Pygame anterior. No propone copiar su renderizador, ciclo principal, integración Android, jerarquía de escenas ni soluciones específicas de SDL/Pygame.

Jerarquía usada para resolver contradicciones:

1. Pruebas automatizadas del modelo.
2. Código ejecutable del modelo y de la aplicación.
3. Comportamiento visible en las capturas de referencia.
4. README y documentación narrativa.

Etiquetas empleadas:

- **CONFIRMADO**: está expresado por código ejecutable y/o una prueba automatizada.
- **INFERIDO**: se deduce del comportamiento o de la ausencia de otra ruta, pero no tiene un contrato explícito suficiente.
- **DECISIÓN UNITY**: el legado no puede decidirlo o la especificación de Unity exige un comportamiento nuevo.

Fuentes principales:

- `src/core/config.py`
- `src/game/board.py`
- `src/game/game_rules.py`
- `src/game/merge_resolver.py`
- `src/game/game_session.py`
- `src/game/tile_generator.py`
- `src/game/scoring.py`
- `src/game/undo_manager.py`
- `src/services/save_manager.py`
- `src/services/settings_manager.py`
- `src/scenes/game_scene.py`
- `src/animation/presentation.py`
- `tests/test_model_*.py`
- `artifacts/menu_preview.png`, `game_preview.png` y `settings_preview.png`

## 2. Resumen normativo

Number Drop usa un tablero determinista de 5 columnas por 8 filas. Se deja caer una ficha en una columna; cae hasta la celda vacía más baja. A continuación se resuelven, por oleadas, todos los componentes conectados de fichas iguales. Una oleada fusiona componentes completos, calcula sus puntos, aplica gravedad vertical y repite hasta que el tablero queda estable. No hay victoria ni tope de valor configurado. La partida termina cuando, después de estabilizar, el tablero está completamente lleno.

La regla predeterminada conecta vecinos ortogonales: abajo, izquierda, derecha y arriba. Las diagonales nunca conectan. Existe además el ajuste heredado `DOWN_ONLY`, cuyo comportamiento real es **solo vertical en ambos sentidos** (abajo y arriba), no únicamente hacia abajo.

## 3. Reglas extraídas

### 3.1 Dimensiones, coordenadas y orientación

**CONFIRMADO**

- Tablero lógico: 5 columnas × 8 filas (`BOARD_COLUMNS = 5`, `BOARD_ROWS = 8`; `src/core/config.py:19-20`).
- `row = 0` es la fila superior y `row = 7` la inferior.
- `column = 0` es la columna izquierda y `column = 4` la derecha.
- La gravedad incrementa la fila y compacta cada columna hacia la fila 7.
- El orden relativo vertical de las fichas de una columna se conserva durante la gravedad (`src/game/board.py:94-113`).
- Una ficha nueva busca una celda desde la fila 7 hacia la 0 y ocupa la primera vacía (`src/game/board.py:52-57`).
- El tablero comienza vacío.

**Referencia visual confirmada**

- Lienzo virtual Pygame: 864 × 1920; ventana de desarrollo: 432 × 960 (`src/core/config.py:9-12`).
- Rectángulo exterior del tablero en el lienzo 864 × 1920: `(48, 630, 768, 890)`.
- Rectángulo interior: 14 unidades de margen por lado, resultando aproximadamente `(62, 644, 740, 862)`.
- Cada columna lógica ocupa 148 unidades virtuales; cada fila 107.75.
- Ficha visual aproximada: 138 × 97 unidades virtuales.
- La ficha actual se presenta centrada en `y = 526`, encima del tablero (`src/graphics/layout.py:18-65`).

**DECISIÓN UNITY propuesta**

- Mantener las proporciones, pero expresarlas sobre Canvas Scaler 432 × 960: tablero exterior aproximado `(24, 315, 384, 445)` antes de aplicar Safe Area.
- El modelo no conocerá píxeles, anchors, Canvas ni coordenadas de mundo.

### 3.2 Valores posibles

**CONFIRMADO**

- Las fichas generadas son potencias de 2, comenzando por 2.
- Distribución inicial: `2, 4, 8, 16, 32`.
- Una fusión solo ocurre entre fichas de igual valor.
- No existe valor de victoria ni máximo artificial en las reglas.
- El generador puede habilitar potencias mayores de 32 progresivamente.
- Los colores para valores superiores a 2048 se calculan algorítmicamente (`src/graphics/theme.py:36-45`).
- El modelo Pygame usa enteros arbitrariamente grandes de Python.

**DECISIÓN UNITY propuesta**

- Usar `System.Numerics.BigInteger` dentro de `TileValue` y para puntuaciones, serializando como cadenas decimales invariantes. Esto conserva la ausencia real de límite y evita overflow silencioso de `int`/`long` bajo IL2CPP.

### 3.3 Generador inicial y dificultades

**CONFIRMADO** (`src/game/difficulty.py:18-31`; pruebas en `tests/test_model_generation_and_progression.py:24-40`)

| Modo | Valores iniciales | Pesos |
|---|---|---|
| Normal | 2, 4, 8, 16, 32 | 38, 30, 18, 10, 4 |
| Difícil | 2, 4, 8, 16, 32 | 25, 27, 23, 17, 8 |

Los pesos iniciales suman 100, por lo que también representan porcentajes al comienzo de una partida.

- Se generan inmediatamente dos valores al crear la sesión: ficha actual y ficha siguiente.
- El generador es determinista cuando recibe la misma seed y conserva/restaura su estado completo.
- Normal y Difícil tienen una oportunidad de undo cada uno.
- La velocidad de animación declarada es 1.0 para ambos modos; la dificultad no cambia timings lógicos ni visuales.

### 3.4 Progresión del generador

**CONFIRMADO** (`src/game/tile_generator.py:11-21`)

El valor máximo generable depende del mayor bloque actualmente presente después de resolver una jugada:

| Mayor bloque alcanzado | Máximo generable |
|---:|---:|
| 0–127 | 32 |
| 128–511 | 64 |
| 512–4095 | 128 |
| 4096–65535 | 256 |
| 65536–2097151 | 512 |
| 2097152–134217727 | 1024 |

El algoritmo continúa sin una tabla finita:

1. `maximum = 32`.
2. Primer umbral `unlockAt = 128` y factor `growth = 4`.
3. Mientras `highest >= unlockAt`: duplicar `maximum`, multiplicar `unlockAt` por `growth` y duplicar `growth`.

Al habilitar valores mayores de 32, cada peso nuevo es la mitad del anterior:

- Normal: 64→2, 128→1, 256→0.5, 512→0.25…
- Difícil: 64→4, 128→2, 256→1, 512→0.5…

Estos pesos se añaden a los iniciales y luego se normalizan implícitamente por selección ponderada. Por tanto, desde que aparece 64, los pesos dejan de ser porcentajes literales de un total 100.

El desbloqueo se aplica al **nuevo bloque siguiente** inmediatamente después de la jugada que alcanza el umbral (`tests/test_model_generation_and_progression.py:100-117`).

### 3.5 Colocación de una ficha

**CONFIRMADO** (`src/game/game_session.py:83-100`)

1. Rechazar si la partida ya terminó.
2. Rechazar si la columna no es un entero de 0 a 4.
3. Rechazar si la columna está llena.
4. Capturar el snapshot para undo.
5. Reiniciar el contador de cascada de puntuación.
6. Crear la ficha con el valor actual y un ID monotónico.
7. Colocarla directamente en la celda vacía más baja de la columna.
8. Resolver todas las oleadas de fusión y gravedad.
9. Avanzar la cola: la ficha siguiente pasa a ser actual y se genera una nueva siguiente.
10. Evaluar game over.

Una jugada rechazada no modifica tablero, score, cola, RNG, ID siguiente ni snapshot de undo.

### 3.6 Compatibilidad y conectividad

**CONFIRMADO** (`src/game/game_rules.py:8-36`; `src/game/merge_resolver.py:22-47`)

Modo predeterminado `ADJACENT`:

- Conecta fichas iguales mediante vecinos ortogonales.
- Prioridad declarada: abajo `(1,0)`, izquierda `(0,-1)`, derecha `(0,1)`, arriba `(-1,0)`.
- Las diagonales no conectan.

Modo `DOWN_ONLY` (nombre técnico heredado):

- Solo conecta verticalmente: abajo y arriba.
- Ignora por completo vecinos horizontales.
- La etiqueta visible correcta es “SOLO VERTICAL”.

No se permite conectar fichas de valores distintos.

### 3.7 Regla de componente completo

**CONFIRMADO** (`src/game/merge_resolver.py:22-47, 82-92`; `tests/test_model_merges_and_scoring.py:23-35`)

Cada componente conectado completo de `n` fichas iguales de valor `V` se transforma en una sola ficha:

`resultado = V × 2^(n - 1)`

Ejemplos:

| Componente | Resultado |
|---|---:|
| 2 + 2 | 4 |
| 2 + 2 + 2 | 8 |
| 2 + 2 + 2 + 2 | 16 |
| 8 + 8 + 8 | 32 |

Esto no equivale a la regla estándar de 2048 para grupos impares: tres fichas de 2 forman directamente un 8, no un 4 más un 2.

### 3.8 Superviviente, prioridad y desempates

**CONFIRMADO** (`src/game/merge_resolver.py:49-105`)

La ficha superviviente conserva su ID y posición; las demás son absorbidas.

Prioridad del superviviente:

1. En la primera oleada, si el componente contiene la ficha recién soltada, sobrevive esa ficha.
2. En oleadas posteriores, se prefieren los supervivientes producidos por la oleada anterior, en el mismo orden en que fueron emitidos.
3. Si no hay ficha preferida en el componente:
   - elegir la ficha más baja (mayor fila);
   - después, la más cercana al centro horizontal medio del componente;
   - después, la situada más a la izquierda;
   - finalmente, el ID menor.

Orden de las fichas absorbidas dentro del registro/animación:

1. Vecino directo inferior.
2. Vecino directo izquierdo.
3. Vecino directo derecho.
4. Vecino directo superior.
5. Resto por distancia Manhattan, fila, columna e ID.

Este último orden afecta el `TurnResult` y la presentación, pero no el valor matemático resultante.

### 3.9 Grupos simultáneos y orden de resolución

**CONFIRMADO** (`src/game/merge_resolver.py:49-92`; `tests/test_model_merges_and_scoring.py:55-77`)

- Una oleada detecta **todos** los componentes compatibles existentes en el tablero.
- Los componentes son disjuntos y se resuelven dentro de la misma oleada lógica.
- Todos los grupos de una oleada comparten el mismo multiplicador de score.
- El componente que contiene una ficha preferida se registra antes.
- Los demás se ordenan por su primera celda en recorrido superior-izquierdo (`row * columns + column`).
- En cascadas, el orden de los supervivientes de la oleada anterior determina la prioridad de componentes preferidos.

Aunque la implementación muta componentes disjuntos secuencialmente, el resultado lógico de la oleada es simultáneo porque ningún componente comparte fichas con otro.

### 3.10 Cascadas y gravedad

**CONFIRMADO** (`src/game/game_session.py:102-126`)

Por cada oleada:

1. Resolver todos los componentes compatibles.
2. Calcular puntos para todos los resultados de esa oleada.
3. Aplicar gravedad vertical a todo el tablero.
4. Marcar como preferidos los supervivientes de la oleada.
5. Buscar una nueva oleada.

Se repite hasta que ya no exista ningún componente compatible. El valor predeterminado `allow_chain_merges` es `true`.

Existe una opción interna para detenerse tras la primera oleada, pero no se expone en la UI heredada. Para Unity se propone conservarla como configuración de desarrollo, con valor predeterminado `true`, no como ajuste normal del jugador.

### 3.11 Puntuación

**CONFIRMADO** (`src/game/scoring.py:21-38`; `tests/test_model_merges_and_scoring.py:134-144`)

- Soltar una ficha sin fusionar concede 0 puntos.
- Cada grupo fusionado concede puntos en función del valor resultante.
- El contador de oleada comienza en 1 para cada jugada aceptada.
- Fórmula por grupo:

`points = floor(resultValue × (wave + 3) / 4)`

| Oleada | Multiplicador |
|---:|---:|
| 1 | 100 % |
| 2 | 125 % |
| 3 | 150 % |
| 4 | 175 % |
| 5 | 200 % |

El redondeo hacia abajo se aplica individualmente a cada resultado. Si una oleada fusiona varios grupos, se suman sus puntos.

Ejemplo confirmado: resultados 16 en oleada 1 y 64 en oleada 2 producen `16 + 80 = 96` puntos.

### 3.12 Game over y ausencia de victoria

**CONFIRMADO** (`src/game/board.py:115-119`; `src/game/game_session.py:130-136`)

- No hay condición de victoria.
- Después de completar todas las cascadas, hay game over si las cinco celdas de la fila superior están ocupadas.
- Como el tablero válido está compactado, esto equivale a las 40 celdas ocupadas.
- No se realiza un lookahead especial por valor de la siguiente ficha: si existe cualquier celda vacía, existe al menos una columna válida.
- Intentar una columna llena no termina la partida si otra columna todavía admite una ficha.
- Al terminar, se muestra puntuación, mejor bloque y récord global.

### 3.13 Ficha actual y “siguiente bloque”

**CONFIRMADO** (`src/game/game_session.py:50-62, 128-135`)

- Al empezar una sesión se generan `current` y `next`, en ese orden.
- La ficha actual se puede desplazar visualmente sobre las columnas.
- Al aceptar una jugada, `current = old next`.
- Después de resolver la jugada y calcular el mayor valor del tablero, se genera el nuevo `next` con la progresión actualizada.
- Una jugada rechazada no avanza la cola ni el RNG.
- La UI muestra el siguiente bloque permanentemente.

### 3.14 Undo

**CONFIRMADO** (`src/game/undo_manager.py`; `tests/test_model_undo_restart.py`)

- Hay una oportunidad de undo por partida en Normal y Difícil.
- Mientras no se haya gastado, cada jugada aceptada reemplaza el snapshot anterior; por ello undo restaura la jugada aceptada más reciente.
- Una jugada rechazada no reemplaza el snapshot.
- Undo restaura:
  - tablero;
  - puntuación de la partida;
  - ficha actual;
  - ficha siguiente;
  - estado exacto del RNG;
  - siguiente ID de ficha;
  - estado de game over.
- La oportunidad se consume al restaurar y no puede usarse otra vez hasta reiniciar o comenzar otra partida.
- El récord global alcanzado no disminuye al deshacer.
- El snapshot pendiente de undo se guarda y puede usarse después de restaurar la aplicación.

**Comportamiento heredado importante**

- `Progression` (turnos jugados, merges totales y mayor ficha histórica) no forma parte del snapshot de undo y por tanto permanece monotónica.
- El récord semanal/global actualizado antes del undo tampoco disminuye.

**DECISIÓN UNITY propuesta**

- Conservar ese comportamiento: undo revierte la partida y el RNG, pero no logros/estadísticas/records históricos.

### 3.15 Reinicio

**CONFIRMADO** (`src/game/game_session.py:166-177`; `tests/test_model_undo_restart.py:61-80`)

- Requiere confirmación desde la UI.
- Vacía el tablero sin cambiar sus dimensiones.
- Pone el score de la partida en 0.
- Conserva el récord global.
- Conserva dificultad, reglas y progresión.
- Restablece una oportunidad de undo, pero sin snapshot disponible.
- Reinicia IDs de fichas desde 1.
- Genera una nueva ficha actual y una nueva siguiente.
- Continúa el flujo existente del RNG; no vuelve a sembrarlo.
- Sale del estado game over.

### 3.16 Récords y progresión persistente

**CONFIRMADO**

- Récord global: máximo score alcanzado; no disminuye por undo o reinicio.
- Récord semanal: máximo score observado durante la semana ISO local `YYYY-WW`; vuelve a 0 cuando cambia la semana (`src/services/weekly_score.py`).
- Progresión persistente:
  - mayor ficha histórica;
  - turnos aceptados;
  - cantidad de registros de merge;
  - flag de modo difícil.

**Contradicción heredada confirmada**

- Existe `HARD_MODE_UNLOCK_SCORE = 4096` y lógica de desbloqueo.
- Sin embargo, `hard_mode_unlocked` comienza en `true`, el guardado fuerza `true` y el menú siempre ofrece Difícil.
- El comportamiento efectivo es: **Difícil disponible desde el inicio**.

### 3.17 Guardado y restauración

**CONFIRMADO** (`src/game/game_session.py:179-245`; `src/services/save_manager.py`; `src/app.py:262-313`)

Datos de la sesión:

- tablero y fichas con IDs/valores/coordenadas;
- dificultad;
- modo y parámetros de reglas;
- score y récord;
- ficha actual y siguiente;
- siguiente ID;
- estado completo del RNG;
- game over;
- contador y snapshot de undo;
- progresión.

Metadatos externos:

- récord global;
- semana ISO y récord semanal;
- progresión;
- partida activa o `null`.

Comportamiento:

- JSON con envelope de versión 1.
- Escritura temporal, `fsync` y reemplazo atómico.
- Copia `.bak` de la última versión primaria válida.
- Si el primario está corrupto, intenta recuperar y reparar desde backup.
- Si ambos fallan, usa defaults seguros.
- La sesión se valida estructuralmente al cargar.
- Se guarda al crear/mostrar gameplay, después de una jugada aceptada, undo, reinicio, pausa, background y cierre.
- Una jugada rechazada no dispara guardado.
- El modelo se guarda inmediatamente después del commit lógico, antes de que termine la animación.
- Al hacer game over se conserva el récord, pero `active_game` pasa a `null`.
- El menú presenta “Continuar” cuando hay una partida activa válida.

### 3.18 Ajustes disponibles

**Persistentes y confirmados** (`src/services/settings_manager.py`)

- Sonidos: on/off, predeterminado on.
- Música: on/off, predeterminado on.
- “Vibración”: on/off, predeterminado on.
- Volumen común: 0.0–1.0, predeterminado 1.0, pasos UI de 0.1.
- Modo de fusión: `ADJACENT` predeterminado o `DOWN_ONLY`/solo vertical.
- Un cambio de modo de fusión solo afecta partidas nuevas.

**UI heredada, no persistente**

- FPS: ciclo 60 → 30 → sin límite → 60.
- Mostrar métricas.
- Motion probe de diagnóstico.

**Aclaración confirmada**

- La “vibración” heredada controla shake visual y efectos secundarios; el código no produce haptics físicos del dispositivo.

### 3.19 Timings y animaciones

**CONFIRMADO** (`src/core/config.py:28-35`; `src/animation/presentation.py`)

| Animación | Duración/regla |
|---|---|
| Caída | Interpolación de 0.18 a 0.42 s según distancia; fila 7 usa 0.42 s |
| Impacto | 0.10 s |
| Fusión/movimiento/pop | 0.17 s efectivos |
| Gravedad | `0.16 + 0.018 × mayor número de filas recorridas` s |
| Fade de game over | 0.35 s |
| Etiqueta flotante de puntos | 0.52 s |

- Caída y gravedad usan `ease-in quadratic`.
- La absorción de merge usa `ease-out cubic`.
- La ficha superviviente cambia visualmente al valor nuevo al 45 % del paso de fusión.
- El impacto comprime verticalmente y expande horizontalmente.
- Cada oleada reproduce: merge y, si hubo movimientos, gravedad.
- La secuencia completa es: caída → impacto → [merge → gravedad] por oleada → complete.
- Las posiciones permanecen float durante la animación y solo se redondean al rasterizar.
- La animación consume un `TurnRecord` ya resuelto y no modifica el modelo.
- Pausar/cancelar transitorios sincroniza inmediatamente la vista con el snapshot lógico final; no reanuda animaciones pendientes.

**Detalle no contractual del legado**

- `MERGE_MOVE_DURATION = 0.11` está declarado, pero no se usa; el comportamiento efectivo usa 0.17 s para el paso completo de fusión.

### 3.20 Controles

**Touch y mouse confirmados** (`src/input/input_manager.py`; `src/scenes/game_scene.py:154-202`)

- Press/touch dentro de la zona de interacción selecciona la columna bajo el puntero.
- Arrastrar horizontalmente actualiza continuamente la columna y la posición visual de la ficha actual.
- Soltar deja caer en la columna seleccionada.
- Un toque sin desplazamiento también deja caer al soltar.
- Solo el primer puntero activo posee el gesto; dedos adicionales se ignoran hasta terminar.
- Salir del viewport cancela el gesto y no deja caer.
- Los eventos de mouse sintetizados por touch se deduplican.
- Los botones requieren begin y end dentro del mismo botón con el mismo puntero.
- La columna inicial seleccionada es la central, índice 2.

**Teclado confirmado**

- `A` o izquierda: columna anterior.
- `D` o derecha: columna siguiente.
- Espacio, `S`, abajo o Enter: soltar.
- `U`: undo.
- `R`: abrir confirmación de reinicio.
- Escape o `P`: pausa.
- Back de Android se traduce a Escape.

`DRAG_THRESHOLD = 12` está declarado, pero no participa en la decisión de caída. No hay un umbral mínimo de swipe en el comportamiento efectivo.

### 3.21 Estilo visual

**CONFIRMADO por código y capturas**

- Orientación vertical 9:20.
- Fondo casi negro con degradado muy sutil y marcos redondeados concéntricos.
- Paneles gris azulado oscuro y bordes suaves.
- Acento violeta para marca, modo normal y acciones primarias.
- Acento rojo/rosa para modo difícil y acciones destructivas.
- Fichas rectangulares redondeadas, sombra negra inferior y highlight horizontal superior.
- Números grandes blancos en negrita con sombra negra.
- Color fijo diferenciado para 2–2048 y color HSL determinista para valores superiores.
- Columna seleccionada con overlay oscuro translúcido.
- Ghost de la posición de aterrizaje.
- Header con modo, récord global, récord semanal y score.
- Ficha siguiente en un panel a la derecha; ficha actual flotante sobre el tablero.
- Botones touch grandes, texto en español y uso predominante de mayúsculas.
- Fuente heredada: GNU FreeFont `FreeSansBold`, GPL-3.0-or-later con excepción de embedding (`assets/fonts/LICENSE.txt`).

**DECISIÓN UNITY propuesta**

- Reproducir la identidad visual con uGUI, TextMeshPro, sprites blancos tintados y rectángulos redondeados generados por el setup. No copiar rasterización, cachés ni superficies Pygame.
- La fuente final puede sustituirse por una fuente compatible con TMP y licencia adecuada; el look debe conservar peso alto y legibilidad.

## 4. Contrato exacto propuesto para Unity

Salvo las decisiones pendientes de la sección 5, este es el contrato que debe implementar y probar el Domain de Unity.

### 4.1 Estado

1. `BoardState` contiene 8 filas, 5 columnas y hasta 40 fichas.
2. `BoardPosition` usa `(row, column)`, origen arriba-izquierda.
3. `TileValue` representa enteros positivos; la producción normal usa potencias de 2.
4. Cada ficha tiene un ID único y monotónico dentro de la partida.
5. `GameSession` contiene tablero, dificultad, reglas, score, récord, current, next, RNG, undo, progresión y estado de partida.

### 4.2 Transacción Drop

1. Validar estado, tipo/rango de columna y capacidad.
2. Si se rechaza, devolver `TurnResult.Rejected` sin ninguna mutación observable.
3. Capturar undo antes del commit.
4. Colocar `current` en la celda vacía más baja.
5. Resolver oleadas globales deterministas.
6. En cada oleada: resolver componentes → puntuar → gravedad.
7. Repetir hasta estabilidad.
8. Avanzar `current = next`.
9. Calcular progresión desde el tablero final y generar el nuevo `next`.
10. Evaluar game over por tablero lleno.
11. Emitir un `TurnResult` inmutable con snapshots inicial/final, spawn/drop, merges ordenados, gravedad por fase, puntos, game over y next.

El modelo debe quedar actualizado completamente antes de iniciar cualquier animación.

### 4.3 Fusión

1. Default: conectividad ortogonal.
2. Alternativa: conectividad vertical bidireccional.
3. Componentes de tamaño 1 no fusionan.
4. Cada componente de `n` fichas `V` produce `V × 2^(n-1)`.
5. Aplicar exactamente las reglas de superviviente y desempate de la sección 3.8.
6. Resolver todos los componentes de una oleada con multiplicador común.
7. Repetir oleadas con gravedad entre ellas.

### 4.4 Generación

1. Implementar los perfiles de pesos exactos de Normal y Difícil.
2. Implementar los umbrales progresivos exactos.
3. Los nuevos valores posteriores a 32 reciben la mitad del peso anterior.
4. El estado del PRNG debe ser explícito, serializable y restaurable.
5. Repetir seed + mismas órdenes debe producir el mismo historial dentro de la misma versión de reglas.

### 4.5 Score

1. Reiniciar el índice de oleada por jugada.
2. Usar `floor(resultValue × (wave + 3) / 4)` por grupo.
3. Sumar todos los grupos de la oleada.
4. Una jugada sin merge vale 0.

### 4.6 Undo, restart y persistencia

1. Una oportunidad de undo por partida.
2. Undo restaura la última jugada aceptada, incluida la cola y el RNG.
3. Récords y progresión histórica no disminuyen.
4. Reinicio conserva reglas/dificultad/records/progresión y continúa el RNG.
5. Guardar después del commit lógico, no después de animar.
6. Una restauración nunca reanuda una animación intermedia; la vista se reconstruye desde el snapshot estable.

## 5. Decisiones aprobadas

Las ocho decisiones dejaron de estar pendientes el 2026-07-22. Su detalle normativo se consolida en `GAME_RULES.md`.

| ID | Decisión aprobada | Estado |
|---|---|---|
| D-01 | Conservar récord global y récord de la semana ISO local actual, sin historial semanal. | **APROBADA** |
| D-02 | Normal y Difícil estarán disponibles desde el inicio; el cambio de dificultad solo afecta una partida nueva. | **APROBADA** |
| D-03 | Separar `ScreenShakeEnabled` y `HapticsEnabled`; ambos son feedback de presentación y nunca alteran el modelo. | **APROBADA** |
| D-04 | Usar PCG32 estable en Unity, serializando su estado completo; no se exige equivalencia con Python. | **APROBADA** |
| D-05 | Ofrecer y persistir únicamente 30 y 60 FPS, con 60 por defecto y duraciones independientes del framerate. | **APROBADA** |
| D-06 | Undo restaura el estado jugable, pero no reduce récords, mayor ficha ni estadísticas históricas. | **APROBADA** |
| D-07 | La API pública se denomina `VerticalOnly` y significa conectividad arriba/abajo exclusivamente. | **APROBADA** |
| D-08 | Unity usa guardado propio versionado y no migra partidas, récords ni ajustes de Pygame. | **APROBADA** |

## 6. Parámetros configurables recomendados

Cuando una regla deba vivir en ScriptableObject, los defaults fieles al legado son:

| Parámetro | Default |
|---|---|
| Rows | 8 |
| Columns | 5 |
| Merge mode | Adjacent/orthogonal |
| Direction priority | Down, Left, Right, Up |
| Allow chain merges | true |
| Starting generator maximum | 32 |
| Undo uses | 1 |
| Drop duration | 0.18–0.42 s por distancia |
| Impact duration | 0.10 s |
| Merge duration | 0.17 s |
| Gravity base duration | 0.16 s |
| Gravity per traversed row | 0.018 s |
| Game-over fade | 0.35 s |
| Floating-score label | 0.52 s |
| Default FPS | 60 |

Los pesos y umbrales del generador no deben redondearse a porcentajes enteros una vez habilitados valores mayores de 32.

## 7. Casos de aceptación derivados del legado

Estos ejemplos deben convertirse en pruebas EditMode del Domain:

1. Tablero vacío: landing row 7 para cada columna.
2. Columna con fichas en 7 y 6: próxima landing row 5.
3. Dos diagonales iguales no fusionan.
4. Cuatro fichas 2 ortogonalmente conectadas producen una ficha 16.
5. En modo vertical, dos fichas iguales horizontales no fusionan; verticales sí.
6. Dos componentes disjuntos en la misma oleada comparten multiplicador.
7. Cascada confirmada del legado: merge 16 en wave 1, gravedad y merge 64 en wave 2; score total 96.
8. Rechazar columna llena sin cambiar RNG, undo, current ni next.
9. Alcanzar 128 habilita 64 para la nueva preview de inmediato.
10. Misma seed y mismos comandos producen la misma secuencia.
11. Undo restaura tablero, score, cola, ID y RNG exactos, pero conserva récord.
12. Reinicio vacía tablero, conserva récord y recupera una oportunidad de undo.
13. Guardado/restauración conserva un undo pendiente y el futuro RNG.
14. Un estado corrupto o estructuralmente imposible es rechazado.
15. Llenar la última celda y estabilizar produce game over.
16. La presentación consume el resultado sin mutar Domain.

## 8. Elementos que no deben trasladarse como reglas

- Pygame/SDL2, superficies, raster scaling y cachés concretas.
- Buildozer, Pyjnius y callbacks de Python for Android.
- Coordenadas físicas del dispositivo.
- El thread de escritura asíncrona del proyecto anterior.
- Métricas F2/F3/F4 y variables de entorno de diagnóstico.
- El nombre técnico erróneo `DOWN_ONLY`.
- La opción de FPS sin límite.

Sí deben conservarse como experiencia: proporción vertical, jerarquía de HUD, colores de ficha, feedback de columna/landing, controles drag-release, fluidez temporal, guardado tras commit y reconstrucción estable al volver de background.

## 9. Estado de esta fase

- Proyecto Pygame inspeccionado en solo lectura.
- Reglas, UI, input, persistencia, timings y estilo documentados.
- Validación del contrato heredado: 56 pruebas de modelo superadas (`56 passed`) en las cinco suites `test_model_*`, con el cache provider desactivado y sin modificar el proyecto fuente.
- Contrato Unity aprobado; `GAME_RULES.md` es la especificación normativa de la implementación nueva.
- Las decisiones D-01 a D-08 fueron aprobadas con precisiones normativas el 2026-07-22.
- Esta fase autoriza exclusivamente Domain, Application, assembly definitions y pruebas EditMode.
- Escenas, prefabs, UI, presentación y cambios de build Android permanecen fuera de alcance hasta la siguiente revisión.

## Sustitución deliberada en V3

La limitación antigua `UNDO ×1` ya no es normativa. V3 autoriza como único cambio de gameplay
un undo repetible hasta el estado inicial de la partida. Se conservan sin cambios tablero 5×8,
fusión de componentes, gravedad, cascadas, puntuación, dificultades, game over y PCG32.
