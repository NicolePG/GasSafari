# M9-09 · Auditoría de la balsa

## Revisión de escenas

El menú **Gas Safari / QA / Auditar colisiones (T-0, W1-W6)** recorrió las 31 escenas y devolvió `COLAUDIT total=0`. La auditoría busca colliders finos en las capas sólidas y props alcanzables sin collider. Excluye decoraciones y obstáculos que actúan mediante triggers por diseño. Por sí sola verifica la configuración de escenas antes de simular la física.

## Recorridos con bots

En PlayMode, `W1LevelBotTests` usa cuatro bots y conserva su paso de física de 0,02 s. El archivo vacío `Screenshots/M9-09/audit.enabled` activa el registro de esta auditoría y acelera el reloj del juego a ×6. Se conservan los límites normales de cada prueba para llegar a la meta. El tutorial T-0 usa sus pruebas de comandos reproducibles para completar la rampa y el salto del muro final.

- `Screenshots/M9-09/recorridos.csv` registra meta, caídas, reapariciones y velocidad máxima por recorrido, así como cruces candidatos y checkpoints repetidos. `bots_*.csv` registra la trayectoria y contactos por nivel.
- El detector compara el movimiento del centro de la balsa en dos pasos físicos. Un tramo que cruza al menos 0,18 m de un mismo collider sólido genera una captura para revisión. Se descartan teletransportes de reaparición y tramos mayores a 2 m. Las paredes finas, los contactos laterales y las rutas sin visitar requieren comprobaciones adicionales. Los umbrales de diagnóstico son una decisión provisional, pendiente de playtest.
- Al tercer reinicio desde el mismo checkpoint se recoge una captura. Una caída seguida de reaparición puede ser parte de un obstáculo. La posición y los contactos permiten distinguirla de un atasco. Se captura también el estado final cuando falla una condición del recorrido.
- Quita `audit.enabled` para que las pruebas de bots vuelvan a ×3 y guarden su telemetría en la ubicación habitual.

## Hallazgos y cambios

La primera pasada completó 60 pruebas PlayMode. Los cuatro bots llegaron a la meta en los 30 niveles de Historia y en tres rutas alternativas de W5-3. La balsa llegó a 17,6 m/s en esta pasada y el registro no mostró cruces candidatos. Las pruebas específicas de pared de 0,3 m usaron 12 y 30 m/s. El tutorial se ensayó con comandos reproducibles para su rampa y muro final.

| Escena | Evidencia inicial | Corrección del builder |
|---|---|---|
| W3-2 | 16 contactos con `Tronco_3` en 27 s antes de volver al checkpoint 2. La prueba dirigida de una balsa centrada a 10 m/s confirmó el contacto de frente. | El extremo del último tronco se apartó del carril central. Se desplaza 0,8 m hacia su orilla y su longitud se reduce de 5 a 3,5 m, reutilizando el modelo. Decisión provisional, pendiente de playtest. |
| W5-5 | Cinco reapariciones desde el checkpoint 5. Después de dos caídas se activaba el puente, pero la prueba de flotación devolvía falso a 5 m del centro. | El puente de ayuda usa el ancho de 14 m del cauce en vez de 8 m. Se preserva la longitud y las boyas marcan sus nuevos bordes. |
| W6-5 | Cinco reapariciones en el recorrido inicial, con tres desde el checkpoint 4. La captura muestra el puente de ayuda activo durante una caída. | Los dos puentes de ayuda usan el ancho de su cauce, 14 m. El salto y la activación tras dos caídas siguen siendo los documentados. |

Las capturas previas quedaron en `Screenshots/M9-09/antes/`, con nombres `W3-2-tronco-contacto.png`, `W5-5-lado-sin-apoyo--1.png`, `W5-5-reaparicion-5.png` y `W6-5-reaparicion-4.png`. El pase estático posterior a los cambios volvió a devolver `COLAUDIT total=0` en las 31 escenas.

## Repetición tras los cambios

Diez pruebas PlayMode pasaron y la consola quedó sin errores. Se forzó una caída y un regreso al checkpoint en los diez triggers de abismo de W4-3 (1), W5-2 (6), W5-5 (1) y W6-5 (2). Los tres puentes corregidos se activaron tras dos caídas y ofrecieron agua a 5 m de su centro por ambos lados. La balsa centrada superó `Tronco_3` a 10 m/s en la prueba dirigida. La captura se guardó como `Screenshots/M9-09/W3-2-tronco-paso.png`.

| Nivel | Tiempo de bots antes → después | Reapariciones antes → después |
|---|---:|---:|
| W3-2 | 221,3 → 178,4 s | 1 → 0 |
| W5-5 | 313,3 → 285,1 s | 5 → 5 en todo el nivel, 5 → 3 en el checkpoint final |
| W6-5 | 308,4 → 291,9 s | 5 → 4, con menos de tres en cualquier checkpoint en la repetición |

## W5-5 · Caída con el puente de ayuda activo (PV-66)

### Reproducción

En `bots_W5-5.csv`, la tercera reaparición desde el checkpoint 5 (t = 486,25 s) ocurrió con el puente ya activo. La balsa despegó de la rampa en x ≈ 613 con hasta 52° de cabeceo, aterrizó en x ≈ 625,4 a 14 m/s, cerca del extremo bajo del puente, y resbaló más allá. Su centro bajó a y = −45,72, 1,7 m por debajo del agua del tramo de llegada (−44,00), y volvió a subir de lado con 32° de cabeceo y 17° de alabeo. Al subir, una esquina entró en el trigger del abismo, cuyo techo estaba en −46,25.

`CollisionSceneChecks.W5_5_RecordedLandingOnTheHelpBridgeDoesNotRespawn` reproduce ese aterrizaje con la posición y la velocidad registradas, en las cuatro combinaciones de signo de cabeceo y alabeo. Antes del cambio, las cuatro reaparecieron: el fondo de la balsa llegó a −46,27…−46,32 en x ≈ 628,5–629. Los recorridos con bots desde el último checkpoint y el puente activo (`W5_5_BotsFinishOverTheHelpBridge`, semillas 1–3 a ×1 y ×6) no repitieron la reaparición por el abismo. En la semilla 3 a ×1, la balsa quedó en la misma hondonada (fondo −48,03) y volvió al checkpoint por otra vía. La prueba ahora exige llegar a la meta.

### Causa

El puente sigue la pendiente del cauce, 21,3° en W5-5, y su franja de agua sobresalía 3 m del hueco por cada lado. En el extremo bajo, esos 3 m quedaban hasta 1,1 m por debajo del agua del tramo de llegada y formaban una hondonada bajo su superficie. Además, `Abyss` medía su margen de 4 m desde el centro del puente. Con la pendiente, el techo del trigger quedaba a 1,15 m del extremo bajo.

### Corrección

- `BuoyBridgeLevelling` (**Gas Safari / QA / Puentes de boyas: ajustar solapes (M9-09)**) acorta el solape de cada franja inclinada hasta que no se separe más de 0,2 m de la orilla, con un mínimo de 0,5 m. `GreyboxLevel.BuoyBridge` aplica la misma regla al reconstruir. W5-5 pasó de 3,00 a 0,51 m, los seis puentes de W5-2 a 0,50–1,80 m y los dos de W6-5 a 1,50 y 1,80 m. W4-3 es plano y conserva 3 m. Decisión provisional, pendiente de playtest.
- `Abyss` mide el margen de 4 m desde la pieza más baja del puente. El techo del trigger de W5-5 pasa de −46,25 a −48,12.
- La hipótesis de una deriva lateral fuera del puente se descartó. Con 8,3 m/s de lado, la balsa se desvió como mucho 4,9 m de los 7 m del medio ancho, y no se añadieron barandas.

### Verificación

Con las dos correcciones pasaron 21 pruebas PlayMode, sin errores en consola:

- `CollisionSceneChecks` completo (18 casos). Los diez triggers de abismo de W4-3, W5-2, W5-5 y W6-5 devuelven la balsa al checkpoint al caer de verdad (0 fallos).
- Aterrizaje registrado (`W5_5_RecordedLandingOnTheHelpBridgeDoesNotRespawn`). Ninguna de las cuatro combinaciones reaparece. El fondo mínimo de la balsa queda entre −46,54 y −47,25, al menos 0,87 m por encima del techo del trigger (−48,12).
- Cruce del puente a 8,7 m/s con 8,3 m/s laterales por la izquierda, el centro y la derecha. No hay reapariciones.
- Bots desde el último checkpoint con el puente activo (`W5_5_BotsFinishOverTheHelpBridge`). Las tres semillas a ×1 y ×6 llegan a la meta sin caídas, con un fondo mínimo de −44,43 a −45,91. La semilla 3 a ×1, que antes quedaba en la hondonada a −48,03, ahora termina a −44,43.
- Los recorridos completos de `W1LevelBotTests` en W5-2, W5-5 y W6-5 siguen llegando a la meta bajo 1,3 veces el tiempo de plata con los solapes acortados.

## Clipping fuera de los recorridos ensayados (PV-66)

El menú **Gas Safari / QA / Contar peligros por nivel (M9-09)** cuenta los componentes de peligro de cada escena. Los cinco niveles con más peligros son W2-5 (42), W2-1 (41), W6-5 (24), W4-4 (23) y W6-1 (18).

`OffRouteClippingChecks` apaga los bots y lanza la balsa cada 30 m del cauce por los dos carriles exteriores, al 75 % del medio ancho, a 8 y 18 m/s y con el reloj a ×3. Cada lanzamiento dura 50 pasos de física. Donde las paredes quedan más cerca que el ancho del cauce, el carril se acerca al centro de 0,5 en 0,5 m hasta que la balsa sale sin tocar nada. La prueba falla con un cruce del detector de PV-61 o si el cuerpo de la balsa queda más de 0,25 m dentro de un sólido durante tres pasos seguidos. Umbrales: decisión provisional, pendiente de playtest.

| Nivel | Lanzamientos | Carril acercado al centro | Cruces | Penetración máxima del cuerpo |
|---|---:|---:|---:|---|
| W2-5 | 89 | 14 | 0 | 0,19 m contra `Pinchos` |
| W2-1 | 84 | 0 | 0 | 0,06 m contra `Caja_12` |
| W6-5 | 120 | 102 | 0 | 0,13 m contra `CocodriloDormido_0` |
| W4-4 | 62 | 58 | 0 | 0,10 m contra `PinchosBajos` |
| W6-1 | 77 | 66 | 0 | 0,25 m contra `Wall`, en un solo paso |

Las cinco pruebas pasaron. La primera versión medía también colliders hijos que no pertenecen al cuerpo de la balsa. Así quedaron registradas penetraciones de 0,31 a 0,61 m contra la compuerta `Gate` de W6-1 (z ≈ 97–100) y de 0,43 m contra una `Wall` de W6-5 a 18 m/s (z ≈ 97). El cuerpo de la balsa no entró en esos sólidos. Esos colliders son hijos de la balsa con otro Rigidbody. Probablemente son de los avatares sentados, pero no se identificó la pieza. Se revisan con el clipping de avatares.

## Compuerta de W6-1 y pared de W6-5

Se revisaron las capturas `fuera-N26_W6-1_FiestaEspejo-penetracion-1.png`, `fuera-N26_W6-1_FiestaEspejo-penetracion-4.png` y `fuera-N30_W6-5_CoronaRey-penetracion-1.png`. La primera muestra el casco contra la hoja. La de W6-5 localiza la orilla oeste cerca de la balsa, pero el ángulo y el HUD ocultan el punto de contacto del avatar.

| Lugar | Corrección aplicada por el builder | Verificación dirigida |
|---|---|---|
| W6-1, tercera compuerta del puerto en espejo (z ≈ 100) | La defensa inferior sobresale 0,8 m a cada lado de la hoja. La hoja sube 4,6 m, habilita el paso tras levantar 3,7 m y espera a que la balsa y los avatares liberen la zona de cierre. | Cuatro avatares debajo durante un ciclo completo con paso libre. La hoja reanudó el cierre al retirar la balsa. Capturas `W6-1-compuerta-abierta.png` y `W6-1-compuerta-contacto.png`. |
| W6-5, pared oeste del puerto (z ≈ 97) | Una defensa baja recibe el casco 0,7 m antes de la pared, a lo largo de 24 m centrados en el contacto. | Lanzamiento lateral a 18 m/s con cuatro avatares, con 0,00 m de penetración medida entre sus cápsulas y la pared original. `W6-5-pared-puerto.png` muestra a los avatares después de la caída, por lo que el encuadre no certifica el contacto con todos a bordo. |

Medidas y holguras de las dos defensas como decisión provisional, pendiente de playtest. El menú **Gas Safari / QA / Aplicar defensas W6 (M9-09)** aplica los ajustes a las escenas existentes. `W6LevelsBuilder` los incorpora al reconstruir.

## Reverificación y cobertura visual

Pasaron 23 pruebas PlayMode de colisiones. Tras aplicar las defensas, cuatro bots completaron W6-1 en 166,5 s (0 reapariciones) y W6-5 en 304,0 s (4 reapariciones en los checkpoints 3 y 4, después del puerto). Las pruebas dirigidas confirmaron que la compuerta espera a que la tripulación salga de la zona de cierre y que las cápsulas registraron 0,00 m contra la pared original de W6-5 a 18 m/s. La segunda toma, `W6-5-pared-tripulacion.png`, muestra los cuatro avatares junto a la defensa durante el contacto a 5 m/s.

| Caso | Verificación |
|---|---|
| Personajes | 24 hojas revisadas (`avatares-*.png`), con 18 clips base y 6 celebraciones, tres instantes y dos tripulaciones que reúnen a los cinco personajes. Algunas siluetas se superponen en la voltereta y en la habilidad de Gloria junto a Alex. Las hojas fijan los avatares al asiento incluso en los clips de caída y nado. Se necesita una toma desde otro ángulo y en la transición real para determinar si hay penetración entre las mallas o contra el casco. |
| Caída y regreso | Pasaron los 13 casos de `AvatarFallTests`, incluidos el roce de pared, el golpe frontal, el nado, el rescate y el regreso al asiento. La prueba verifica los estados y el movimiento. |
| Sombreros y tienda | `HatClippingTests` pasó con los 8 prefabs y los 5 personajes. Pasó la prueba de vista previa de todos los artículos con los cinco personajes. Se amplió el encuadre para que la pose sentada que muestra los sombreros incluya los pies, confirmado en las cinco hojas `tienda-*-0.png` regeneradas. |
| Fauna | 12 ensayos con seis prefabs a 6 y 12 m/s. La mayor penetración de colliders fue 0,110 m en `Croc` a 12 m/s, por debajo del límite de 0,15 m de la prueba. |
| Cámara | `RaftCameraRigTests` verificó pared, techo y seguimiento de un nadador en el escenario de prueba. |
| Agua | Se comparó el interior con máscara, sin máscara y sin agua. También se verificó que la máscara cabe en los 11 prefabs de balsas y minibalsas de la prueba. |
| Carriles exteriores de W6 | Se repitieron 197 lanzamientos en los dos niveles corregidos, sin cruces. W6-1 registró 77 lanzamientos y 0,11 m máximos contra `Wall`. W6-5 registró 120 lanzamientos y 0,08 m máximos contra `CocodriloDormido_0`. |

Los seis casos de `CollisionClippingTests` pasaron. La balsa no atravesó la pared de 0,30 m a 12 ni a 30 m/s. En la celebración base, la menor distancia entre huesos de personajes distintos fue de 0,71 m y 0,74 m para las dos tripulaciones. El detector de huesos bajo el piso no encontró huesos en la huella interior que mide. Esa parte de la prueba no aporta una medida válida del contacto con el casco.

M9-09 sigue abierta. Falta confirmar los solapes de mallas durante las animaciones y transiciones reales, y ampliar los recorridos fuera de ruta con tripulaciones, cosméticos y cámaras en los niveles que solo tienen el pase estático o el recorrido de bots.

## Revisión final antes de la entrega (PV-78)

Se revisaron de nuevo las hojas `avatares-*.png` (18 clips base y 6 celebraciones) y la caída de W5-5.

- **W5-5**: la caída con el puente de ayuda activo sigue corregida. En la suite completa del 5 de diciembre pasaron `CollisionSceneChecks` y el recorrido de `W1LevelBotTests` en W5-5.
- **Avatares vecinos**: en la voltereta (`celebrate_somersault`) y en la habilidad de Gloria (`Slot_Ability`), Alex y Gloria se superponen cuando ocupan asientos contiguos. La medición de huesos de `CollisionClippingTests` solo cubre la celebración base, con 0,71 m de distancia mínima. Corregirlo exige cambiar la separación entre asientos (docs/02 §2), que es un valor de balance, o retocar las animaciones. No es un arreglo pequeño y queda pendiente de playtest.
- **Agua en la balsa**: `RaftWaterMaskTests.Mask_HidesWaterInsideRaft` falló porque las nubes de partículas de la balsa tapaban el punto de medición. La máscara funciona, como muestran `agua-interior-con-mascara.png` y `agua-interior-sin-mascara.png`. La prueba ahora oculta las partículas antes de medir.
- **W4-4 fuera de ruta**: `OffRouteClippingChecks` registró 0,40 m contra `PinchosBajos` en la suite completa, con la escena `01_Titulo` abierta en el editor. Repetida con la escena vacía, pasó.

M9-09 sigue PARCIAL por el solape visual de mallas entre animales vecinos.

## Puentes de W1-3 y auditoría de mallas sólidas (PV-86)

En la Carrera por Equipos (W1-3, la pista del «duelo» reportado) las balsas atravesaban los puentes. Los tres `Puente_N` (modelo `W1_Bridge`) estaban girados 90°: el vano del modelo va en su eje X y `W1LevelsBuilder.Bridge` sumaba 90° al rumbo. Así quedaban a lo largo del cauce, como una pasarela de 4,6 m flotando a 0,6 m del agua en el centro, y sin collider (solo sus pilares eran sólidos). Ahora cruzan de orilla a orilla, con el pivote a 1 m sobre el agua (`SolidMeshAudit.BridgeLift`), y llevan un `MeshCollider` no convexo con la forma exacta en la capa Environment. Hueco medido con rayos: 4,8 m en el centro y 3,8 m a 5 m del eje. Los estribos de las orillas son sólidos. Decisión provisional, pendiente de playtest.

- **Gas Safari / QA / Auditar mallas sólidas sin collider (niveles y modos)** recorre los 31 niveles y las escenas de Fiesta e Infinito. Busca mallas de 2,2 m o más, cerca del cauce y con vértices a la altura de la balsa dentro del agua, que no tengan un collider sólido que choque con la balsa, e informa el hueco libre.
  - Resultado tras el cambio: 87 avisos, sin puentes de W1-3.
  - Por diseño: barreras de burbujas, boyas de lección y carteles del tutorial; las vallas y arbustos de W1-1, que conservan el collider del greybox al lado; los travesaños de Balsa-Gol, a 2,8 m.
  - Pendientes de playtest, sin cambios para no alterar saltos ni finales ensayados: `PuenteRoto` de W5-2 (hueco medido 0,2 m junto a las rampas del abismo), `ArcoTunel` de W5-5, el barco de carga de W1-5 tras la rampa final y el `GranMastil` de W2-3, que tiene su poste de anclaje sólido.
- **Corregir puentes sin collider (PV-86)**, **Corregir orientación y altura de puentes W1-3 (PV-86)** y **Medir hueco bajo puentes W1-3 (PV-86)**: los menús que aplicaron y midieron el cambio.
- `TeamRaceBotTests.W1_3_BothRaftsHitBridgesAndWallsAtFullSpeed`: las dos balsas a 14 m/s (Súper Pedo) contra los tres puentes por 5 carriles y en diagonal contra los muros de cada orilla, 42 tiradas.
  - Por el centro siempre pasan.
  - Nunca cruzan ni quedan incrustadas: solape final ≤ 0,15 m (contacto en reposo).
  - El solape momentáneo es de 0,6 m como máximo: un paso de física recorre 0,28 m.
  - Si una reaparición mueve la balsa a mitad de tirada, se registra y la tirada se repite una vez.
- Con los puentes nuevos pasan los bots de W1-3 en Historia (`W1LevelBotTests`) y en la Carrera por Equipos (`TeamRaceBotTests.W1_3_TwoBotRafts_RaceToTheFinish`).
