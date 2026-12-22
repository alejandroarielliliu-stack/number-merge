# Number Drop — Auditoría y rediseño visual V2

## Diagnóstico previo

La versión Unity funcional conserva correctamente el flujo `Boot → Game`, el tablero 5×8, el
input, la sesión y la resolución autoritativa. El problema está aislado en Presentation y en el
setup visual:

- `BoardConfig` solicita fichas de 66×56, por lo que la propia configuración impide una
  silueta cuadrada.
- `RoundedPanel.png` usa 16 px de radio en un sprite de 64 px (25 % del lado) y se reutiliza
  para paneles, botones, fichas, ficha activa y siguiente ficha.
- `BuildBoard` crea 40 `Image` visibles. Al no haber fichas, esas imágenes se leen como una
  matriz de botones y pasan a ser el contenido principal.
- El tablero usa menos altura útil de la necesaria mientras cabecera, bloque “DROP NOW” y
  barra inferior compiten por el espacio.
- Cabecera y controles se componen con numerosos paneles índigo del mismo peso. Puntuación,
  navegación y datos secundarios no forman una jerarquía clara.
- La ficha activa se dibuja como una transparencia en la celda de aterrizaje, no como una
  pieza física conectada a la entrada de la columna.
- El feedback de fusión sólo aplica shake; no hay destello, partículas limitadas ni texto de
  puntuación flotante.
- Los overlays son paneles funcionales centrados, pero su composición y controles son los de
  una ventana genérica.

## Qué funciona mejor en la referencia Pygame

- Fondo azul-negro muy estable, con contraste suficiente y sin competir con las piezas.
- Tablero amplio y casi vacío: sólo el contenedor y cuatro divisores verticales discretos.
- Piezas grandes, coloridas y legibles, con sombra inferior e iluminación superior.
- Pieza activa alineada con la entrada de su columna y selección vertical visible.
- Paleta separable para valores consecutivos y número blanco dominante.
- Fusiones con partículas y texto flotante que comunican impacto sin alterar la lógica.

No se copiarán literalmente la cabecera alta ni sus proporciones. Se conservará la identidad
arcade y se mejorará el uso del espacio Portrait, Safe Area y claridad táctil.

## Decisión geométrica obligatoria

La pieza V2 es un **bloque cuadrado 1:1, con lados rectos claramente visibles y esquinas
moderadamente suavizadas**.

- Sprite compartido: 64×64 px.
- Radio: 10 px, equivalente a 15,625 % del lado.
- Tramo recto por lado: 44 px, equivalente a 68,75 % del lado.
- Aspecto nominal de TileView, ActiveTileView y NextTileView: 1,000.
- Sin `Mask`, `RectMask2D`, imagen radial ni sprite circular.
- Escala activa uniforme. El squash de aterrizaje es breve y termina exactamente en
  `Vector3.one`.

## Qué se conserva

- Domain, Application, Infrastructure, reglas, `GameSession`, `TurnResult` y persistencia.
- Boot e inicialización antes de Game.
- Resolución determinista por comandos y snapshots.
- Input System y autoridad táctil existente.
- Pool de `TileView`.
- Configuración Android Portrait, IL2CPP, ARM64 y API mínima 26.

## Qué se elimina o deja de usar

- Configuración visual 66×56.
- Sprite de panel genérico como geometría de ficha.
- 40 imágenes de celda visibles.
- Barra inferior administrativa permanente.
- Paneles decorativos sin función.
- Apariencia translúcida de la ficha activa.

## Implementación V2

1. Crear `ArcadeBlockSquare.png`, nine-slice 64×64 con radio 10 px, exclusivo para piezas.
2. Cambiar el layout a celdas cuadradas y ampliar el tablero al 92 % del ancho útil.
3. Sustituir las 40 celdas por cuatro divisores verticales compartidos y un indicador de
   columna ligero.
4. Reconstruir `TileView` con sombra inferior, contorno oscuro, iluminación superior y texto
   autoajustable; reutilizar la misma geometría en ficha activa y siguiente.
5. Compactar la cabecera: undo, score y reinicio en el primer nivel; récords y ajustes en el
   segundo; siguiente ficha en una banda estrecha independiente.
6. Convertir la instrucción inferior en ayuda temporal con reaparición por inactividad.
7. Añadir pools limitados de partículas UI y textos flotantes, sin creación por turno.
8. Mejorar caída, squash de aterrizaje y pulso de fusión conservando posición/escala exactas.
9. Reestilizar overlays y añadir marcadores de profiler en los seis puntos solicitados.
10. Reparar escena/prefab mediante setup idempotente, validar en cinco resoluciones y comparar
    los nueve estados antes/después.

## Riesgos y mitigaciones

- **Canvas rebuilds:** las fichas animadas viven fuera de cualquier `LayoutGroup`; HUD, tablero
  y efectos conservan capas separadas.
- **Overdraw:** fondo estático, sin blur; indicador de columna y destellos tienen baja
  opacidad y vida corta.
- **Allocations:** `TileView`, partículas y textos se precalientan; no se crean materiales por
  ficha ni se usa `Instantiate/Destroy` durante cada turno.
- **Dispositivos lentos:** límites pequeños por oleada, duraciones breves y formas UI simples.
- **Escalado Portrait:** `BoardLayout` toma el menor eje para mantener 1:1 en las cinco
  resoluciones; Safe Area continúa siendo la raíz del contenido.

## Comparación objetiva prevista

| Criterio | Antes | Objetivo V2 |
|---|---|---|
| Aspecto de ficha | 66/56 = 1,179 | 1,000 |
| Radio de esquina | 25 % | 15,625 % |
| Lado recto visible | 50 % | 68,75 % |
| Celdas vacías visibles | 40 imágenes | 0; cuatro divisores |
| Ancho de tablero | 92 % nominal, contenido estrecho | 92 % útil y piezas casi a ancho |
| Controles inferiores | 3 botones permanentes | ayuda temporal; controles en cabecera |
| Feedback de fusión | shake | pulso + destello + partículas + `+N` en pools |
| Geometría compartida | sprite de panel genérico | sprite cuadrado exclusivo en los tres usos |

La aprobación final no se basará sólo en compilación o ausencia de solapamientos: se revisarán
las capturas emparejadas y una secuencia en movimiento frente a la referencia Pygame.

## Resultado implementado

La jerarquía final mantiene `Boot → Game` y concentra la reconstrucción en Presentation:

- `SafeAreaRoot`
  - `HeaderRoot`: undo, score, reinicio, récords, pausa y ajustes.
  - `NextBand`: ficha actual y siguiente, separadas de la ficha activa.
  - `BoardRoot`: fondo interior, cuatro divisores, fichas estáticas, fichas animadas,
    selección/preview y efectos.
  - `ControlsRoot`: instrucción temporal, sin barra administrativa.
  - overlays independientes de pausa, ajustes, reinicio y game over.
- `TileView.prefab`, `ActiveTileView` y `NextTileView` comparten
  `ArcadeBlockSquare.png` y la misma geometría.
- El tablero no crea ninguna imagen de celda vacía: conserva sólo cuatro divisores verticales.
- El feedback de fusión usa 24 partículas y 6 textos precalentados, con un máximo de
  10 partículas por oleada.

La dirección aplicada es arcade móvil oscuro: fondo azul-negro estático con gradiente y viñeta,
tablero al 92 % del ancho útil, cabecera compacta, paleta luminosa por valor, sombra inferior,
contorno oscuro e iluminación superior. La ficha activa se integra en la entrada de la columna
con halo vertical de baja opacidad.

## Comparación antes/después observada

| Criterio | Antes | Después V2 |
|---|---|---|
| Jerarquía | 40 celdas y controles compiten con las fichas | tablero y bloques dominan |
| Silueta | 66×56 y sprite de panel, lectura cercana a cápsula | bloque cuadrado 1:1, con lados rectos claramente visibles y esquinas moderadamente suavizadas |
| Radio | 16/64 = 25 % | 10/64 = 15,625 % |
| Lado recto | 32/64 = 50 % | 44/64 = 68,75 % |
| Tablero vacío | 40 `Image` visibles | 0 celdas; 4 divisores |
| Ficha activa | transparencia en destino | pieza opaca en la entrada y columna iluminada |
| Cabecera | paneles de peso equivalente | score central y acciones compactas |
| Fusión/cascada | shake aislado | pulso, partículas limitadas y `+N` flotante |
| Overlays | ventana UI genérica | oscurecimiento, borde/acento y jerarquía arcade |

Se generaron 45 capturas `Before` y 45 `After`: nueve estados en 432×960, 720×1600,
1080×2400, 1080×2340 y 1440×3200. La revisión visual confirma que las piezas mantienen su
silueta cuadrada en las cinco resoluciones, sin máscaras, sprites radiales ni materiales únicos.

## Validación en movimiento

`Assets/_NumberDrop/Documentation/Video/NumberDrop-visual-v2-validation.mp4` contiene 234
fotogramas capturados por Unity a 20 FPS (11,7 s, H.264, 432×960). La secuencia muestra:
selección, caída continua, squash y restauración 1:1, fusión, partículas y texto, cascada,
undo, pausa y game over. Durante toda la secuencia se conserva el
**bloque cuadrado 1:1, con lados rectos claramente visibles y esquinas moderadamente
suavizadas**.

## Pruebas, setup y validador

- EditMode: 81/81 aprobadas, 0 fallos y 0 omitidas.
- PlayMode: 54/54 aprobadas, 0 fallos y 0 omitidas.
- Total: 135/135; se añadieron 33 comprobaciones V2 sin alterar pruebas normativas.
- `Build or Repair Project` se ejecutó dos veces. Los hashes de escena, prefab, fondo,
  sprite y configs permanecieron idénticos en la segunda ejecución y no se añadieron ni
  eliminaron objetos.
- El validador batch aprobó escenas, referencias, Canvas, geometría, pools, cabecera,
  tablero, versión y configuración Android.
- Marcadores añadidos: `NumberDrop.BoardSynchronization`, `NumberDrop.TileAnimation`,
  `NumberDrop.MergeFeedback`, `NumberDrop.HudUpdate`, `NumberDrop.ParticleSpawn` y
  `NumberDrop.OverlayTransition`.

Los avisos observados pertenecen al Editor o a paquetes de Unity (métricas SQLite, proyecto de
Services no vinculado y compilación de shaders de Sentis); no se detectaron errores, excepciones,
referencias nulas ni warnings propios de Number Drop.

## Android V2

- APK Development: `Builds/Android/NumberDrop-0.1.1-visual-v2-development.apk`.
- Tamaño: 64.828.023 bytes (61,82 MiB).
- SHA-256: `BE6C75AB429E3E663575C9FB679FCD60064770E9BCEF0E38F89D8841F701CEBE`.
- Aplicación: `com.alejandroli.numberdrop`, versión `0.1.1`, código `2`.
- IL2CPP y única ABI `arm64-v8a`.
- API mínima 26; API objetivo/compilación 36.
- Portrait; `Boot` es `level0` y `Game` es `level1`.
- `zipalign -c 4`: aprobado.
- Firma Development: APK Signature Scheme v2, certificado Android Debug RSA 2048,
  verificación aprobada.

## Rendimiento esperado y límites

El rediseño reduce las 40 imágenes vacías, mantiene sprites y materiales compartidos, separa
capas estáticas/animadas, evita `LayoutGroup` en fichas y conserva pools. No hay blur, shaders
visuales nuevos, física 2D autoritativa, `Instantiate/Destroy` por turno ni `Update` decorativos.
Esto reduce overdraw y reconstrucciones respecto al diseño previo; las métricas finales de CPU,
GPU, temperatura y memoria deben medirse todavía en hardware.

ADB está disponible, pero no había dispositivo conectado. Por ello no se instaló el APK, no se
capturó `logcat` físico y todavía deben validarse en un Honor X7 la ergonomía táctil, Safe Area
real, legibilidad, frame pacing a 30/60 FPS y respuesta térmica.

## Evolución V3

V3 conserva la geometría aprobada de V2 —“bloque cuadrado 1:1, con lados rectos claramente
visibles y esquinas moderadamente suavizadas”— pero elimina la franja blanca interna que V2
generaba mediante hijos `Highlight` y `TopEdge`. El color interior es ahora completamente plano.
También reserva una zona `DropStagingArea` encima del tablero y reduce moderadamente el tablero
sin cambiar sus 5×8 celdas ni deformar fichas.
