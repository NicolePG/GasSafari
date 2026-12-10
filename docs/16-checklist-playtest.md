# 16 · Checklist de playtest final (entrega 08/12/2026)

Usa el build de `Builds/GasSafari_final/GasSafari.exe` (o el zip `GasSafari_Final.zip`). Marca cada casilla al comprobarla. Si algo falla, anota el número, el nivel o pantalla, qué hiciste y qué viste.

Los modos se desbloquean con el progreso (docs/06 §1). Para probar Espejo, Infinito, Diario o Modificadores sin jugar todo, usa un guardado que ya tenga avanzado ese progreso.

## Arranque y local

- [ ] 1. El juego abre en pantalla completa, muestra el título y llega al menú principal sin errores ni pantallas negras.
- [ ] 2. Un jugador con teclado: Espacio te une, A/D y las flechas cambian de animal y Enter confirma. En carrera, prueba WASD y flechas juntos, Q/E para apuntar, Espacio para empujar, F para la habilidad y R para Súper Pedo. **Jugar solo** llena los asientos libres con bots y avanza al mapa.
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
- [ ] 40. W1-1 a W1-3 muestran un cartel de control por guardado. Repite los niveles: la leyenda de 4 s aparece y el cartel se omite. Comprueba teclado y mando en 16:9 y 16:10, incluidos los nombres de habilidad y su recarga; abre **Pausa > Cómo jugar** para consultar los controles.
- [ ] 41. Usa la habilidad de cada animal a máxima velocidad contra paredes, rocas, cajas y orillas en W1-1, W1-2, W2-1, W3-3, W4-1, W5-4 y W6-5. Comprueba que la balsa no atraviesa sólidos ni sale por una orilla y que funcionan los saltos y abismos previstos. Repite con bots y con el anfitrión online.
- [ ] 42. Mantén ↑ o W para avanzar y ↓ o S para empujar hacia atrás. Comprueba que baja el gas y que las pistas vuelven durante la carrera. Con el medidor lleno, pulsa R cerca de una orilla y otra vez frente a una pared. Comprueba que la balsa saltó y volvió al cauce.
- [ ] 43. En W1-3, junto al primer mango y antes del primer checkpoint, prueba un salto perpendicular a cada pared y una ráfaga junto a la orilla. Comprueba que el casco queda entre los dos muros.
- [ ] 44. T-0 con teclado: el paso 1 muestra «W / ↑» y se cumple al pulsar W o ↑. Cada paso dice «Paso N de 11», sale «¡Bien hecho!» en verde con sonido y luego el paso siguiente. La tarjeta no tapa la balsa, los retratos ni «¡SYNC x2!» en 16:9 y 16:10. Quédate 4 s sin tocar nada: la tarjeta parpadea. Repite con mando y en English.
- [ ] 45. Dos jugadores locales en W1-1: tras la leyenda sale «Cada jugador empuja con su tecla o botón. ¡Coordínense para el SYNC!». En una carrera online sale el aviso con tus teclas.
- [ ] 46. Sala online: el anfitrión ve los 4 pasos con el contador X/4 y el invitado ve «Esperando al anfitrión…». Al entrar por Unirse se lee «Escribe el código que te dio el anfitrión.».
- [ ] 47. Al empezar cualquier nivel de Historia aparece 2–3 s el cartel con el nombre y la mecánica, sin tapar la cuenta atrás. Pulsa W en carrera: la balsa responde sin retraso perceptible y el animal se agacha al pulsar Espacio.

**Verificación automática PV-79.** Lobby con teclado y mando simulados, y Cómo jugar desde el menú y la pausa. Capturas de ambos formatos y Smoke del ejecutable final de Historia, Equipos y Contrarreloj aprobados. Las casillas quedan para el playtest manual.

**Verificación automática PV-82.** Los tres Smoke del ejecutable final devolvieron 0, sin excepciones. El guardado aislado de W1-1 conservó 3 estrellas, 1 mango y 90 frijolitos al cerrar. Las capturas de W1-1 muestran la leyenda con teclado y mando simulados en 16:9 y 16:10. El cierre y reapertura con el perfil normal sigue en la casilla 30.

## v1.1 · Historia, controles y cocodrilos

- [ ] Iniciar y repetir W1-1 en Historia. Dejar que termine la viñeta una vez y omitirla con Enter o A/Cruz en el siguiente intento. Ver el aviso de obstáculos y confirmar que el cronómetro empieza con la carrera.
- [ ] En W1-1, W1-2 y W1-3, llegar a la primera marca con icono de cocodrilo. Leer la pista durante 7 s, probar la mordida a baja velocidad y luego usar los pedos para alejarse. Mirar los avisos y las barras en 16:9 y 16:10 con teclado y mando.
- [ ] Probar W/↑ y el empuje normal cerca de paredes, rocas, cajas y bordes con Alex, Marty, Melman, Gloria y Rey Julien en W1-1, W1-2, W1-3, W2-1 y W4-1. Revisar que la balsa conserva el control y el cauce.
- [x] En dos clientes v1.1 por Relay, omitir en el anfitrión y dejar la viñeta en el invitado. La cuenta empezó dentro del plazo y el invitado recibió los estados de los dos cocodrilos del primer checkpoint.
- [x] Ejecutar los tres Smoke de v1.1 en Windows x64 Mono. Historia, Carrera por Equipos y Contrarreloj devolvieron código 0 sin excepciones. Historia volvió a leer 3 estrellas del guardado aislado.

## v1.1 · Jefes, derrota, puentes, Súper Pedo y balsa (PV-86)

- [ ] W1-1, W1-2 y W1-3 con humanos: el pulpo sube del agua con un rugido y no recibe daño 2-3 s. Medir que la pelea dure 45-90 s con mangos y choques. Ningún obstáculo atraviesa ni empuja al pulpo.
- [ ] W1-4: el dragón llega volando con aleteo, sombra y rugido, se posa sobre el agua delante de la balsa y se ve entero con la cámara normal. Le dañan los pedos y embestirlo a velocidad.
- [ ] En cada aparición del jefe sale durante 7 s el aviso con tu tecla real (teclado y mando), queda la línea de recordatorio bajo la barra y, al salir los primeros mangos, la pista corta. Revisar en 16:9 y 16:10 que no tapen la balsa. Repetir en inglés.
- [ ] Dejar caer a todos sin volver: a los 5 s sale «¡Perdiste!», con regreso al menú a los 6 s o con Enter, Espacio, A o Start. Una caída normal con reaparición no debe mostrarlo. En línea lo ven anfitrión e invitado y los dos vuelven al menú.
- [ ] Carrera por Equipos en W1-3: los tres puentes cruzan el canal, se pasa por debajo por el centro y la balsa choca contra los estribos de las orillas sin atravesarlos. Repetir con bots.
- [ ] Súper Pedo con los 5 animales sin agarrarse: nadie sale despedido, ni recto ni girado hacia la orilla. Un animal muy lejos o hundido vuelve a su asiento en ~1,5 s.
- [ ] La balsa lleva tubos de colores, mástil, banderín y guirnalda. En Carrera por Equipos cada balsa luce Azul o Naranja (local, online y con bots). Comprobar que los FPS no bajan de forma notable.

