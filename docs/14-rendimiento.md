# M9-03 · Rendimiento en Editor y Windows

## Protocolo único (PV-67)

Desde PV-67, todas las cifras de rendimiento de Windows se toman con este protocolo. `PerformanceProtocol` lo aplica y deja cada condición registrada en `hardware.txt`:

- Compilación de desarrollo de Windows con la calidad por defecto del juego entregado. Un guardado nuevo tiene `quality = 2`, que `GameSettings.QualityLevelFor` convierte en **Ultra**.
- Pantalla completa sin bordes a 1920 × 1080, con la ventana visible y en primer plano. `performance.csv` registra en `focused_pct` el porcentaje de la muestra con la ventana enfocada.
- VSync desactivado y `targetFrameRate = -1`. El VSync se fija después de `SetQualityLevel`, porque Medium y los niveles superiores lo vuelven a activar.
- Portátil conectado a la corriente. `hardware.txt` registra el estado y la carga de la batería.
- Todas las escenas jugables: T-0, los 30 niveles de Historia y los 8 minijuegos de Fiesta (5 de M7 y 3 de M10-02). Cada una tiene 3 s de calentamiento y 30 s de muestra, con Alex, Marty, Melman y Gloria como bots en dificultad Normal.

Reproducción:

```powershell
Builds\PV-66\GasSafari.exe -perf -perf-out "<carpeta>" -logFile "<carpeta>\player.log"
```

El jugador escribe `performance.csv`, `hardware.txt` y `performance.done` en la carpeta y se cierra al terminar. `-perf-scenes W1-1,BalsaGol` limita las escenas. `-perf-quality`, `-perf-window windowed|fullscreen|exclusive` y `-perf-vsync` solo sirven para pasadas de diagnóstico y no cuentan como resultado. El archivo vacío `performance.enabled` junto al ejecutable sigue activando la medición con los valores del protocolo.

Los demás contadores no cambian. El FPS medio es el número de cuadros dividido por la duración de la muestra. El percentil 95 del tiempo por cuadro y el porcentaje de cuadros por encima de 16,67 ms muestran las caídas que oculta la media. La CPU activa excluye las esperas de presentación. La GPU es el tiempo de GPU por cuadro. La espera de presentación es `Gfx.WaitForPresentOnGfxThread`. [Contadores de renderizado de Unity 2022.3](https://docs.unity3d.com/2022.3/Documentation/Manual/ProfilerRendering.html)

## Minijuegos de M10-02 (PV-71)

Pasada de `Builds/PV-71` (Mono, desarrollo, 585,41 MB, 0 errores y 2 advertencias de build) el 4 de diciembre de 2026 con `-perf -perf-scenes BalsaChocona,RelevoPedos,TiroCoco`, con el mismo protocolo: calidad Ultra, pantalla completa sin bordes a 1920 × 1080 en la pantalla de 120,21 Hz, VSync 0, portátil con corriente (`Battery Charging 84 %`), ventana en primer plano el 100 % del tiempo y cuatro bots en Normal.

| Escena | Muestra (s) | FPS medio | Tiempo por cuadro (ms) | p95 (ms) | % > 16,67 ms | CPU activa (ms) | GPU (ms) | Espera de presentación (ms) | Memoria pico (MiB) | En foco |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Balsa Chocona | 30,00 | 293,84 | 3,40 | 4,85 | 0,03 | 3,39 | 1,01 | 0,00 | 258,3 | 100 % |
| Relevo de Pedos | 21,51 | 330,34 | 3,03 | 3,66 | 0,01 | 3,02 | 0,79 | 0,00 | 259,6 | 100 % |
| Tiro al Coco | 30,00 | 297,04 | 3,37 | 4,80 | 0,08 | 3,35 | 0,88 | 0,00 | 261,2 | 100 % |

- Los tres superan con amplitud los 60 FPS medios. El peor es Balsa Chocona, con 293,84 FPS y un p95 de 4,85 ms. No hizo falta optimizar nada.
- Relevo de Pedos entregó 21,5 s de muestra porque los bots terminaron los 4 tramos antes de los 30 s. `performance.done` quedó en `INCOMPLETE` solo por eso, igual que Rey de la Balsa en PV-67. El único error del `player.log` es ese aviso de muestra incompleta.

Archivos: `Screenshots/M10-02/perf/` (no se suben a Git).

## Pasada final antes de la entrega (PV-78)

Pasada del Development Build `Builds/PV-78-Perf` (Mono, hecho solo para medir, mismo código que `Builds/GasSafari_final`) el 5 de diciembre de 2026 con `-perf -perf-scenes W1-1,W3-3,W4-1,W6-5,BalsaGol,TiroCoco`. Se usó el mismo protocolo: calidad Ultra, pantalla completa sin bordes a 1920 × 1080 en la pantalla de 120,21 Hz, VSync 0, portátil con corriente (`Battery Charging 98 %`), ventana en primer plano el 100 % del tiempo y cuatro bots en Normal. Las cuatro escenas de Historia muestran la barra de progreso y los retratos del HUD de PV-77 con 4 jugadores.

| Escena | Muestra (s) | FPS medio | Tiempo por cuadro (ms) | p95 (ms) | % > 16,67 ms | CPU activa (ms) | GPU (ms) | Espera de presentación (ms) | Memoria pico (MiB) | En foco |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| W1-1 Fuentes del Zoo | 30,00 | 218,59 | 4,57 | 7,34 | 0,03 | 4,56 | 1,10 | 0,00 | 277,2 | 100 % |
| W3-3 Territorio de las Fosas | 30,00 | 222,81 | 4,49 | 7,07 | 0,03 | 4,47 | 1,35 | 0,00 | 278,1 | 100 % |
| W4-1 Cascadas Escalonadas | 30,00 | 222,66 | 4,49 | 6,83 | 0,00 | 4,47 | 1,35 | 0,00 | 273,4 | 100 % |
| W6-5 Corona del Rey | 30,00 | 222,83 | 4,49 | 7,06 | 0,03 | 4,47 | 1,09 | 0,00 | 291,4 | 100 % |
| Balsa-Gol | 30,00 | 228,65 | 4,37 | 6,05 | 0,04 | 4,36 | 0,95 | 0,00 | 267,3 | 100 % |
| Tiro al Coco | 30,01 | 227,16 | 4,40 | 6,32 | 0,00 | 4,38 | 0,99 | 0,00 | 267,9 | 100 % |

- Todas las escenas superan con amplitud los 60 FPS medios. La peor es W1-1, con 218,59 FPS y un p95 de 7,34 ms. `performance.done` quedó en `OK` y el `player.log` no tiene errores.
- Las medias son más bajas que en PV-67 y PV-71; por ejemplo, Tiro al Coco bajó de 297,04 a 227,16 FPS. La GPU sigue en 1 ms y lo que subió es la CPU activa, de unos 3,4 a 4,4 ms. Esta pasada no aísla la causa: puede ser el HUD de PV-77 o la caída por carga sostenida en el portátil. Con este margen no hace falta optimizar antes de la entrega.

Archivos: carpeta temporal de la sesión (no se suben a Git).

## Jefes de Historia en pantalla (PV-86)

Pasada del Development Build `Builds/GasSafari_v1.1/OnlineQA` (Mono, hecho solo para medir y para la prueba en línea, mismo código que `Builds/GasSafari_v1.1`) el 9 de diciembre de 2026 con `-perf -perf-boss -perf-scenes W1-1,W1-2,W1-3,W1-4`. `-perf-boss` lleva la balsa a la marca del jefe y espera a que aparezca antes de los 3 s de calentamiento: los 30 s de muestra son la pelea con 4 bots. Se repitió el mismo protocolo sin `-perf-boss` como control. Condiciones: calidad Ultra, pantalla completa sin bordes a 1920 × 1080 a 120,21 Hz, VSync 0 y portátil con corriente (`Battery Charging 4–6 %`).

| Escena | Jefe | FPS con jefe | p95 (ms) | % > 16,67 ms | CPU activa (ms) | GPU (ms) | FPS de control | CPU de control (ms) |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| W1-1 | Pulpo (90) | 274,26 | 4,77 | 0,00 | 3,64 | 0,89 | 258,75 (foco 72,7 %) | 3,85 |
| W1-2 | Pulpo (120) | 274,36 | 4,63 | 0,00 | 3,64 | 0,98 | 286,16 | 3,49 |
| W1-3 | Pulpo (150) | 281,88 | 4,51 | 0,00 | 3,54 | 1,06 | 290,90 | 3,43 |
| W1-4 | Dragón (270) | 282,32 | 4,58 | 0,00 | 3,54 | 1,13 | 295,62 | 3,38 |

- Con el jefe en pantalla, las cuatro escenas superan los 270 FPS medios y ningún cuadro pasa de 16,67 ms. El jefe, su arena y la barra cuestan 0,1–0,16 ms de CPU por cuadro, un 4–5 % de FPS. La física queda en 0,04 ms y la balsa colorida está incluida en las dos pasadas.
- El control de W1-1 no cuenta: tuvo la ventana en foco solo el 72,7 % del tiempo. Las otras siete muestras estuvieron en foco el 100 %.
- Una primera pasada a batería (`Battery Discharging 9 %`) dio 93–114 FPS y se descartó: el protocolo exige corriente.

Archivos: carpetas `perf-boss-ac` y `perf-control-ac` de la sesión (no versionadas): `performance.csv`, `hardware.txt` y `player.log`.

## Por qué PV-60 y M9-01 no coincidían

PV-60 midió 37–54 FPS medios en Windows, con calidad Media y ventana visible. M9-01 midió 258–324 FPS en W1-1 y Balsa-Gol en el mismo equipo, con calidad Media y ventana oculta. Las pasadas de diagnóstico A–G repitieron W1-1, W3-3 y Balsa-Gol, 30 s cada una, con la compilación `M9-03-Protocolo`, cambiando una condición por vez:

| Pasada | Calidad | Ventana | VSync | W1-1 | W3-3 | Balsa-Gol | Espera de presentación |
|---|---|---|---:|---:|---:|---:|---:|
| A | Media | Ventana, oculta | 0 | 233,10 | 227,79 | 271,85 | ≈ 0 ms |
| B | Media | Ventana, visible | 0 | 275,18 | 271,63 | 314,20 | ≈ 0 ms |
| C | Ultra | Ventana, visible | 0 | 261,25 | 239,87 | 301,05 | ≈ 0 ms |
| D | Ultra | Sin bordes, visible | 0 | 244,29 | 265,25 | 291,63 | ≈ 0 ms |
| E | Ultra | Exclusiva, visible | 0 | 319,99 | 327,43 | 339,45 | ≈ 0 ms |
| F | Ultra | Sin bordes, oculta | 0 | — | — | — | — |
| G | Ultra | Sin bordes, visible | 1 | 120,05 | 120,01 | 120,05 | — |

- La calidad, la visibilidad de la ventana y el modo de pantalla mueven la media entre 228 y 339 FPS. Ninguna de esas condiciones baja de 200 FPS ni explica 37–54.
- Con VSync, la pantalla de 120,21 Hz fija la media en 120 FPS con un p95 de 8,33 ms. El p95 de PV-60, de 33,4 ms en casi todas las escenas, son dos intervalos de 60 Hz.
- PV-60 registró 15–25 ms de espera de presentación con 2–3,5 ms de CPU activa y 1,5–2,3 ms de GPU. El juego terminaba su trabajo y esperaba a Windows para presentar.
- El informe de batería de Windows (`powercfg /batteryreport`) muestra el portátil sin corriente desde las 12:14 UTC del 1 de diciembre. Lo muestra suspendido a las 13:16 con 1.130 mWh restantes. El commit de PV-60 es de las 13:22 UTC. M9-01 y estas pasadas se midieron con corriente.
- Conclusión: la diferencia viene de la presentación a batería, no del juego. Con la batería casi agotada, Windows presentó a 60 Hz o a la mitad de esa cadencia, por la frecuencia dinámica o el ahorro de batería. La relación con la batería se infiere de esas fechas y de la firma de la espera. No se reprodujo desenchufando el equipo.
- La pasada F (sin bordes y oculta) quedó colgada al cambiar la resolución en DX11 con la ventana oculta y se cerró a mano. El protocolo exige ventana visible.
- El skill `build-release` menciona calidad «Media por defecto», pero el guardado nuevo arranca en Ultra (`quality = 2`). El protocolo usa lo que recibe el jugador. La discrepancia queda anotada para revisar la documentación de build.

## Resultados con el protocolo (PV-67)

Pasada única y continua de `Builds/PV-66` (Mono, desarrollo, 584,81 MB, cero errores y advertencias de build) el 3 de diciembre de 2026, con el portátil conectado a la corriente (`Battery Charging 95 %`). Se usaron calidad Ultra, pantalla completa sin bordes a 1920 × 1080 en una pantalla de 120,21 Hz, VSync 0 y la ventana en primer plano el 100 % del tiempo en todas las escenas. «PV-60 FPS medio» es la cifra final de PV-60, tomada a batería con calidad Media y ventana. El tiempo por cuadro es la inversa del FPS medio.

| Escena | PV-60 FPS medio | FPS medio | Tiempo por cuadro (ms) | p95 (ms) | % > 16,67 ms | CPU activa (ms) | GPU (ms) | Espera de presentación (ms) | En foco |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| T-0 | — | 237,02 | 4,22 | 6,39 | 0,07 | 4,20 | 0,88 | 0,00 | 100 % |
| W1-1 | 52,49 | 231,24 | 4,32 | 6,52 | 0,06 | 4,30 | 1,03 | 0,00 | 100 % |
| W1-2 | — | 258,71 | 3,87 | 5,90 | 0,04 | 3,85 | 1,01 | 0,00 | 100 % |
| W1-3 | 52,91 | 247,52 | 4,04 | 6,01 | 0,03 | 4,02 | 1,08 | 0,00 | 100 % |
| W1-4 | — | 260,52 | 3,84 | 5,84 | 0,00 | 3,82 | 1,01 | 0,00 | 100 % |
| W1-5 | — | 235,01 | 4,26 | 6,25 | 0,20 | 4,24 | 1,24 | 0,00 | 100 % |
| W2-1 | — | 259,16 | 3,86 | 5,95 | 0,01 | 3,84 | 1,16 | 0,00 | 100 % |
| W2-2 | 53,79 | 254,00 | 3,94 | 6,02 | 0,01 | 3,92 | 1,19 | 0,00 | 100 % |
| W2-3 | — | 267,02 | 3,75 | 5,90 | 0,01 | 3,73 | 1,24 | 0,00 | 100 % |
| W2-4 | 54,15 | 266,69 | 3,75 | 5,87 | 0,01 | 3,73 | 1,22 | 0,00 | 100 % |
| W2-5 | — | 257,76 | 3,88 | 6,01 | 0,00 | 3,86 | 1,21 | 0,00 | 100 % |
| W3-1 | 52,46 | 260,82 | 3,83 | 5,89 | 0,00 | 3,82 | 1,10 | 0,00 | 100 % |
| W3-2 | — | 260,21 | 3,84 | 5,88 | 0,00 | 3,83 | 1,06 | 0,00 | 100 % |
| W3-3 | 44,81 | 244,82 | 4,08 | 6,10 | 0,01 | 4,07 | 1,23 | 0,00 | 100 % |
| W3-4 | — | 256,82 | 3,89 | 5,91 | 0,00 | 3,88 | 1,08 | 0,00 | 100 % |
| W3-5 | — | 227,75 | 4,39 | 7,58 | 0,32 | 4,36 | 1,06 | 0,01 | 100 % |
| W4-1 | — | 182,72 | 5,47 | 9,08 | 0,64 | 5,44 | 1,17 | 0,01 | 100 % |
| W4-2 | 52,27 | 208,07 | 4,81 | 7,68 | 0,45 | 4,78 | 1,01 | 0,00 | 100 % |
| W4-3 | — | 192,35 | 5,20 | 7,24 | 0,17 | 5,17 | 0,98 | 0,00 | 100 % |
| W4-4 | — | 189,13 | 5,29 | 7,21 | 0,33 | 5,26 | 0,99 | 0,00 | 100 % |
| W4-5 | 52,48 | 199,68 | 5,01 | 6,44 | 0,05 | 4,98 | 0,91 | 0,00 | 100 % |
| W5-1 | 52,48 | 199,18 | 5,02 | 6,54 | 0,03 | 4,99 | 0,96 | 0,00 | 100 % |
| W5-2 | — | 194,79 | 5,13 | 6,63 | 0,03 | 5,11 | 0,94 | 0,00 | 100 % |
| W5-3 | — | 195,28 | 5,12 | 6,73 | 0,03 | 5,09 | 0,99 | 0,00 | 100 % |
| W5-4 | — | 192,64 | 5,19 | 6,76 | 0,03 | 5,16 | 1,21 | 0,00 | 100 % |
| W5-5 | 52,51 | 195,39 | 5,12 | 6,47 | 0,00 | 5,09 | 0,98 | 0,00 | 100 % |
| W6-1 | — | 194,16 | 5,15 | 6,65 | 0,03 | 5,12 | 0,91 | 0,00 | 100 % |
| W6-2 | 52,34 | 190,00 | 5,26 | 6,73 | 0,00 | 5,23 | 0,92 | 0,00 | 100 % |
| W6-3 | — | 192,76 | 5,19 | 6,98 | 0,00 | 5,16 | 0,94 | 0,00 | 100 % |
| W6-4 | — | 195,78 | 5,11 | 6,54 | 0,03 | 5,08 | 0,94 | 0,00 | 100 % |
| W6-5 | 52,33 | 191,09 | 5,23 | 6,94 | 0,02 | 5,21 | 0,87 | 0,00 | 100 % |
| Balsa-Gol | 37,21 | 221,43 | 4,52 | 6,10 | 0,03 | 4,49 | 0,86 | 0,00 | 100 % |
| Rey de la Balsa (16,8 s) | 49,64 | 220,34 | 4,54 | 6,10 | 0,00 | 4,51 | 0,99 | 0,00 | 100 % |
| Pesca de Mangos | 48,91 | 207,70 | 4,81 | 6,40 | 0,03 | 4,78 | 0,68 | 0,00 | 100 % |
| Carrera de Burbujas | 42,30 | 208,96 | 4,79 | 6,37 | 0,02 | 4,76 | 0,65 | 0,00 | 100 % |
| Coco Caliente | 52,60 | 227,33 | 4,40 | 5,80 | 0,03 | 4,37 | 1,02 | 0,00 | 100 % |

- Las 36 escenas superan los 60 FPS medios. La peor es W4-1, con 182,72 FPS, 5,47 ms por cuadro y un p95 de 9,08 ms. Ninguna escena pasa del 0,64 % de cuadros por encima de 16,67 ms. No hubo que optimizar ninguna escena, así que no se sacrificó nada.
- La espera de presentación quedó en 0,00–0,01 ms en todas las escenas. Con VSync desactivado y corriente, el juego no espera a Windows.
- El cuello de botella es la CPU del hilo principal, con 3,7–5,4 ms de CPU activa frente a 0,65–1,24 ms de GPU. La memoria usada se mantuvo entre 263 y 296 MiB durante las 36 cargas, sin crecer.
- Desde W4-1, la pasada continua bajó de unos 250 a unos 195 FPS. La CPU activa subió de unos 3,9 a unos 5,1 ms y la física de 0,05 a 0,10 ms, incluso en los minijuegos. Una pasada de control en un proceso nuevo dio 285,55 FPS en W4-1, 281,69 en W6-5 y 293,75 en W1-1, con p95 de 4,48–4,55 ms. La caída se debe a la carga sostenida del portátil (temperatura o energía) y no a esas escenas. La tabla conserva la pasada continua por ser el caso más desfavorable.
- Rey de la Balsa entregó 16,8 s de muestra porque los bots terminaron la ronda antes de los 30 s, y `performance.done` quedó en `INCOMPLETE` solo por eso. Repetida sola, completó 30 s a 330,49 FPS con un p95 de 3,62 ms (`Screenshots/M9-03/protocolo-reybalsa/`).
- Hardware mínimo: no se validó en una GTX 1050 Ti ni en una RX 560 porque no hay equipo disponible. En la GTX 1650, la GPU usa como máximo 1,24 ms por cuadro de los 16,67 ms del presupuesto, y la peor media de CPU es 5,47 ms. Es un margen amplio, pero no sustituye la prueba en ese hardware.

Archivos: `Screenshots/M9-03/protocolo/` (pasada completa), `protocolo-reybalsa/`, `protocolo-control/` y `diag/A…G`.

## Medición anterior (PV-60)

Estas cifras de Windows se tomaron a batería y no se comparan con el protocolo. Se conservan como registro.

El recorrido usa 12 niveles de Historia (dos por mundo) y los cinco minijuegos activos de Fiesta. Cada escena arranca desde su entrada normal con Alex, Marty, Melman y Gloria como bots, dificultad Normal y un guardado aislado. Tras tres segundos de calentamiento, toma 30 segundos de cuadros en juego. Se usan calidad Media, 1920 × 1080 y los límites de FPS desactivados en el juego. La muestra empieza cerca de la salida y no cubre el recorrido completo de los niveles largos.

El FPS medio es el número de cuadros dividido por la duración de la muestra. El percentil 95 de tiempo por cuadro y el porcentaje por encima de 16,67 ms muestran las caídas que oculta la media. Los triángulos y batches son los que procesó el renderizador, incluidos sus pases, y la memoria es el pico de memoria usada que registra Unity en MiB. El contador Main Thread incluye esperas de presentación. La segunda pasada agrega contadores de CPU y GPU y comprueba la escena por su identidad, lo que elimina una asignación por cuadro de la propia medición. Los bytes de GC de la línea base están afectados por esa asignación. [Contadores de renderizado de Unity 2022.3](https://docs.unity3d.com/2022.3/Documentation/Manual/ProfilerRendering.html)

### Reproducción de PV-60

- En el Editor, ejecuta **Gas Safari / QA / Medir rendimiento (M9-03)**. Los resultados quedan en `Screenshots/M9-03/` y el Editor sale de Play Mode al terminar.
- Para Windows, coloca un archivo vacío `performance.enabled` junto al ejecutable de desarrollo y ábrelo. El jugador escribe `performance.csv`, `hardware.txt` y `performance.done` junto al ejecutable y se cierra al terminar. Cada pasada sobreescribe sus archivos de resultados.
- `performance.done` contiene `OK` si todas las escenas entregaron su muestra y `runtime-errors.txt` registra cero errores. Un `INCOMPLETE` o una resolución distinta de 1920 × 1080 requiere revisar esa pasada antes de compararla.

### Resultados de PV-60

Presupuesto del proyecto de 60 FPS a 1080p en una GTX 1050 Ti o RX 560. La máquina de medición tiene un Core i5-11300H, una GTX 1650 y 8 GB de RAM. [Presupuestos de rendimiento](10-arquitectura.md#16-presupuestos-de-rendimiento)

#### Windows

| Escena | FPS medio | p95 (ms) | Triángulos pico | Batches medios | MiB usados pico |
|---|---:|---:|---:|---:|---:|
| W1-1 | 52,22 → 52,49 | 33,42 → 33,41 | 300.956 → 295.090 | 189,4 → 190,5 | 273,0 → 272,5 |
| W1-3 | 51,74 → 52,91 | 33,45 → 33,42 | 145.894 → 144.436 | 183,4 → 185,1 | 280,4 → 279,0 |
| W2-2 | 43,61 → 53,79 | 33,67 → 33,35 | 273.412 → 265.822 | 167,9 → 165,0 | 275,4 → 273,9 |
| W2-4 | 46,16 → 54,15 | 33,58 → 33,34 | 280.242 → 277.270 | 185,7 → 172,7 | 274,8 → 273,3 |
| W3-1 | 51,91 → 52,46 | 33,42 → 33,41 | 282.648 → 142.907 | 191,2 → 194,8 | 274,1 → 272,8 |
| W3-3 | 37,05 → 44,81 | 33,79 → 33,60 | 321.344 → 160.591 | 201,1 → 200,2 | 277,0 → 274,8 |
| W4-2 | 52,62 → 52,27 | 33,41 → 33,40 | 250.204 → 254.990 | 171,0 → 171,1 | 271,7 → 270,0 |
| W4-5 | 52,59 → 52,48 | 33,41 → 33,39 | 251.014 → 128.269 | 174,0 → 172,7 | 271,8 → 270,1 |
| W5-1 | 52,22 → 52,48 | 33,39 → 33,40 | 147.261 → 145.447 | 191,2 → 190,5 | 278,7 → 277,2 |
| W5-5 | 52,39 → 52,51 | 33,39 → 33,38 | 282.876 → 163.555 | 206,6 → 205,1 | 289,4 → 287,9 |
| W6-2 | 52,62 → 52,34 | 33,40 → 33,38 | 311.374 → 162.425 | 211,6 → 214,2 | 282,7 → 280,2 |
| W6-5 | 52,49 → 52,33 | 33,42 → 33,43 | 165.951 → 165.937 | 226,6 → 225,8 | 292,9 → 291,4 |
| Balsa-Gol | 40,55 → 37,21 | 33,66 → 33,79 | 263.768 → 263.778 | 192,0 → 191,3 | 265,7 → 264,5 |
| Rey de la Balsa | 43,28 → 49,64 | 33,59 → 33,53 | 225.694 → 112.983 | 172,0 → 167,0 | 266,1 → 264,7 |
| Pesca de Mangos | 40,59 → 48,91 | 33,82 → 33,52 | 245.576 → 124.315 | 261,1 → 258,4 | 266,8 → 265,3 |
| Carrera de Burbujas | 37,38 → 42,30 | 33,78 → 33,68 | 284.328 → 143.837 | 339,3 → 328,6 | 268,3 → 267,6 |
| Coco Caliente | 41,29 → 52,60 | 33,81 → 33,42 | 232.222 → 116.135 | 184,6 → 184,0 | 266,9 → 266,6 |

Se usó una compilación de desarrollo Mono en modo ventana en las dos pasadas. Las dos compilaciones pesaron 584,73 MB según Unity y se completaron con cero errores y advertencias de build. La segunda pasada registró cero errores en ejecución. Los intervalos de medias por escena fueron 2,26–3,47 ms de CPU activa, 1,53–2,26 ms de GPU y 15,49–24,60 ms de espera de presentación. La física quedó en 0,20–0,35 ms y el GC siguió por encima de cero (13–122 B/cuadro). El resultado sigue por debajo de 60 FPS sostenidos. Queda pendiente repetir la prueba en una GTX 1050 Ti o RX 560 y aislar la espera de presentación.


#### Editor

| Escena | FPS medio | p95 (ms) | Triángulos pico | Batches medios | MiB usados pico |
|---|---:|---:|---:|---:|---:|
| W1-1 | 24,00 → 23,60 | 66,96 → 66,93 | 275.800 → 158.821 | 188,8 → 190,5 | 1.215,9 → 1.232,4 |
| W1-3 | 21,44 → 22,21 | 67,27 → 66,93 | 146.540 → 145.490 | 181,0 → 181,2 | 1.227,2 → 1.242,6 |
| W2-2 | 23,80 → 22,80 | 67,07 → 66,90 | 142.343 → 138.857 | 166,2 → 165,6 | 1.216,4 → 1.231,3 |
| W2-4 | 22,05 → 21,03 | 67,60 → 67,02 | 142.719 → 141.317 | 184,8 → 185,3 | 1.214,3 → 1.229,6 |
| W3-1 | 24,79 → 24,87 | 67,65 → 66,79 | 143.697 → 146.427 | 195,2 → 192,4 | 1.217,9 → 1.232,7 |
| W3-3 | 23,44 → 24,58 | 68,11 → 66,74 | 161.059 → 161.009 | 200,2 → 198,0 | 1.223,4 → 1.237,5 |
| W4-2 | 24,63 → 22,91 | 67,46 → 66,80 | 128.737 → 128.433 | 168,1 → 168,2 | 1.214,9 → 1.228,6 |
| W4-5 | 23,90 → 24,60 | 67,64 → 66,71 | 128.381 → 127.997 | 171,7 → 172,8 | 1.215,7 → 1.228,4 |
| W5-1 | 23,20 → 25,47 | 68,10 → 66,81 | 146.011 → 146.899 | 184,6 → 190,5 | 1.238,6 → 1.251,0 |
| W5-5 | 21,44 → 21,44 | 68,10 → 67,06 | 163.683 → 161.227 | 202,2 → 202,5 | 1.263,8 → 1.276,3 |
| W6-2 | 23,13 → 23,79 | 68,19 → 66,92 | 160.729 → 162.019 | 210,0 → 211,0 | 1.248,2 → 1.261,4 |
| W6-5 | 21,06 → 22,88 | 68,85 → 66,94 | 163.323 → 163.881 | 227,7 → 226,1 | 1.272,8 → 1.285,5 |
| Balsa-Gol | 22,56 → 22,21 | 68,03 → 66,99 | 132.179 → 132.171 | 192,1 → 191,3 | 1.206,9 → 1.219,5 |
| Rey de la Balsa | 27,54 → 27,47 | 66,02 → 66,23 | 113.069 → 113.067 | 177,0 → 178,6 | 1.207,0 → 1.219,4 |
| Pesca de Mangos | 20,02 → 20,64 | 69,19 → 67,12 | 124.663 → 124.655 | 261,8 → 260,2 | 1.208,6 → 1.221,3 |
| Carrera de Burbujas | 22,38 → 21,54 | 68,60 → 67,08 | 144.207 → 144.229 | 338,9 → 331,4 | 1.209,7 → 1.222,4 |
| Coco Caliente | 26,80 → 27,24 | 66,32 → 66,28 | 116.245 → 116.227 | 181,2 → 182,5 | 1.207,9 → 1.220,8 |

La segunda pasada registró cero errores en ejecución. Las medias de espera de presentación en el Editor fueron de 31,81 a 42,23 ms por escena. Las cifras incluyen el coste del Editor. Se completaron las mismas 17 ventanas de 30 s en ambas pasadas.

### Cambios medidos en PV-60

- El shader del agua evita evaluar la espuma y los rizos lejanos cuando su contribución es cero. Conserva los umbrales y los patrones.
- Las balsas comparten el material de la estela mientras existe una instancia y lo liberan al destruir la última. El límite de espuma pasa de 200 a 60 según su emisión y vida máximas, sin cambiar la emisión.
- Los emisores de coco y roca preparan su único objeto antes de que empiece la carrera y lo reutilizan al caer.
- En W2-2, la lluvia pasa de 900 a 200 gotas/s con un máximo de 240 y un área de 20 × 20 m que sigue a la cámara. La lluvia distante se reduce. La densidad nominal cerca de la cámara pasa de 0,56 a 0,50 gotas/s por m². Es una decisión provisional, pendiente de playtest.
- Se conservan los grupos LOD de los fondos, las marcas de static batching y los ajustes de sombras existentes. El pase del Editor observó batches estáticos activos y los picos medidos de triángulos quedaron dentro del presupuesto.

### Verificación de PV-60

Pasaron las nueve pruebas PlayMode seleccionadas para agua, máscara de la balsa, inclinación, cocos, rocas y capturas de la Tormenta. Las dos capturas de W2-2 muestran lluvia junto a la balsa, cáusticas y espuma en el agua. La segunda pasada de rendimiento registró cero errores de juego en el Editor y en Windows.
