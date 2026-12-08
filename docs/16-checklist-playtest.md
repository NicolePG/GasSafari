# 16 · Checklist de playtest final (entrega 08/12/2026)

Usa el build de `Builds/GasSafari_final/GasSafari.exe` (o el zip `GasSafari_Final.zip`). Marca cada casilla al comprobarla. Si algo falla, anota el número, el nivel o pantalla, qué hiciste y qué viste.

Los modos se desbloquean con el progreso (docs/06 §1). Para probar Espejo, Infinito, Diario o Modificadores sin jugar todo, usa un guardado que ya tenga avanzado ese progreso.

## Arranque y local

- [ ] 1. El juego abre en pantalla completa, muestra el título y llega al menú principal sin errores ni pantallas negras.
- [ ] 2. Un jugador con teclado: Espacio te une, las flechas cambian de animal y Enter confirma. **Jugar solo** llena los asientos libres con bots y avanza al mapa de Historia. Desde allí inicia un nivel.
- [ ] 3. Un jugador con mando: A / Cruz te une, el stick izquierdo te mueve por el borde, RT / R2 tira el pedo y Y / Triángulo usa la habilidad.
- [ ] 4. Dos jugadores (teclado y mando): cada uno controla su animal, los colores son distintos y la cámara encuadra a los dos.
- [ ] 5. Control doble con un mando (interruptor «Doble: Sí» en la selección): cada mitad del mando mueve un animal.
- [ ] 6. Súper Pedo: con el medidor lleno, LB + RB (o R en teclado) de dos jugadores lo lanza con cámara lenta, destello y sonido.
- [ ] 7. Caída al agua: un choque fuerte tira a un animal; nada de vuelta, sube con A / C y reaparece solo si tarda.

## Historia W1-1 hasta el jefe

- [ ] 8. Historia empieza con la viñeta de introducción y luego T-0 o W1-1 según el progreso.
- [ ] 9. W1-1 Fuentes del Zoo se termina con bots y una persona: checkpoints, mangos y resultados con estrellas.
- [ ] 10. W1-2, W1-3 y W1-4 cargan y se pueden terminar; los peligros (compuertas, lanchas, puestos) avisan antes de golpear.
- [ ] 11. W1-5, el jefe del puerto: la grúa avisa, golpea y el nivel se puede ganar; aparece la viñeta del jefe antes de Resultados.
- [ ] 12. Barra de progreso del HUD: avanza con la balsa, muestra las marcas de checkpoint y la bandera de meta, y no tapa nada importante.
- [ ] 13. Al cruzar la meta aparece «¡Nivel superado!» antes de los resultados.
- [ ] 14. Retratos del HUD: cada panel de jugador muestra el retrato correcto del animal (los 5 personajes), también con bots.

## Modos

- [ ] 15. Contrarreloj: el fantasma del mejor intento aparece y el récord se guarda.
- [ ] 16. Espejo: el nivel se ve invertido y los controles siguen respondiendo de forma lógica.
- [ ] 17. Modificadores: con «Gas infinito» y otro modificador activos, sus efectos se notan y se quitan al salir.
- [ ] 18. Fiesta completa: los 8 minijuegos se juegan en orden y al final aparece la clasificación.
- [ ] 19. Fiesta suelta: Balsa Chocona, Relevo de Pedos y Tiro al Coco se pueden elegir y terminar por separado.
- [ ] 20. Infinito: el río sigue generándose, la distancia sube y al hundirse aparecen los resultados.
- [ ] 21. Desafío Diario: muestra el modificador del día, termina en la meta de 1500 m y guarda la racha.
- [ ] 22. Carrera por Equipos local: pantalla dividida, dos balsas, la serie termina con un ganador.

## Online (dos ventanas: editor + build, o dos PCs con internet)

- [ ] 23. Historia → Crear sala online muestra un código de 6 caracteres; la otra ventana se une con ese código y ambas ven 2 jugadores.
- [ ] 24. Historia online W1-1: los dos ven la misma balsa, los pedos del invitado mueven la balsa del anfitrión y los resultados coinciden.
- [ ] 25. En ambas ventanas la barra de progreso avanza igual y los retratos del HUD son los correctos. En Equipos, la barra Naranja del invitado aparece debajo de su panel (arreglo de PV-78, ya visto en el invitado con el build de desarrollo).
- [ ] 26. Equipos online W1-3: el anfitrión en Azul y el invitado en Naranja; cada cámara sigue a su balsa y los dos ven al mismo ganador.
- [ ] 27. Reconexión: cierra la ventana del invitado a mitad de carrera; un bot toma su animal. Vuelve a unirte con el mismo código y recuperas tu animal.
- [ ] 28. Si el anfitrión sale, el invitado vuelve al menú con el aviso de conexión perdida.

## Menús, guardado e idioma

- [ ] 29. Pausa (Esc / Start): reanudar, opciones, reiniciar y salir al mapa funcionan; en online no se puede reiniciar.
- [ ] 30. Guardado: cierra el juego tras ganar un nivel; al volver, las estrellas, mangos y frijolitos siguen ahí.
- [ ] 31. Idioma: en Opciones cambia a English; menús, HUD y avisos cambian sin textos cortados. Vuelve a Español.
- [ ] 32. Opciones de audio y video: los volúmenes cambian al momento y se conservan al reiniciar el juego.
- [ ] 33. Tienda y galería: comprar un sombrero con frijolitos lo muestra en la balsa; la galería abre lo desbloqueado.
- [ ] 34. Créditos: aparecen «Un juego de Nicole», las licencias y el aviso legal; se desplazan con mando y teclado.
- [ ] 35. Rendimiento a ojo: sin tirones visibles en W1-1 con 4 jugadores ni en W4-1 (el nivel más pesado medido).
- [ ] 36. Selección en 16:9 y 16:10: los cuatro pasos y los colores de J1 a J4 se distinguen. Las tarjetas cambian de vacío a «Eligiendo…», «Listo» o «BOT» y muestran el animal asignado.
- [ ] 37. **Empezar** y Start/Options esperan a que todos los humanos confirmen. **Jugar solo** respeta el animal y el asiento de los humanos y los bots agregados. En Historia, el mapa permite cargar el nivel con esa tripulación.
- [ ] 38. **Cómo jugar** abre la misma guía desde el menú principal y la pausa, en español e inglés. Al salir desde la pausa, se regresa al menú de pausa.
- [ ] 39. Con un guardado nuevo, el aviso «¿Primera vez?» aparece en la primera entrada al menú principal. Regresa al menú y reinicia el juego para verificar que ya no se muestra.

**Verificación automática PV-79.** Lobby con teclado y mando simulados, y Cómo jugar desde el menú y la pausa. Capturas de ambos formatos y Smoke del ejecutable final de Historia, Equipos y Contrarreloj aprobados. Las casillas quedan para el playtest manual.
