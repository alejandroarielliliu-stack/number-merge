# Referencia Visual y de Animaciones — *Offline Games (Number Merge)*

Extraído a **60 FPS reales** (480×1030, 4,285 frames, 71.5 s) desde el video ideal de referencia (`Screen_Recording_20261222_150041_Offline Games.mp4`) para usar como guía exacta en la implementación de **Unity (`number drop`)**.

> [!NOTE]
> Todos los archivos están guardados fuera de `Assets/` (en `Artifacts/ReferenceFrames/`) para que Unity no genere `.meta` ni los empaquete en builds Android.

---

## 1. Índice de Frames y Tiras Extraídas

### `01_ui_states/` — Pantallas y estados de UI (13 frames a resolución nativa 480×1030)
| Archivo | Timestamp | Qué muestra |
|---|---|---|
| [01_menu_dificil.png](01_ui_states/01_menu_dificil.png) | `00.200s` | Menú en **DIFÍCIL**: mascota diablito coral, slider a la derecha, `JUGAR` coral, botón `?` morado, tablero oscurecido detrás |
| [02_menu_medio.png](01_ui_states/02_menu_medio.png) | `03.200s` | Menú en **MEDIO**: mascota oso naranja, slider al centro, `JUGAR` naranja |
| [03_menu_facil.png](01_ui_states/03_menu_facil.png) | `02.600s` | Menú en **FÁCIL**: mascota feliz verde, slider a la izquierda, `JUGAR` verde |
| [04_menu_slider_transition.png](01_ui_states/04_menu_slider_transition.png) | `01.400s` | Transición de etiqueta vertical rodante (`MEDIO` / `DIFÍCIL`) y morph de mascota |
| [05_continue_modal.png](01_ui_states/05_continue_modal.png) | `06.250s` | Modal `¿Continuar tu juego anterior?` sobre tablero guardado oscurecido (muestra fichas `512`, `1024`, `2048`, `4096`), botones `REINICIAR` / `CONTINUAR` |
| [06_gameplay_empty_start.png](01_ui_states/06_gameplay_empty_start.png) | `08.100s` | Tablero vacío 5×6 con 5 franjas verticales alternas, viñeta roja superior, Undo gris deshabilitado con badge `1`, ticker `HOY` dorado |
| [07_hud_ticker_week.png](01_ui_states/07_hud_ticker_week.png) | `07.350s` | HUD superior con ticker `ESTA SEMANA` rosado y animación de pop-in inicial de `Next` |
| [08_hud_ticker_record.png](01_ui_states/08_hud_ticker_record.png) | `61.500s` | HUD superior con ticker `RÉCORD` verde menta + corona de fondo |
| [09_gameplay_drag_ghost.png](01_ui_states/09_gameplay_drag_ghost.png) | `68.000s` | Arrastre táctil mostrando ficha fantasma translúcida (~50% alpha con número blanco) + botón Undo con icono verde de anuncio |
| [10_gameplay_danger_border.png](01_ui_states/10_gameplay_danger_border.png) | `23.480s` | Columna llena (6 filas) activando el borde rojo brillante alrededor de todo el tablero |
| [11_gameplay_palette_full_board.png](01_ui_states/11_gameplay_palette_full_board.png) | `57.900s` | Tablero 5×6 lleno mostrando paleta limpia (`2` a `256`), bloques 1:1 y separación mínima |
| [12_gameover_desaturate_particles.png](01_ui_states/12_gameover_desaturate_particles.png) | `59.100s` | Fase 1 de Game Over: desaturación del tablero + partículas cuadradas grises (huecas y sólidas) |
| [13_gameover_card_complete.png](01_ui_states/13_gameover_card_complete.png) | `61.050s` | Fase 2 de Game Over: tarjeta crema cálida, mascota con corona blanca, 3 píldoras con trofeos, botón Home coral + `JUGAR DE NUEVO` verde |

### `02_effects_and_animations/` — Frames pico de VFX y efectos (10 frames)
| Archivo | Timestamp | Efecto capturado |
|---|---|---|
| [14_drop_trail_green.png](02_effects_and_animations/14_drop_trail_green.png) | `62.480s` | Estela vertical degradada del color exacto de la ficha al caer |
| [15_drop_landing_sparks.png](02_effects_and_animations/15_drop_landing_sparks.png) | `70.600s` | Destello blanco suave + chispas cuadradas al impactar una ficha |
| [16_merge_slide_absorb.png](02_effects_and_animations/16_merge_slide_absorb.png) | `26.720s` | Convergencia simultánea de 3 bloques (`64×3 → 256`) deslizándose hacia el sobreviviente |
| [17_merge_bloom_pop.png](02_effects_and_animations/17_merge_bloom_pop.png) | `27.920s` | Destello aditivo/bloom blanco-cálido en el instante exacto del merge (`32+32 → 64`) |
| [18_merge_square_particles.png](02_effects_and_animations/18_merge_square_particles.png) | `10.100s` | Partículas cuadradas redondeadas translúcidas + destellos blancos subiendo tras fusionar |
| [19_combo_shockwave_ring.png](02_effects_and_animations/19_combo_shockwave_ring.png) | `28.660s` | Anillo dorado de onda expansiva alrededor del `x10!` al aparecer |
| [20_combo_x10_peak.png](02_effects_and_animations/20_combo_x10_peak.png) | `28.765s` | Banner `COMBO x10!` en pico elástico con chispas doradas (sin bloquear input) |
| [21_combo_x4_next_flight.png](02_effects_and_animations/21_combo_x4_next_flight.png) | `45.750s` | Banner `COMBO x4!` + vuelo diagonal `Next → Current` escalando de 0.69× a 1.0× |
| [22_undo_before.png](02_effects_and_animations/22_undo_before.png) | `65.100s` | Frame exacto antes de pulsar Undo (badge `1`) |
| [23_undo_after.png](02_effects_and_animations/23_undo_after.png) | `65.120s` | Frame exacto siguiente (+16 ms): reversión instantánea + badge verde de anuncio |

### `03_animation_strips/` — Tiras secuenciales cuadro a cuadro (9 storyboards)
1. [strip_01_menu_slider_morph.png](03_animation_strips/strip_01_menu_slider_morph.png) — Slider de 3 dificultades, morph de mascota y scroll vertical de etiqueta
2. [strip_02_hud_ticker_roll.png](03_animation_strips/strip_02_hud_ticker_roll.png) — Rotación vertical del ticker `ESTA SEMANA → HOY → RÉCORD`
3. [strip_03_drop_trail_and_impact.png](03_animation_strips/strip_03_drop_trail_and_impact.png) — Caída completa (`+0 ms` a `+440 ms`): ghost 50 % → estela vertical → impacto
4. [strip_04_merge_and_particles.png](03_animation_strips/strip_04_merge_and_particles.png) — Secuencia de doble fusión (`8+8 → 16 → 32`): deslizamiento, flash, partículas cuadradas
5. [strip_05_multimerge_and_bloom.png](03_animation_strips/strip_05_multimerge_and_bloom.png) — Cascada múltiple (`64×3 → 256`), gravedad y bloom aditivo
6. [strip_06_combo_ring_and_next_flight.png](03_animation_strips/strip_06_combo_ring_and_next_flight.png) — Anillo dorado de `COMBO x4!` + arco simultáneo `Next → Current` (`+0 ms` a `+385 ms`)
7. [strip_07_danger_border_activation.png](03_animation_strips/strip_07_danger_border_activation.png) — Transición del borde normal a rojo peligro al llenar fila 0
8. [strip_08_gameover_sequence.png](03_animation_strips/strip_08_gameover_sequence.png) — Secuencia completa de Game Over (`0.0 s` a `+3.15 s`): desaturación, lluvia de cuadrados, tarjeta y 3 píldoras escalonadas + corona
9. [strip_09_drag_ghost_and_undo.png](03_animation_strips/strip_09_drag_ghost_and_undo.png) — Arrastre con ghost entre columnas, chispas de aterrizaje y Undo en 1 frame

---

## 2. Paleta HEX Exacta (muestreada por píxel)

### Fichas (relleno 100 % plano, sin brillo superior ni sombra gruesa)
| Valor | HEX | RGB | Descripción |
|---:|---|---|---|
| `2` | `#FF847B` | `(255, 132, 123)` | Coral / salmón cálido |
| `4` | `#AD83F9` | `(173, 131, 249)` | Lavanda vibrante |
| `8` | `#FFC000` | `(255, 192, 0)` | Amarillo dorado |
| `16` | `#7DBF60` | `(125, 191, 96)` | Verde hoja |
| `32` | `#5AC0FE` | `(90, 192, 254)` | Azul cielo / cian |
| `64` | `#FFB672` | `(255, 182, 114)` | Durazno / naranja cálido |
| `128` | `#558BE1` | `(85, 139, 225)` | Azul medio |
| `256` | `#AD8565` | `(173, 133, 101)` | Bronce / café cálido |

> **Ghost preview:** mismo color de la ficha con **~50 % de opacidad** (`alpha ≈ 0.48–0.52`) sobre el tablero oscuro y número blanco nítido.

### Tablero, Fondo y HUD
| Elemento | HEX | RGB |
|---|---|---|
| Fondo general (con patrón ajedrez muy sutil) | `#17181D` | `(23, 24, 29)` |
| Franjas de tablero columnas pares (`0, 2, 4`) | `#1C1E20` | `(28, 30, 32)` |
| Franjas de tablero columnas impares (`1, 3`) | `#202224` | `(32, 34, 36)` |
| Viñeta roja superior permanente dentro del tablero | `#351E1D` → transparente | `(53, 30, 29)` |
| Borde del tablero (normal) | `#373B3E` | `(55, 59, 62)` |
| Borde del tablero (peligro — columna llena) | `#7F3932` | `(127, 57, 50)` |
| Ticker `HOY` | `#FFC91C` | `(255, 201, 28)` |
| Ticker `ESTA SEMANA` | `#FF92A2` | `(255, 146, 162)` |
| Ticker `RÉCORD` | `#36DCC2` | `(54, 220, 194)` |
| Undo deshabilitado | `#414A53` | `(65, 74, 83)` |
| Undo activo | `#FFBD29` | `(255, 189, 41)` |

### Menú, Continuar y Game Over
| Elemento | HEX | RGB |
|---|---|---|
| Menú **DIFÍCIL** / botón `JUGAR` | `#FF724F` | `(255, 114, 79)` |
| Menú **MEDIO** / botón `JUGAR` | `#FFA700` | `(255, 167, 0)` |
| Menú **FÁCIL** / botón `JUGAR` | `#28A240` | `(40, 162, 64)` |
| Botón `?` (ayuda) | `#99649B` | `(153, 100, 155)` |
| Modal Continuar título | `#FFBC2A` | `(255, 188, 42)` |
| Botón `REINICIAR` / Home Game Over | `#DD7460` | `(221, 116, 96)` |
| Botón `CONTINUAR` / `JUGAR DE NUEVO` | `#29A443` | `(41, 164, 67)` |
| Tarjeta Game Over (crema/durazno) | `#FFE7D6` | `(255, 231, 214)` |
| Puntuación Game Over | `#FFAE78` | `(255, 174, 120)` |
| Píldoras Game Over (día / semana / histórico) | `#D19F4F` / `#825962` / `#80595F` | — |

---

## 3. Geometría y Proporciones Medidas (Viewport 480×1030)

- **Cuadrícula:** **5 columnas × 6 filas** exactas.
- **Rectángulo del borde del tablero:** `425 × 508 px` (`88.5 %` del ancho de pantalla, proporción casi exacta `5:6`).
- **Tamaño de ficha:** **`80 × 80 px` (cuadrado 1:1 exacto)**; padding interior al borde ~`5 px`; trazo de borde ~`4 px`.
- **Gap entre fichas:** **`3–4 px`** (~`4.5 %` del tamaño de la ficha).
- **Radio de esquinas de ficha:** **`~5 px`** (~`6–7 %` del tamaño de la ficha — bordes limpios, nada redondeados en exceso).
- **Ficha `Next`:** `55 × 56 px` (**~69 %** del tamaño de una ficha del tablero).
- **Ficha `Current` (spawn):** `80 × 80 px` (100 % del tamaño real), posicionada justo encima del borde superior del tablero.

---

## 4. Tiempos y Curvas de Animación Medidos a 60 FPS

| Animación / Efecto | Duración medida | Comportamiento visual exacto |
|---|---|---|
| **Caída libre (6 filas)** | `~360–400 ms` (`~60 ms/fila`) | Movimiento rápido casi lineal con **estela vertical degradada** del color de la ficha (~2.5–3 filas de alto, fade suave a 0 arriba). |
| **Impacto al aterrizar** | `~120 ms` | Pequeño destello blanco en la zona de contacto + 2–3 partículas/chispas diminutas saliendo por los lados/arriba (incluso sin fusión). |
| **Fusión: absorción** | `~100–140 ms` | Las fichas absorbidas (verticales y/u horizontales simultáneas) se deslizan sobre el sobreviviente solapándose. |
| **Fusión: pop + partículas** | `~300–350 ms` | Destello aditivo blanco-cálido (bloom) + salto de valor + ~12–16 **cuadrados redondeados translúcidos** y **chispas blancas** flotando hacia arriba. Sin textos `+score` flotantes sobre el tablero. |
| **Vuelo `Next → Current`** | `~320–350 ms` | La ficha `Next` sale del recuadro superior derecho y vuela en diagonal suave al centro superior (Col 2) escalando `0.69× → 1.0×`, mientras la nueva `Next` hace pop-in `0.2× → 1.0×` en ~`110 ms`. |
| **Banner `COMBO xN!`** | Entrada `~220 ms`, visible `~1.5 s` | `t=0ms`: semilla de anillo dorado → `+35ms`: `COMBO` blanco hace pop + anillo se expande → `+140ms`: `xN!` (degradado amarillo→naranja) explota desde el centro del anillo con overshoot elástico y ~10 chispas doradas. **No bloquea el input del siguiente turno.** |
| **Borde rojo de peligro** | Fade-in `~200–250 ms` | Se enciende suavemente a `#7F3932` en todo el perímetro del tablero en cuanto cualquier columna alcanza la fila 0 (6 fichas). |
| **Ticker del HUD** | Roll `~550 ms` | Desplazamiento vertical tipo rodillo dentro de una máscara recortada ciclando `HOY` (dorado) → `ESTA SEMANA` (rosado) → `RÉCORD` (menta). |
| **Undo** | `1 frame` (`≤16 ms`) | Reversión inmediata de tablero/spawn/next; el badge del botón cambia al instante de `1` al icono verde de anuncio. |
| **Game Over** | Total `~3.1 s` | `0.0–1.8 s`: desaturación del tablero + lluvia de cuadrados grises huecos y rellenos → `2.2 s`: overlay cálido + tarjeta crema → `2.5–3.1 s`: aparición escalonada de las 3 píldoras de récords + corona blanca sobre la mascota. |
