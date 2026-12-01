# M9-03 · Rendimiento en Editor y Windows

## Método

El recorrido usa 12 niveles de Historia (dos por mundo) y los cinco minijuegos activos de Fiesta. Cada escena arranca desde su entrada normal con Alex, Marty, Melman y Gloria como bots, dificultad Normal y un guardado aislado. Tras tres segundos de calentamiento, toma 30 segundos de cuadros en juego. Se usan calidad Media, 1920 × 1080 y los límites de FPS desactivados en el juego. La muestra empieza cerca de la salida y no cubre el recorrido completo de los niveles largos.

El FPS medio es el número de cuadros dividido por la duración de la muestra. El percentil 95 de tiempo por cuadro y el porcentaje por encima de 16,67 ms muestran las caídas que oculta la media. Los triángulos y batches son los que procesó el renderizador, incluidos sus pases, y la memoria es el pico de memoria usada que registra Unity en MiB. El contador Main Thread incluye esperas de presentación. La segunda pasada agrega contadores de CPU y GPU y comprueba la escena por su identidad, lo que elimina una asignación por cuadro de la propia medición. Los bytes de GC de la línea base están afectados por esa asignación. [Contadores de renderizado de Unity 2022.3](https://docs.unity3d.com/2022.3/Documentation/Manual/ProfilerRendering.html)

## Reproducción

- En el Editor, ejecuta **Gas Safari / QA / Medir rendimiento (M9-03)**. Los resultados quedan en `Screenshots/M9-03/` y el Editor sale de Play Mode al terminar.
- Para Windows, coloca un archivo vacío `performance.enabled` junto al ejecutable de desarrollo y ábrelo. El jugador escribe `performance.csv`, `hardware.txt` y `performance.done` junto al ejecutable y se cierra al terminar. Cada pasada sobreescribe sus archivos de resultados.
- `performance.done` contiene `OK` si todas las escenas entregaron su muestra y `runtime-errors.txt` registra cero errores. Un `INCOMPLETE` o una resolución distinta de 1920 × 1080 requiere revisar esa pasada antes de compararla.

## Resultados

Presupuesto del proyecto de 60 FPS a 1080p en una GTX 1050 Ti o RX 560. La máquina de medición tiene un Core i5-11300H, una GTX 1650 y 8 GB de RAM. [Presupuestos de rendimiento](10-arquitectura.md#16-presupuestos-de-rendimiento)

### Windows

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


### Editor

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

## Cambios medidos

- El shader del agua evita evaluar la espuma y los rizos lejanos cuando su contribución es cero. Conserva los umbrales y los patrones.
- Las balsas comparten el material de la estela mientras existe una instancia y lo liberan al destruir la última. El límite de espuma pasa de 200 a 60 según su emisión y vida máximas, sin cambiar la emisión.
- Los emisores de coco y roca preparan su único objeto antes de que empiece la carrera y lo reutilizan al caer.
- En W2-2, la lluvia pasa de 900 a 200 gotas/s con un máximo de 240 y un área de 20 × 20 m que sigue a la cámara. La lluvia distante se reduce. La densidad nominal cerca de la cámara pasa de 0,56 a 0,50 gotas/s por m². Es una decisión provisional, pendiente de playtest.
- Se conservan los grupos LOD de los fondos, las marcas de static batching y los ajustes de sombras existentes. El pase del Editor observó batches estáticos activos y los picos medidos de triángulos quedaron dentro del presupuesto.

## Verificación

Pasaron las nueve pruebas PlayMode seleccionadas para agua, máscara de la balsa, inclinación, cocos, rocas y capturas de la Tormenta. Las dos capturas de W2-2 muestran lluvia junto a la balsa, cáusticas y espuma en el agua. La segunda pasada de rendimiento registró cero errores de juego en el Editor y en Windows.
