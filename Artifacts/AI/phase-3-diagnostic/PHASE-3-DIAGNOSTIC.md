# Diagnóstico cualitativo — Number Drop PPO (Fase 3)

Estado: **Fases 1–3 completadas. Fase 4 no iniciada.**

## Integridad de la evaluación

- PPO-10M: 200/200 partidas completas, 0 divergencias frente al JSON archivado.
- PPO-8M: 200/200 partidas completas, 0 divergencias.
- Acciones inválidas: 0 (debe ser 0).
- Distribuciones PPO mal formadas/NaN: 0.
- Máxima masa observada en una acción enmascarada: 0.00000000.

## Resultados sobre las 200 semillas compartidas

| Política | Score medio | Mediana | P10 | Turnos medios | ≥512 | ≥1024 |
|---|---:|---:|---:|---:|---:|---:|
| Aleatorio | 2,195 | 1,840 | 804 | 118.5 | 8.0% | 0.5% |
| PPO-8M | 7,084 | 6,405 | 2,554 | 205.1 | 57.5% | 16.5% |
| PPO-10M | 7,131 | 6,036 | 3,075 | 210.3 | 60.5% | 15.5% |
| Heurístico | 29,044 | 25,907 | 14,475 | 558.8 | 99.5% | 81.5% |

Comparación emparejada por semilla:

- PPO-10M − aleatorio: 4,936 puntos de media (IC bootstrap 95% 4,349 a 5,536).
- PPO-10M − heurístico: -21,913 puntos de media (IC bootstrap 95% -24,034 a -19,885).

## Qué aprendió positivamente

- Supera ampliamente al aleatorio y completa episodios mucho más largos.
- Nunca selecciona columnas inválidas; el action masking funciona.
- PPO-10M reduce ligeramente frente a PPO-8M todos los proxies de riesgo (fusiones desperdiciadas, desnivel, columnas críticas y cascadas omitidas).
- El acuerdo con el heurístico aumenta en estados tardíos, señal de que sí reconoce más estructura cuando el tablero contiene patrones útiles.

## Patrones negativos medidos

| Proxy conservador | Casos | % de turnos |
|---|---:|---:|
| Llena una columna demasiado pronto | 1,230 | 2.9% |
| Crea desniveles peligrosos | 3,824 | 9.1% |
| Prioriza score inmediato sobre seguridad | 3,212 | 7.6% |
| Desperdicia una fusión disponible | 11,657 | 27.7% |
| Ignora pareja/grupo útil | 15,087 | 35.9% |
| Omite una cascada disponible | 9,191 | 21.9% |
| Deja pocas columnas legales | 1,766 | 4.2% |
| Últimos turnos con alternativa más segura | 163 | 0.4% |
| Aísla un bloque grande recién creado | 310 | 0.7% |

Estos son **proxies contrafactuales de un turno**, no etiquetas perfectas de error. Una opción con menor score inmediato puede ser correcta a largo plazo, y el bot heurístico tampoco es óptimo.

Vistos solo sobre las oportunidades correspondientes, el PPO desperdicia una
fusión disponible en 42.5% de los casos y no elige la mejor cascada en 59.3%.
En 40.2% de los estados donde existe alguna cascada de dos o más oleadas elige
una acción con cero oleadas. No son pequeñas oscilaciones: son hábitos
repetidos en las 200 semillas.

## Confianza, acuerdo y etapa de partida

- Acuerdo global con el heurístico: 29.4%.
- Acuerdo con la acción de seguridad contrafactual: 27.3%.
- Decisiones con probabilidad máxima ≥0.90: 65.7%.

| Etapa | Turnos | Acuerdo heurístico | Entropía inferencia | Simetría reflejada |
|---|---:|---:|---:|---:|
| Temprana | 10,000 | 24.1% | 0.320 | 47.4% |
| Media | 19,557 | 27.3% | 0.253 | 44.2% |
| Tardía | 12,504 | 36.8% | 0.217 | 48.7% |

## Sesgo posicional y reflejo

- Frecuencia PPO por columna C1→C5: 6.9%, 25.4%, 27.4%, 27.6%, 12.6%.
- Frecuencia heurística C1→C5: 16.6%, 22.1%, 25.1%, 20.4%, 15.8%.
- Equivalencia PPO bajo reflejo: 46.3% en 4,570 estados.

La diferencia C1/C5 y una equivalencia cercana al 50% constituyen evidencia real de sesgo posicional. No puede asumirse que el dataset reflejado sea una transformación exacta sin revisar antes los desempates de reglas y profesor.

### Estrategia espacial dominante

- Durante los primeros 20 turnos, PPO usa C1→C5 en
  `0.0% | 52.9% | 47.0% | 0.2% | 0.0%`.
- Cuando las cinco columnas siguen legales, usa
  `0.0% | 47.7% | 33.6% | 17.0% | 1.8%`: nunca elige C1.
- La primera columna que llega a altura máxima es C2 en 193/200 partidas y C3
  en 7/200; la mediana ocurre ya en el turno 38. En el heurístico, la primera
  columna llena aparece en el turno mediano 491.5.
- PPO llega por primera vez a dos o menos columnas legales en el turno mediano
  83; el aleatorio en 93.5 y el heurístico en 526.

Las fusiones pueden volver a abrir columnas, pero la evidencia apunta a una
estrategia estrecha: levantar muy pronto una pared centro-izquierda. Esa
estrategia genera suficientes fusiones para superar al aleatorio, pero
compromete el equilibrio y el espacio legal a largo plazo.

## Uso aparente del siguiente bloque

- En 119 grupos con tablero y bloque actual idénticos pero siguiente bloque distinto, la acción fue invariante en 77.3%.

Es un indicio de que el siguiente bloque cambia poco el argmax en muchos estados, pero no prueba que la red lo ignore: en algunos estados cambian las probabilidades sin cambiar la acción final.

## Bloques grandes aislados

Como proxy, cuando el máximo es al menos 256 el PPO conserva una sola copia de
ese máximo en 73.2% de los estados, frente a 60.9% del heurístico. Con máximo
de al menos 512, la tasa sube a 82.3% frente a 62.3%. Al perder, el máximo está
solo en 66.5% de las partidas PPO. Esto no demuestra causalidad, pero es
compatible con construir bloques grandes sin preparar bien su futura pareja.

## Peores 20 semillas frente al heurístico

| Seed | PPO | Heurístico | Brecha | Turnos PPO/H | Máximo PPO/H |
|---:|---:|---:|---:|---:|---:|
| 100037 | 4,921 | 85,954 | 81,033 | 182/1046 | 1024/4096 |
| 100177 | 6,392 | 80,568 | 74,176 | 182/1200 | 512/2048 |
| 100064 | 6,177 | 72,282 | 66,105 | 181/920 | 512/4096 |
| 100079 | 12,931 | 77,925 | 64,994 | 320/898 | 512/4096 |
| 100062 | 5,846 | 67,382 | 61,536 | 205/1000 | 512/2048 |
| 100122 | 8,030 | 68,626 | 60,596 | 211/963 | 1024/4096 |
| 100147 | 8,312 | 67,460 | 59,148 | 244/862 | 512/4096 |
| 100006 | 4,961 | 60,983 | 56,022 | 207/949 | 256/2048 |
| 100196 | 9,954 | 63,741 | 53,787 | 270/974 | 512/2048 |
| 100000 | 12,948 | 66,072 | 53,124 | 249/823 | 1024/4096 |
| 100082 | 4,554 | 56,317 | 51,763 | 168/740 | 512/4096 |
| 100130 | 4,007 | 53,440 | 49,433 | 156/898 | 256/2048 |
| 100146 | 5,889 | 52,830 | 46,941 | 192/881 | 512/2048 |
| 100182 | 8,081 | 54,418 | 46,337 | 211/683 | 512/2048 |
| 100183 | 10,531 | 56,511 | 45,980 | 286/888 | 512/2048 |
| 100091 | 3,796 | 47,480 | 43,684 | 152/769 | 512/4096 |
| 100011 | 2,446 | 46,112 | 43,666 | 145/807 | 128/1024 |
| 100167 | 10,496 | 53,139 | 42,643 | 287/822 | 512/2048 |
| 100189 | 10,115 | 51,897 | 41,782 | 234/723 | 1024/2048 |
| 100075 | 5,086 | 46,446 | 41,360 | 187/760 | 512/1024 |

## Semillas donde se acerca o supera al heurístico

| Seed | PPO | Heurístico | PPO − H |
|---:|---:|---:|---:|
| 100097 | 24,607 | 15,330 | +9,277 |
| 100036 | 12,899 | 13,397 | -498 |
| 100018 | 20,772 | 21,330 | -558 |
| 100128 | 15,949 | 18,114 | -2,165 |
| 100179 | 13,120 | 15,854 | -2,734 |
| 100073 | 18,494 | 15,162 | +3,332 |
| 100055 | 12,751 | 16,444 | -3,693 |
| 100059 | 15,503 | 19,236 | -3,733 |
| 100093 | 2,433 | 6,378 | -3,945 |

## Comparaciones visuales de decisión

Las columnas se numeran C1–C5. El tablero se muestra antes de la decisión.

### Seed 100128, turno 395 — deja_pocas_columnas_legales

Actual/siguiente: 2/4. PPO: C5; heurístico: C1; segura: C1. deja 1 columnas; alternativa conservaba 5.

| C1 | C2 | C3 | C4 | C5 |
|---:|---:|---:|---:|---:|
| · | 8 | 16 | 4 | · |
| · | 4 | 64 | 16 | 4 |
| · | 128 | 8 | 32 | 8 |
| · | 2 | 128 | 4 | 16 |
| 8 | 64 | 32 | 128 | 64 |
| 16 | 128 | 256 | 32 | 4 |
| 128 | 64 | 1024 | 256 | 16 |
| 16 | 2 | 4 | 16 | 128 |

### Seed 100118, turno 269 — desperdicia_fusion_disponible

Actual/siguiente: 4/2. PPO: C3; heurístico: C5; segura: C5. score elegido 0; otra columna daba 5936.

| C1 | C2 | C3 | C4 | C5 |
|---:|---:|---:|---:|---:|
| · | 8 | · | 4 | · |
| 8 | 32 | · | 8 | · |
| 32 | 4 | 128 | 32 | · |
| 4 | 128 | 32 | 4 | · |
| 64 | 2 | 512 | 32 | 4 |
| 4 | 32 | 256 | 128 | 64 |
| 128 | 4 | 512 | 32 | 16 |
| 2 | 8 | 64 | 2 | 128 |

### Seed 100079, turno 228 — no_prepara_o_desperdicia_cascada

Actual/siguiente: 16/4. PPO: C1; heurístico: C5; segura: C5. oleadas elegidas 1; alternativa 12.

| C1 | C2 | C3 | C4 | C5 |
|---:|---:|---:|---:|---:|
| · | 8 | 16 | 32 | · |
| · | 16 | 64 | 16 | · |
| 4 | 32 | 16 | 4 | · |
| 32 | 256 | 64 | 8 | · |
| 4 | 8 | 32 | 16 | · |
| 8 | 32 | 512 | 8 | 4 |
| 32 | 64 | 128 | 64 | 32 |
| 64 | 2 | 64 | 128 | 64 |

### Seed 100084, turno 42 — llena_columna_demasiado_pronto

Actual/siguiente: 16/4. PPO: C3; heurístico: C1; segura: C1. altura elegida 8; alternativa 2.

| C1 | C2 | C3 | C4 | C5 |
|---:|---:|---:|---:|---:|
| · | 4 | · | · | · |
| · | 8 | 16 | · | · |
| · | 2 | 8 | · | · |
| · | 32 | 16 | · | · |
| · | 2 | 64 | · | · |
| · | 4 | 8 | · | · |
| · | 8 | 64 | · | · |
| · | 16 | 8 | 4 | · |

### Seed 100128, turno 395 — pierde_con_alternativa_mas_segura

Actual/siguiente: 2/4. PPO: C5; heurístico: C1; segura: C1. últimos 5 turnos: acción 5, segura 1.

| C1 | C2 | C3 | C4 | C5 |
|---:|---:|---:|---:|---:|
| · | 8 | 16 | 4 | · |
| · | 4 | 64 | 16 | 4 |
| · | 128 | 8 | 32 | 8 |
| · | 2 | 128 | 4 | 16 |
| 8 | 64 | 32 | 128 | 64 |
| 16 | 128 | 256 | 32 | 4 |
| 128 | 64 | 1024 | 256 | 16 |
| 16 | 2 | 4 | 16 | 128 |

Otros ejemplos especialmente claros:

- Seed 100037, turno 116: PPO elige C2 con probabilidad 0.998, obtiene 16
  puntos y una oleada. C4 daba 370 puntos, ocho oleadas y cinco columnas
  legales; era además la elección heurística y segura. Resultado final:
  4,921 frente a 85,954.
- Seed 100053, turno 85: PPO elige C5 con probabilidad 0.999, obtiene 4 puntos
  y deja dos columnas legales. C1 daba 1,675 puntos, seis oleadas y cinco
  legales. El PPO termina en 1,802, ligeramente por debajo del aleatorio de
  esa misma semilla (1,827).
- Seed 100097, turno 249: caso positivo. PPO elige C2, obtiene 4,455 puntos y
  siete oleadas manteniendo cinco columnas legales; termina en 24,607 frente
  a 15,330 del heurístico.

## Categorías que las trazas no demuestran

- “Prioriza score inmediato” no parece ser la causa dominante: con frecuencia
  el problema es justo el contrario, omitir fusiones y cascadas evidentes.
- “Ignora el siguiente bloque” no queda demostrado; hay sensibilidad medible,
  aunque muchas veces no cambia el argmax.
- “Destruye grupos útiles” y “no prepara una cascada futura” requieren
  contrafactuales de dos o más jugadas. El CSV actual solo permite etiquetar
  proxies de un turno.
- Las tasas entre políticas no comparan distribuciones de estados idénticas:
  el heurístico alcanza fases mucho más largas y complejas.

## Ejecución visual de 20 partidas

- Partidas completas: 20/20; turnos registrados: 4,773.
- Coincidencias contra la ejecución instantánea de las mismas semillas: 20/20.
- Se observaron caída, aterrizaje, fusiones, gravedad, cascadas, partículas, shake, score animado y transición al siguiente turno.
- El controlador mantuvo una sola decisión en vuelo y esperó a que terminaran tablero, feedback y animación del score.

## Interpretación principal

PPO aprendió una política real y reproducible, pero convergió a un régimen de baja entropía, muy seguro de decisiones que a menudo no coinciden ni con el profesor ni con alternativas contrafactuales de supervivencia. El patrón dominante no es falta total de aprendizaje: es una política local, posicionalmente sesgada, que aprovecha parte de las fusiones pero falla con frecuencia en preservar opciones y cascadas.

## Explicaciones alternativas

- El heurístico no es óptimo y algunos desacuerdos PPO pueden ser jugadas válidas de largo plazo.
- Los proxies de un turno no capturan todos los beneficios del siguiente bloque ni secuencias de varias decisiones.
- Parte de la asimetría proviene de desempates deterministas de reglas y heurístico, no exclusivamente de la red.
- Las semillas son 200 y compartidas; son suficientes para este diagnóstico dirigido, no para la evaluación final de 10,000 semillas.

## Hipótesis de estancamiento

1. La recompensa densa por score permite una estrategia local rentable, pero el crédito de supervivencia/cascadas llega a cientos de turnos.
2. La entropía de inferencia baja y la alta confianza sugieren una política ya rígida; más PPO con el mismo objetivo difícilmente cambia el régimen.
3. El sesgo izquierda/derecha desperdicia capacidad y rompe generalización entre estados reflejados.
4. El siguiente bloque altera poco el argmax en muchos estados, por lo que la política parece desaprovechar parte de sus 44 observaciones.
5. La mejora ligera de 8M a 10M en proxies no se tradujo en una mejora estadísticamente demostrable del resultado completo: es ajuste marginal, no una estrategia nueva.

## Recomendación

**Detener aquí la Fase 3 y no continuar PPO puro.** El siguiente paso recomendado es preparar el dataset piloto del heurístico, manteniendo separación por semillas y midiendo explícitamente simetría/desempates antes de activar reflejos. No se inició generación de dataset ni entrenamiento por imitación.

## Reproducibilidad

- Bootstrap: 10,000 remuestreos, seed 20260729.
- Hash del CSV PPO-10M: `6B6A6832994D41E17196745258B3795851536A064E4861AE62C5F7C2A53DB519`.
- Hash del CSV visual: `E621DBFF1DDB57345ECF163669955C0C51427C19DCE1938C24D11DE8538244ED`.
