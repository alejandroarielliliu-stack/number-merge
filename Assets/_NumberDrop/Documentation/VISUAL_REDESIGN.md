# Number Drop — rediseño visual móvil

## Diagnóstico inicial

La interfaz funcional previa no presentaba solapamientos graves en las cinco resoluciones objetivo, pero se percibía como prototipo: fondo negro plano, encabezado gris sobredimensionado, botones con apariencia predeterminada, tablero sin separación suficiente del fondo y una ficha activa blanca desconectada de la paleta. La jerarquía entre marca, puntuación, siguiente ficha y tablero era débil. En relaciones de aspecto altas quedaba demasiado espacio inferior sin intención; en 432 × 960 la zona superior resultaba comprimida. Los modales compartían el mismo tratamiento gris y no diferenciaban acciones primarias, secundarias o destructivas.

Las capturas originales se conservan en `Documentation/Screenshots/Before`. Las capturas regeneradas por `NumberDropVisualValidation` se escriben en `Documentation/Screenshots/After` para impedir que una validación posterior sobrescriba la referencia.

## Dirección aplicada

- Fondo azul medianoche con textura abstracta muy sutil, sin negro puro.
- Superficies azul índigo elevadas mediante contraste, borde y sombra ligera.
- El tablero es el foco: ocupa la mayor zona continua y sus celdas son visibles sin competir con las fichas.
- Fichas brillantes con progresión cromática determinista, número pesado y contraste calculado por luminancia.
- Jerarquía tipográfica única con TextMeshPro: marca, puntuación, ficha, etiquetas y botones.
- Controles de tamaño táctil móvil, con estados normal, resaltado, presionado, deshabilitado y peligro.
- Modales consistentes, centrados dentro de Safe Area y con oscurecimiento del juego detrás.
- Animación rápida y discreta: pulsación de merge, feedback de intento inválido, entrada de modal y escala al presionar botones.

## Sistema visual

`VisualTheme` centraliza paleta, tipografía, opacidades, duración de modal, escala presionada y tamaños de texto. La escala base de espaciado es 8 px y los componentes generados usan múltiplos de 4 u 8 siempre que la geometría del tablero lo permite. `BoardConfig` conserva las dimensiones y reglas 5 × 8; únicamente expone sus métricas visuales.

El catálogo cubre valores de 2 a 16384. Fuera de ese rango, el color se genera a partir del exponente mediante una función determinista; el texto se elige claro u oscuro por luminancia relativa. No se crean materiales por ficha.

## Rendimiento y límites

El rediseño conserva el pool de fichas y no añade `Update` a componentes decorativos. El feedback de botón se activa solo mediante eventos de puntero; las animaciones usan las corrutinas y la secuencia de presentación existentes. El fondo es un único sprite comprimido y no se incorporan luces 2D, postprocesado, blur en tiempo real ni partículas permanentes. Las sombras son efectos simples de UI.

No se añadieron mecánicas, reglas, audio definitivo ni vibración. `Domain` y `Application` permanecen intactos.

## Recurso original generado

Archivo: `Assets/_NumberDrop/Art/Generated/DeepNavyBackdrop.png`.

Modo: `stylized-concept` mediante la herramienta de generación de imágenes de Codex.

Prompt:

> Use case: stylized-concept. Asset type: original portrait background texture for a casual mobile number-block puzzle game. Primary request: create a refined, very subtle deep-navy abstract background that can sit behind a bright 2D mobile game UI without reducing readability. Scene/backdrop: full-frame portrait 9:20 composition, seamless-feeling edge coverage, darker at the edges and gently lighter around the upper-middle play area. Style/medium: polished minimal 2D digital texture, soft rounded geometric arcs and sparse tiny dots, elegant and restrained. Color palette: deep midnight blue, indigo-blue, muted cyan accents at extremely low opacity; never pure black. Composition/framing: no focal object, no central panel, leave the entire center quiet and low contrast for UI overlay. Lighting/mood: calm, premium, modern casual game, subtle depth only. Constraints: no text, no numbers, no logo, no buttons, no game pieces, no characters, no watermark; avoid visible banding; avoid busy detail; avoid strong gradients, glow, noise, particles, or high contrast; must remain unobtrusive when stretched to tall Android portrait screens.

El recurso es un fondo original, no una copia de interfaces ni arte de terceros.

## Validación final

- Setup ejecutado dos veces sobre una copia de validación: ambos resultados produjeron el mismo hash de contenido `4A1FA1A2DC825EED8129B76C4E23623AA6CA8B287F9DEF55AAFA8BB48DCEABBD` para 390 archivos.
- EditMode: 65/65 pruebas aprobadas, sin fallos ni pruebas omitidas.
- PlayMode: 37/37 pruebas aprobadas, sin fallos ni pruebas omitidas.
- Prueba suplementaria temporal: Boot cargó Game; aparecieron Canvas, HUD, tablero de 40 celdas y siguiente ficha; un gesto de puntero colocó una ficha; pausa, reanudación, reinicio, ajustes, undo y pérdida/recuperación de foco conservaron el estado interactivo. La prueba no se incorporó al proyecto entregable.
- Las cinco resoluciones objetivo y los cuatro estados modales se capturaron mediante D3D11 y se inspeccionaron visualmente. No se detectaron textos cortados, solapamientos ni controles fuera de Safe Area.
- La Console del Editor principal no registró errores de compilación, referencias nulas ni excepciones de Number Drop después de importar el rediseño.

## APK Android Development

- Ruta: `Builds/Android/NumberDrop-0.1.0-development.apk`.
- Tamaño: 67.804.830 bytes.
- SHA-256: `6B123C216B5957A857BBE7F9264E47FC7038410BB7B162CD95E40BC40CBA0141`.
- Paquete: `com.alejandroli.numberdrop`, versión `0.1.0` (`versionCode` 1).
- IL2CPP, exclusivamente `arm64-v8a`, API mínima 26, API objetivo 36, orientación portrait.
- Development build firmado con certificado Android Debug; firma APK v2 verificada y alineación ZIP verificada.
- `Boot.unity` permanece primero y `Game.unity` segundo en `EditorBuildSettings`.

La primera compilación agotó memoria al ejecutar demasiados trabajos IL2CPP/Clang en paralelo. El APK final se generó en la copia temporal limitando únicamente la concurrencia de build a dos trabajos (`--jobs=2 --bee-jobs=2`); esta opción no se guardó en el proyecto entregable ni modifica el comportamiento del juego.

ADB estaba instalado, pero no había ningún dispositivo conectado. Por ello no se declaran instalación física, arranque en teléfono, logcat, FPS reales ni temperatura como validados. El análisis de rendimiento disponible es estructural y de ejecución automatizada: se conserva el pool, no hay `Instantiate`/`Destroy` continuo añadido, no se añadieron `Update` decorativos, no se crean materiales por ficha y las animaciones nuevas son acotadas y dirigidas por eventos/corrutinas.
