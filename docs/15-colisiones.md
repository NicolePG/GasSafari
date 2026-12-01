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

Queda por reproducir la caída adicional de W5-5 con el puente activo y por revisar el clipping de avatares, sombreros, fauna, cámara y tienda cubierto por la entrada completa del backlog. La cobertura dinámica de la balsa se limita a los recorridos y maniobras de las pruebas.
