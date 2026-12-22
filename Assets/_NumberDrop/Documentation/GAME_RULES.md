# NUMBER DROP — especificación normativa de gameplay

Versión del contrato: 1.0  
Fecha: 2026-07-22  
Autoridad: decisiones aprobadas para la implementación Unity y reglas confirmadas en el legado Pygame.

Este documento usa **DEBE**, **NO DEBE** y **PUEDE** en sentido normativo. Si una descripción visual futura contradice este documento, prevalecen estas reglas y sus pruebas automatizadas.

## 1. Límites de esta versión

- El tablero DEBE tener 5 columnas y 8 filas.
- `row = 0` es arriba, `row = 7` abajo; `column = 0` es izquierda.
- Domain y Application DEBEN ser C# puro, sin `UnityEngine`, `MonoBehaviour`, físicas ni aleatoriedad de Unity.
- El estado de partida DEBE usar un formato Unity propio y versionado. NO DEBE leer ni migrar guardados de Pygame.
- Escenas, prefabs, UI, audio, animaciones, haptics y almacenamiento físico pertenecen a fases posteriores.

## 2. Fichas, valores e identificadores

- Toda ficha contiene ID, valor y posición lógica.
- Los IDs DEBEN ser únicos y crecientes dentro de una partida. Reiniciar comienza otra secuencia de IDs desde 1.
- `TileValue` DEBE representar enteros positivos sin un límite artificial. La implementación usa `System.Numerics.BigInteger`.
- El generador produce potencias de dos desde 2; las fusiones también conservan esa propiedad cuando la entrada es válida.
- Valores y puntuaciones DEBEN serializarse como cadenas decimales invariantes para no perder precisión.

## 3. Caída

1. Una caída aceptada coloca la ficha actual en la celda vacía más baja de la columna elegida.
2. Una columna está llena cuando no tiene celda vacía.
3. Una columna fuera de rango, llena o una partida terminada DEBE producir un resultado rechazado.
4. Un rechazo NO DEBE cambiar tablero, score, cola, IDs, RNG, undo, récords ni estadísticas.
5. El modelo completa toda la transacción y queda estable antes de que Presentation anime el resultado.

## 4. Conectividad y fusión

Hay dos modos públicos:

- `Adjacent`: vecinos ortogonales abajo, izquierda, derecha y arriba.
- `VerticalOnly`: vecinos abajo y arriba exclusivamente.

Las diagonales nunca conectan. Un componente de una sola ficha no fusiona. Cada componente conectado completo de `n >= 2` fichas con valor `V` produce exactamente:

`resultado = V × 2^(n − 1)`

No se fusionan solo parejas parciales: siempre se consume el componente completo detectado al inicio de la oleada.

### 4.1 Oleadas simultáneas

- Todas las componentes compatibles detectadas en un mismo tablero estable pertenecen a la misma oleada y se resuelven simultáneamente.
- Los resultados de una componente NO pueden incorporarse a otra fusión de esa misma oleada.
- Después de aplicar todas las fusiones se aplica gravedad una vez.
- Si `AllowChainMerges` es verdadero, se detecta la siguiente oleada y se repite hasta no encontrar fusiones.
- El índice de oleada empieza en **1 para la primera oleada de cada caída**, igual que el legado.

### 4.2 Superviviente determinista

El ID superviviente conserva la posición de resultado antes de gravedad:

1. En oleada 1, si la ficha recién caída pertenece a la componente, sobrevive.
2. En oleadas posteriores se prefieren, en su orden emitido, los supervivientes de la oleada anterior.
3. Sin preferencia aplicable gana la ficha más baja (mayor fila).
4. Si empatan, gana la más cercana al centro horizontal medio de la componente.
5. Después, la más a la izquierda.
6. Finalmente, el ID menor.

Las fichas absorbidas se emiten primero si son vecinas directas del superviviente en prioridad abajo, izquierda, derecha, arriba. El resto se ordena por distancia Manhattan, fila, columna e ID.

### 4.3 Orden global

- Las componentes que contienen IDs preferidos se emiten por el rango de esa preferencia.
- Las demás se emiten por su celda mínima en orden fila-columna.
- Movimientos de gravedad se emiten por columna izquierda-derecha y, dentro de ella, de abajo hacia arriba.

## 5. Gravedad

- La gravedad compacta cada columna hacia la fila inferior.
- Conserva el orden vertical relativo de las fichas.
- Solo se emite movimiento cuando cambia la posición.
- Se aplica después de cada oleada completa, nunca entre componentes de una oleada.

## 6. Puntuación

Cada fusión puntúa de forma independiente:

`puntos = floor(valorResultante × (oleada + 3) / 4)`

`oleada` es 1 para la primera oleada de la caída, 2 para la siguiente, etc. Como todos los términos son enteros positivos, Domain realiza división entera exacta. Todos los grupos de una misma oleada comparten multiplicador. Una caída sin fusiones vale 0.

## 7. Generación y dificultad

Normal y Difícil están disponibles desde el inicio.

| Valor inicial | 2 | 4 | 8 | 16 | 32 |
|---|---:|---:|---:|---:|---:|
| Normal | 38 | 30 | 18 | 10 | 4 |
| Difícil | 25 | 27 | 23 | 17 | 8 |

Para cada valor desbloqueado después de 32, su peso es exactamente la mitad del peso del valor inmediatamente anterior. No se redondean esos pesos a porcentajes enteros.

El máximo generable se obtiene así:

1. `maximum = 32`, `unlockAt = 128`, `growth = 4`.
2. Mientras la mayor ficha histórica de la partida sea al menos `unlockAt`: `maximum *= 2`, `unlockAt *= growth`, `growth *= 2`.

Ejemplos: 0–127 permite hasta 32; 128–511 hasta 64; 512–4095 hasta 128; 4096–65535 hasta 256.

Crear una sesión genera `current` y `next`. Tras una caída aceptada y ya estabilizada, `current` toma el antiguo `next` y se genera un `next` nuevo usando el máximo actualizado. Un rechazo no consume RNG.

Cambiar la dificultad seleccionada es un ajuste para **la siguiente partida**; no altera silenciosamente una sesión activa. La persistencia física y la confirmación visual se implementarán con Settings/Presentation en otra fase.

## 8. PCG32 y seed

- Gameplay usa PCG XSH RR 64/32 (`PCG32`) con estado de 64 bits e incremento impar de 64 bits.
- La misma pareja seed/stream y los mismos comandos DEBEN producir exactamente la misma secuencia dentro de esta versión de reglas.
- El estado y el incremento completos DEBEN guardarse y restaurarse.
- Undo y Load DEBEN reanudar exactamente el siguiente número pendiente.
- Reiniciar NO reseedea: genera la nueva apertura continuando el flujo actual.
- Las pruebas usan seeds y streams explícitos.

Una partida normal obtiene su seed mediante `SystemSeedProvider`, que lee 64 bits de `RandomNumberGenerator`. Esto ocurre una sola vez al crear una sesión sin seed explícita. Se usa un stream constante documentado (`0x9E3779B97F4A7C15`); ni el reloj ni `UnityEngine.Random` participan después. Reiniciar conserva el estado avanzado y no vuelve a consultar el proveedor.

## 9. Game over

- Game over se evalúa únicamente después de terminar todas las fusiones y gravedades de la caída.
- La partida termina si el tablero estabilizado está lleno (40 fichas).
- Una situación transitoria llena antes de una fusión no termina la partida.
- Una partida terminada rechaza nuevas caídas sin mutar estado.

## 10. Undo

- Cada partida conserva las 10 jugadas aceptadas más recientes para Volver.
- Antes de cada caída aceptada se guarda el estado inmediatamente anterior; al superar 10 se
  descarta únicamente el snapshot más antiguo.
- Undo restaura tablero, score actual, `current`, `next`, RNG, siguiente ID y game over.
- Cada Undo consume exactamente el snapshot restaurado.
- Undo NO reduce récord global, récord semanal vigente, mayor ficha histórica ni estadísticas históricas confirmadas.
- Undo NO conserva los puntos de la jugada en el score actual; por tanto no permite acumulación artificial.
- El historial acotado de undo DEBE formar parte del guardado.

## 11. Reinicio y nueva partida

- Restart vacía el tablero, pone score en 0, game over en falso, siguiente ID en 1 y vacía el historial de undo.
- Restart conserva dificultad activa, reglas, récords, mayor ficha histórica, estadísticas y el flujo PCG32.
- Después de limpiar, genera `current` y `next` consumiendo el RNG continuado.
- Una nueva partida puede adoptar la dificultad seleccionada y una seed nueva; esto es distinto de Restart.

## 12. Récords y semana ISO

- Récord global: mayor score histórico del dispositivo.
- Récord semanal: mayor score de la semana ISO local actual.
- El identificador se expresa como `YYYY-Www`, usando año de semana ISO, lunes como primer día y primera semana con cuatro días.
- Al observar una semana distinta, el récord semanal se reinicia a cero antes de registrar el score actual.
- No se conserva historial de semanas anteriores.
- Un reloj movido hacia delante o atrás solo cambia el identificador y reinicia el contador semanal; nunca invalida la estructura del guardado ni reduce el récord global.
- Mayor ficha y estadísticas históricas son monotónicas.

## 13. Guardado lógico

- `SerializableGameState.Version` actual es 2.
- Save captura un estado estable después del commit lógico; no serializa animaciones.
- Load valida versión, dimensiones, valores, posiciones, IDs, enums, RNG e historial de undo antes de exponer la sesión.
- La restauración reconstruye una vista futura desde el estado estable.
- Esta fase entrega el DTO y los comandos Save/Load. El repositorio físico y el formato JSON se implementarán en Infrastructure; no se usa `PlayerPrefs` para la partida.

## 14. Ajustes de presentación aprobados para fases posteriores

- FPS: solo 30 o 60, default 60, persistido; se aplicará mediante `Application.targetFrameRate`.
- Las animaciones conservan duración real idéntica a 30 y 60 FPS.
- `ScreenShakeEnabled` y `HapticsEnabled` son opciones independientes y ambas comienzan activadas por defecto.
- Shake solo afecta una capa visual temporal, no posiciones lógicas o permanentes.
- Haptics se invoca solo en plataformas compatibles y eventos discretos; nunca por frame ni con error en Editor/Windows.
- Touch principal: presionar, arrastrar horizontalmente y soltar.

## 15. Criterio de aceptación de esta fase

Domain y Application se consideran listos para revisión cuando compilan sin `UnityEngine`, las 20 categorías de pruebas EditMode solicitadas pasan y no se han creado escenas, prefabs ni UI.

## 16. Cambio normativo V3: historial de undo

El límite heredado de un undo por partida queda sustituido por un historial acotado a las 10
jugadas aceptadas más recientes. Antes de cada drop válido, `GameSession` añade un snapshot
inmutable del estado jugable: tablero, score, ficha activa y siguiente, PCG32, siguiente ID y game
over. Al llegar a la capacidad se elimina el snapshot más antiguo. Cada undo restaura y retira
exactamente la entrada superior. Un comando rechazado no crea historial.

No existe redo. Después de undo, un nuevo drop continúa desde el estado restaurado, conserva las
entradas anteriores y descarta de forma natural el futuro deshecho. Restart vacía el historial.
Los récords global, semanal, ficha máxima y contadores históricos no retroceden.
