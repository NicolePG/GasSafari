# 06 · Modos, progresión, dificultad y logros

## 1. Modos de juego

| # | Modo | Jugadores | Desbloqueo | Resumen |
|---|---|---|---|---|
| 1 | Historia | 1-4 (local u online) + bots | Inicio | Los 31 niveles en orden con estrellas y mangos dorados |
| 2 | Contrarreloj | 1-4 | Al terminar un nivel | Repetir contra el fantasma del mejor intento |
| 3 | Espejo | 1-4 | Terminar W5-5 | Todos los niveles en espejo, mínimo dificultad Normal |
| 4 | Modificadores (Caos) | 1-4 | 30 estrellas | Reglas locas combinables |
| 5 | Fiesta | 2-4 (bots completan) | Terminar W1-5 | 8 minijuegos (5 de M7 y 3 de M10-02) |
| 6 | Infinito | 1-4 | Terminar W2-5 | Río procedural sin fin |
| 7 | Desafío Diario | 1-4 | Terminar W2-5 | Río generado con la fecha + 1 modificador |
| 8 | Carrera por Equipos | 2 balsas: local 2 vs 2 en pantalla dividida, online 2 vs 2 (M8-06; el diseño original pedía hasta 4 vs 4) | Terminar W1-5 | Dos balsas en la misma pista |

### Contrarreloj
- Fantasma: se graba posición y rotación de la balsa a 10 Hz del mejor tiempo del equipo; se reproduce semitransparente.
- Tabla local con los 5 mejores tiempos por nivel (nombre del equipo + personajes).
- Decisiones provisionales, pendientes de playtest (M7-01, 2026-11-22):
  - El fantasma se graba en toda carrera limpia de Historia o Contrarreloj (sin modificadores, sin Espejo y sin saltar una sección con la Ayuda Real); se guarda solo el mejor por nivel, en `persistentDataPath/ghosts/<id>.ghost` junto al guardado. Así el primer Contrarreloj de un nivel ya terminado tiene fantasma. Solo la balsa, en la capa Ghost, sin colisiones.
  - La tabla de los 5 mejores también se llena con esas carreras. No hay pantalla para escribir el nombre del equipo: se arma con los nombres de los animales ("Alex · Marty").
  - La diferencia con el fantasma se muestra 3 s bajo el cronómetro al pasar cada checkpoint (verde si van adelante) y en la meta; en resultados, "¡Nuevo récord! -2.4 s frente al fantasma".
  - Contrarreloj no ofrece la Ayuda Real; da estrellas, récord del nivel y frijolitos igual que Historia. No hay Contrarreloj en T-0 (no tiene cronómetro).

### Espejo
- Récords propios; recompensa de frijolitos x1.5.
- Decisión provisional, pendiente de playtest (M7-02, 2026-11-22): **se invierte la imagen y la entrada, no la geometría.** Las ~800 piezas de cada escena van en static batching (sus mallas se combinan al construir), así que una raíz con escala X = -1 en tiempo de ejecución movería los colisionadores pero no lo que se ve; tener 31 escenas espejo aparte sumaría ~100 MB al repositorio. En su lugar:
  - La cámara del nivel dibuja en una textura y una imagen a pantalla completa la muestra invertida en X, debajo del HUD (`MirrorScreen`); el HUD, la pausa y los resultados no se invierten.
  - La entrada de los humanos se invierte en X (moverse por el borde, apuntar, nadar) y los pings izquierda/derecha cambian de lado (`MirrorView`). Bots, física, splines, corriente, peligros, checkpoints y BotHints quedan iguales, por eso funcionan en los 31 niveles sin cambios.
  - Las flechas de peligro del HUD, los iconos de animales en el agua y los avisos (`Warn()`) usan la posición de pantalla invertida; los textos del mundo (carteles 3D, anillos y pings sobre los animales) se voltean para leerse al derecho; la repetición "¿Quién fue?" también se ve invertida.
  - Se nota en: los animales y los objetos con letras pintadas en la textura se ven espejados.
- Más decisiones provisionales: en Familiar la dificultad sube a Normal mientras se juega Espejo y vuelve a la elegida al jugar otro modo; Espejo no graba fantasma; los mangos dorados que se recogen cuentan para el nivel; terminar en Espejo con Amistades Rotas no cuenta para el logro "Amistades Rotas" (pide la historia). T-0 no tiene Espejo (se juega normal).

### Modificadores (Caos)
Se activan desde un menú antes del nivel. Los tiempos con modificadores no cuentan para estrellas.

| Modificador | Efecto | Se desbloquea con |
|---|---|---|
| Balsa jabonosa | `waterDrag` x0.5 | 30 estrellas |
| Gas infinito | El gas no se gasta | 30 estrellas |
| Gravedad lunar | Gravedad x0.4 | 40 estrellas |
| Pedos al revés | La fuerza se invierte | 40 estrellas |
| Cabezones | Cabezas x2 (cosmético) | 50 estrellas |
| Turbo corriente | Corrientes x1.5 | 50 estrellas |
| Cámara mareada | La cámara se balancea | 60 estrellas |
| Cámara única | La balsa se hunde al primer golpe | 70 estrellas |

Decisiones provisionales, pendientes de playtest (M7-03, 2026-11-22):
- Se combinan todos. El menú sale de la ficha del nivel (botón Modificadores, o Jugar con la tarjeta Modificadores); la selección queda en la partida para Repetir y Siguiente. Jugar sin ninguno pide elegir al menos uno.
- Alcance de cada uno: Pedos al revés invierte toque, ráfaga y cargado (no el Súper Pedo ni las habilidades); Turbo corriente multiplica la corriente del cauce (no el viento ni las zonas de rápidos); Gravedad lunar afecta toda la física del nivel y se devuelve al salir; Cabezones agranda la cabeza x2 (el sombrero crece con ella); Cámara mareada gira la cámara ±6° y la mueve ±2° de lado en un vaivén de 4 s; Cámara única: el escudo de coco sigue parando un golpe.
- Sin estrellas ni récord: tampoco graban fantasma ni entran en la tabla del Contrarreloj. Frijolitos: 20 por terminar + grupos x4 (sin "primera vez" ni estrellas nuevas, que no se guardan). Los mangos dorados recogidos sí cuentan (regla de M3-10).
- Ayuda Real: se ofrece igual (con Cámara única llega antes); saltar la sección no cambia nada porque no hay estrellas.
- Logros: cuentan los de acciones (pedos, sync, Súper Pedo, sinergias, Capitán Titanic) y las estadísticas; no cuentan los de terminar niveles (Sin un Rasguño, avance de Amistades Rotas; los de estrellas y mundos tampoco, porque no se guardan estrellas).

### Fiesta (minijuegos)

| Minijuego | Reglas | Duración |
|---|---|---|
| Balsa-Gol | 2 balsas (1 vs 1 o 2 vs 2) empujan una pelota de playa gigante a la portería rival | 3 min o 5 goles |
| Rey de la Balsa | Todos en una balsa que gira en una piscina redonda; cada pedo empuja a los animales a menos de 2.5 m. Gana el último a bordo | Mejor de 3 rondas |
| Pesca de Mangos | Cada jugador en una mini balsa individual; recoger más mangos | 90 s |
| Carrera de Burbujas | Mini balsas individuales con gaseosa infinita sobre una pista de obstáculos | 3 vueltas |
| Coco Caliente | Balsa compartida. El pedo de quien tiene el coco lo pasa al animal sentado más cercano. Al explotar, el coco lanza al agua a quien lo tiene | Rondas hasta que quede uno |
| Balsa Chocona | Mini balsas individuales en una piscina redonda: cada choque fuerte contra otra balsa da un punto al que embiste y tira al agua al chocado | 90 s |
| Relevo de Pedos | 2 balsas por equipos en un canal recto: ida y vuelta 2 veces; en cada tramo solo un animal de la balsa puede tirarse pedos y en cada extremo le pasa el relevo al compañero | 4 tramos |
| Tiro al Coco | Mini balsas amarradas frente a una feria de cocos sobre postes: cada pedo dispara un coco hacia atrás; derribar cocos da puntos | 60 s |

Decisiones provisionales, pendientes de playtest (M7-04, 2026-11-23):
- Flujo: tarjeta Fiesta → Local → sala (la Fiesta empieza con los puntos en cero) → pantalla de minijuegos (`PartySelectScreen`: los 5, los que faltan dicen "Próximamente", y los puntos acumulados) → escena del minijuego (`Scenes/Juego/Fiesta/<Escena>`) → resultados con "Otro minijuego" o "Repetir". "Terminar la Fiesta" muestra el ranking final y vuelve al menú principal.
- Participantes: los de la sala (humanos y bots) y, si faltan, bots de relleno hasta el mínimo del minijuego (2); Balsa-Gol pide número par, así que 3 se completan a 2 vs 2. Los bots de relleno usan los lugares y animales libres; no entran en la sala.
- Puntos de la Fiesta por puesto en cada minijuego: 1.º 3, 2.º 2, 3.º 1, 4.º 0. Los empatados comparten puesto (en un 2 vs 2 los ganadores son 1.º y los perdedores 3.º; un empate deja a todos 1.º). Valores en `ModesConfig.partyPoints`.
- Arenas: piscinas greybox con el agua y el cielo de día de T-0 y cámara fija que ve toda la arena. Los minijuegos no tienen pausa todavía.
- Cada minijuego terminado cuenta para el logro "Animal de Fiesta" (`partyPlayed`). Los pedos y las caídas suman a las estadísticas como en un nivel.
- Fiesta completa (2026-11-23, provisional): la sexta tarjeta de la pantalla de minijuegos juega los 5 seguidos en el orden de la tabla de arriba (Balsa-Gol, Rey de la Balsa, Pesca de Mangos, Carrera de Burbujas, Coco Caliente), con los puntos desde cero. En los resultados de cada uno no hay "Repetir": el botón dice "Siguiente (n/5)" y, en el último, "Ranking final", que vuelve a la pantalla de minijuegos con el ranking final abierto. Jugar minijuegos sueltos sigue igual. mus_party suena en la pantalla de minijuegos y en los minijuegos sin cortarse entre uno y otro; el ranking final pone mus_results. Frijolitos de la Fiesta (docs/06 §2: 5 a 25 según resultado), al abrir el ranking final, una vez por Fiesta: por el mejor puesto de un humano (1.º 25, 2.º 15, 3.º 10, 4.º 5) por la parte jugada de los 5 minijuegos, nunca menos de 5 si se jugó alguno.
- Balsa-Gol: J1 y J3 en la balsa azul, J2 y J4 en la naranja (bandera del color en la balsa). Pelota de 1.4 m de radio y 2 kg que flota. Portería de 10 m de boca y 3.5 m de fondo, con chaflanes a los lados y esquinas de la cancha a 45°. Tras un gol, 2.5 s de pausa y saque desde las salidas. Si la pelota se mueve menos de 1.5 m en 5 s (atrapada contra un borde o entre las dos balsas), "¡Saque neutral!": vuelve cerca del centro, a un punto al azar. Si se acaba el tiempo con empate, es empate.
- **Balsa-Gol, decisión provisional, pendiente de playtest**. Los bots rodean la pelota para alinearse detrás de ella y empujarla al centro de la portería rival. Entre dos balsas de bots, una ataca y la otra busca recuperar desde un costado a 6 m de la línea de tiro. El primer ataque se sortea, tras un gol arranca el equipo que lo recibió y tras un saque neutral se alterna. Cada 7 s se cede el ataque si la pelota avanzó menos de 1.5 m hacia la portería o la otra balsa quedó al menos un radio de pelota más cerca. Si hay humanos, los bots de ambas balsas pueden ir por la pelota y los compañeros de humanos conservan sus comandos y sincronía habituales. Las balsas de bots apuntan a 4 m/s al acercarse y 7 m/s al tirar. En estas balsas, los bots reservan el 30 % del tanque, inician ráfagas por encima del 80 % para tiros o recorridos de más de 4 m y espacian los toques según la recarga del personaje y la dificultad.
- Rey de la Balsa (M7-05): piscina redonda de 10 m de radio; la balsa gira a 30°/s y un resorte suave la devuelve al centro. Cada pedo (toque, ráfaga o cargado) tira al agua a los animales sentados a menos de 2.5 m de quien lo tira, salvo a los que están agarrados (docs/02 §7). El que cae queda fuera de la ronda y desaparece al segundo. Cada ronda empieza con todos repartidos por igual en el borde (con 4, a 90°: 2.8 m, fuera de alcance). Gana el minijuego quien gane 2 rondas; una ronda dura como mucho 60 s y, si se acaba o caen todos a la vez, nadie la gana; tope de 5 rondas, y después gana quien tenga más (con empates compartidos). Entre rondas hay 3 s. Los bots se acercan por el borde al rival más cercano, tardan entre 0.8 y 1.8 s en tirarse el pedo y a ratos se agarran (en pruebas, rondas de 6 a 20 s).
- Pesca de Mangos (M7-06): piscina cuadrada de 26 m; cada jugador sale de una esquina en su mini balsa (la balsa de siempre con radio 1 m, el modelo MiniRaft_J<n> con los tubos del color del jugador). Siempre hay 8 mangos flotando (el power-up P03, que también da gas); cada mango recogido reaparece 1.5 s después en otro punto libre, a más de 3 m de las balsas y 2.5 m de otros mangos. Gana quien tenga más mangos a los 90 s (empates compartidos). Los bots van al mango libre más cercano y evitan los que otro tiene mucho más cerca (en pruebas, 13-15 mangos cada uno en 40 s).
- Carrera de Burbujas (M7-07): pista ovalada (dos rectas de 20 m y curvas de 9 m de radio en la línea central, carril de 7 m) con una isla al medio y barandas altas; obstáculos: un poste en cada curva más otro en la de la derecha y una chicana de dos barreras de boyas en la recta de arriba. Cada jugador en su mini balsa (como en Pesca de Mangos) con la gaseosa (P05) puesta todo el tiempo: flota a 1 m sobre el agua. Salida en parrilla de 2 x 2 detrás de la línea de meta, a la mitad de la recta de abajo. Gana el primero en completar 3 vueltas; desde que llega, los demás tienen 20 s, y luego cuenta el puesto de llegada y, para los que no llegaron, lo que avanzaron; tope de 4 min. Como una mini balsa tiene un solo animal y su gas no alcanzaba (los bots iban a ~1.3 m/s, 3 vueltas eran 4 min), hay 3 filas de 3 frijoles (P01) por vuelta que reaparecen a los 4 s. El animal que cae al agua vuelve a su mini balsa a los 2.5 s (flotando a 1 m no se puede trepar nadando), y una balsa que avanza menos de 1 m en 8 s vuelve a la pista donde estaba. Los bots siguen una línea de carrera que esquiva los obstáculos (en pruebas con 4 bots, el primero llega en ~130 s y no hace falta devolver a nadie a la pista).
- Coco Caliente (M7-08), decisión provisional, pendiente de playtest: la piscina redonda de Rey de la Balsa (10 m) con una balsa compartida que no gira (el resorte la devuelve al centro). Uno tiene el coco-bomba sobre la cabeza; cuando se tira un pedo (toque, ráfaga o cargado) estando sentado, el coco vuela al animal sentado más cercano. Quien lo recibe espera 0.8 s antes de poder pasarlo (así no rebota en el acto). La mecha dura entre 8 y 14 s al azar en cada ronda y no se muestra; en los últimos 3 s el coco parpadea en rojo cada vez más rápido. Al explotar lanza al agua a quien lo tiene (6 m/s hacia afuera) y queda fuera del minijuego. Una ronda por explosión hasta que queda uno; cada ronda empieza con todos repartidos por igual en el borde y el coco en uno al azar de los que siguen, 3 s después de la explosión. Puesto: el último en pie gana; los demás, por cuánto aguantaron (el primero en volar queda último). Caerse al agua por otra cosa no elimina: se vuelve como siempre, y no se puede pasar el coco desde el agua. Los bots con el coco se acercan al más cercano y se tiran el pedo tras 0.3-1 s; sin el coco se alejan por el borde de quien lo tiene (en pruebas con 4 bots, ~10 pases y 3 rondas en ~30 s con mecha corta).
- **M10-02, tres minijuegos nuevos: decisión provisional, pendiente de playtest (2026-12-04).** docs/06 solo tenía los nombres; las reglas se diseñaron simples, distintas entre sí y de los 5 de M7, con la balsa, los power-ups y los bots de siempre. Van después de Coco Caliente (orden 6, 7 y 8) y usan las mismas reglas de la Fiesta: 2-4 jugadores con bots de relleno, puntos 3-2-1-0 por puesto, empates compartidos, cuenta 3-2-1, resultados y cámara fija.
  - **Fiesta completa con 8:** la tarjeta juega los 8 en el orden de la tabla (los 3 nuevos al final) y el botón dice "Siguiente (n/8)". La pantalla de minijuegos pasa a una grilla de 3 x 3 (8 minijuegos y la Fiesta completa). El logro "Fiestero" pide jugar los 8 minijuegos y los frijolitos de la Fiesta se reparten por la parte jugada de los 8 (antes, de los 5).
  - **Balsa Chocona** (`bump`, escena `Fiesta/BalsaChocona`): autos chocones con mini balsas (las de Pesca de Mangos, radio 1 m). Piscina redonda de 10 m (la de Rey de la Balsa, con baldosas verdes); cada uno sale del borde mirando al centro. Un choque entre dos mini balsas cuenta si se acercaban a 1.5 m/s o más: el que embiste (el que iba más rápido hacia el otro) suma 1 punto y el animal de la balsa chocada sale al agua hacia afuera a 3 m/s, salvo que esté agarrado (docs/02 §7): entonces el punto cuenta igual pero no cae. La misma pareja no vuelve a puntuar durante 1.5 s. El que cae vuelve a su mini balsa a los 2 s. Hay 4 frijoles (P01) flotando que reaparecen 4 s después de recogerlos en otro punto libre (una mini balsa con un solo animal se queda sin gas). Gana quien tenga más choques a los 90 s. Los bots persiguen a la balsa rival más cercana apuntando a donde estará en 0.6 s, y con menos de 30 % de gas van al frijol más cercano.
  - **Relevo de Pedos** (`relay`, escena `Fiesta/RelevoPedos`): carrera por equipos con los equipos y colores de Balsa-Gol (Azul: J1 y J3; Naranja: J2 y J4; 1 vs 1 o 2 vs 2, nunca impar). Cada equipo va en su balsa por su carril de un canal recto de 36 m, separado del otro por un muelle. La balsa del relevo es más chica que la normal (radio 1.4 m, el modelo de mini balsa teñido del color del equipo): en pruebas, una balsa de 2 m empujada por un solo animal no pasaba de 10 m por tanque. Hay que hacer 4 tramos: ida, vuelta, ida y vuelta. En cada tramo solo un animal de la balsa está de turno (lleva un disco de su color sobre la cabeza): sus pedos empujan; el compañero descansa sentado, sin moverse ni tirarse pedos, y recupera gas. Al empezar cada tramo el de turno pasa a popa y el que descansa a proa (si no, el que descansa ocupaba la popa y el de turno empujaba en diagonal contra la pared). Al cruzar la línea de boyas de su color, a 3 m del extremo, "¡Relevo!": el turno pasa al compañero y empieza el tramo siguiente. En un 1 vs 1 el único animal hace los 4 tramos. Hay 2 frijoles (P01) en cada carril, a 6 m del centro, que recargan al de turno (aunque los toque el compañero) y reaparecen a los 4 s; el que cae al agua vuelve a su balsa a los 4 s. Gana el equipo que termina primero los 4 tramos; si se acaban los 3 min, el que avanzó más (tramos completos y metros del tramo en curso). Los del equipo ganador quedan 1.º y los otros 3.º (empate: todos 1.º). Los bots apuntan al centro del carril en el extremo que toca (en pruebas con 4 bots, ~30 s y velocidades de 5-7 m/s).
  - **Tiro al Coco** (`shot`, escena `Fiesta/TiroCoco`): feria de tiro al coco. Cada jugador en su mini balsa, amarrada a su puesto en el borde sur de una piscina rectangular de 28 x 22 m (un resorte la devuelve a su lugar y no la deja girar). Enfrente, sobre postes en el agua, hay 8 cocos a entre 7 y 16 m y un coco dorado que va y viene sobre una boya a 18 m. Cada pedo (toque, ráfaga o cargado) dispara un coco desde el animal hacia donde apunta su chorro (hacia atrás del animal): se apunta moviéndose por el borde de la balsa y con la puntería del pedo. El coco sale a 16 m/s (22 m/s el cargado) con 8° de elevación y una gravedad reducida (3 m/s²), así que vuela casi recto hasta ~20 m y solo hay que apuntar a los lados; como mucho un disparo cada 0.4 s. Derribar un coco da 1 punto y el coco dorado 3; los cocos derribados vuelven a su poste a los 3 s. Gana quien tenga más puntos a los 60 s. Los bots eligen el coco en pie con mejor relación puntos/distancia (al dorado le apuntan adelantándose a su movimiento), se acomodan en el borde, ajustan la puntería y disparan cuando el error baja de 3° (reacción de 0.2-0.5 s).

### Infinito
- Tramos prefabricados de 30-60 m (`EndlessChunk`) etiquetados por mundo y dificultad (1-5).
- La dificultad sube cada 200 m. Un checkpoint cada 3 tramos. Termina al hundirse 3 veces.
- Récord de distancia local.
- Decisiones provisionales, pendientes de playtest (M7-09, 2026-11-24):
  - Flujo: tarjeta Infinito → Local → sala → escena `Scenes/Juego/Infinito/Infinito` (copia de la plantilla de nivel con `EndlessTrack`). "Siguiente" en los resultados vuelve a jugar y "Mapa" vuelve al menú principal.
  - Tramos (`EndlessChunkData` + prefab, menú `Gas Safari/Setup/Crear tramos de Infinito (M7)`): 17 recetas de 40-55 m sacadas de secciones de los niveles de M5, con sus mismos peligros, laterales y ajustes, más una salida de 30 m: W1 chorros (W1-1), puestos (W1-4) y compuertas (W1-2); W2 cajas y barriles (W2-1) y remolino (W2-4); W3 bancos de arena (W3-1), troncos (W3-2), fosas (W3-3) y cocodrilos (W3-4); W4 cristales (W4-2), géiseres (W4-3) y murciélagos (W4-4); W5 rápidos (W5-1) y curva rápida (W5-5); W6 fosas con chorros (W6-1) y lluvia de cocos (W6-4). Cada uno con frijoles (P01) para que el gas alcance. Dificultad de cada receta: W1 1-2, W2 2-3, W3 2-4, W4 4, W5-W6 5. Los 5 tramos con curva (30° o 45°) tienen variante a la izquierda y a la derecha.
  - Todos los tramos son planos, a la altura del agua base, con cauce de 12 m, paredes con rebote y una orilla del color del mundo: así encajan en cualquier orden. Por eso no hay tramos con rampas, cascadas ni abismos. El plano de agua sigue a la balsa. Arte greybox.
  - Generador (`EndlessPlanner`, System.Random propio): la dificultad pedida es 1 + metros/200 (máximo 5); elige al azar entre los tramos de esa dificultad (peso 3) y de una menos (peso 1), nunca el mismo dos veces seguidas, y la variante de la curva que deja el rumbo dentro de ±45° de la salida (el río nunca se cruza consigo mismo). Corriente base 0.3 m/s².
  - Checkpoint al entrar en cada tercer tramo; existen en todas las dificultades (también en Amistades Rotas). Se quitan los tramos anteriores al del checkpoint actual menos uno; el río se arma 240 m por delante y cada tramo se activa a 160 m. No hay pool: varios peligros guardan su posición del mundo al despertar (cocodrilos, cangrejos), así que los tramos se crean inactivos en su lugar por delante y se destruyen detrás.
  - Hundirse o volcar cuenta como perder una balsa; las dos primeras veces se reaparece en el último checkpoint como en un nivel ("¡Última balsa! Agárrense" antes de la tercera) y la tercera termina la partida. La puntuación es la distancia en metros (la más lejana a la que llegó la balsa); el HUD muestra metros, récord, dificultad y hundimientos, y avisa "¡Dificultad N!" cada 200 m.
  - Sin estrellas, tiempos de nivel, fantasma ni Ayuda Real; no cuenta para logros de terminar niveles. Guarda el récord (`SaveData.endlessMeters`, logro Kilómetro). Frijolitos: 5 + 1 cada 100 m, hasta 25.

### Desafío Diario
- Semilla = fecha `yyyyMMdd`. Genera un recorrido de 1500 m con 1 modificador fijo para ese día.
- Guarda mejor tiempo del día y racha de días seguidos.
- Decisiones provisionales, pendientes de playtest (M7-10, 2026-11-24). docs/06 define la semilla, el largo, el modificador y lo que se guarda; el resto se tomó así:
  - El recorrido sale del mismo generador de Infinito (M7-09) con la semilla `yyyyMMdd` de la fecha local del equipo: los mismos tramos, la misma dificultad que sube cada 200 m (llega a 5 a los 800 m) y un checkpoint cada 3 tramos, hasta pasar los 1500 m; la meta va al final del último tramo. Se arma completo al cargar la escena Infinito.
  - El modificador del día sale de la misma semilla (mezclada) entre los 8 de Caos, sin mirar si están desbloqueados. Se aplica al crear la balsa y se deshace al salir, como en Modificadores.
  - Es una carrera contra el reloj: hundirse reaparece en el checkpoint con la penalización de la dificultad, sin límite de hundimientos. Sin estrellas, récord de nivel, fantasma ni Ayuda Real; no cuenta para logros de terminar niveles.
  - Solo se guarda un desafío terminado (llegar a la meta). En `SaveData.daily` (M3-10): `lastDate` (yyyyMMdd), `best` = mejor tiempo de ese día (con penalizaciones) y `streak` = días seguidos con el desafío terminado: sube si el anterior fue ayer, vuelve a 1 si pasó más de un día y no cambia al repetir el mismo día. Logro Constante con 7.
  - Frijolitos (docs/06 §2, 5 a 25): la primera vez del día 15 + 2 por cada día de racha después del primero (máximo 25); repetirlo el mismo día, 5.
  - HUD: metros de 1500, modificador del día y mejor tiempo de hoy; en resultados, "Mejor de hoy" y la racha.

### Carrera por Equipos
- Pistas compatibles (marcadas `raceCompatible` en `LevelData`): W1-3, W2-2, W3-2, W4-1, W5-1, W5-5. Cada una tiene 2 puntos de salida.
- Choques entre balsas permitidos. Power-ups compartidos en la pista.
- Gana la primera balsa en la meta; mejor de 3 pistas.
- Decisión provisional, pendiente de playtest (M7-12, 2026-11-24): las 2 salidas (`TeamRaceSpawn`, equipo 0 = Azul a la izquierda, 1 = Naranja a la derecha) van a la altura de la puerta de salida, con la misma orientación, centradas en el cauce libre que se mide con rayos contra las paredes y separadas ±(media del ancho libre / 2) entre 2.4 m (radio de la balsa + 0.4 m) y 4.5 m. Quedan: W1-3 ±4 m (16 m libres), W2-2 ±4.5 m (42 m), W3-2 y W4-1 ±3 m (12 m), W5-1 y W5-5 ±3.5 m (14 m). Las pone `TeamRaceSpawnPass` (menú `Gas Safari/Setup/Colocar salidas de Carrera por Equipos (M7-12)` y al reconstruir el nivel con `GreyboxLevel.Finish`).
- Decisiones provisionales, pendientes de playtest (M7-11 local, 2026-11-24). docs/06 define las pistas, las 2 salidas, los choques, los power-ups compartidos, la primera en la meta y el mejor de 3; el resto se tomó así:
  - Equipos: Azul y Naranja (los de Balsa-Gol). Después de elegir animales, la pantalla "Arma los equipos" reparte a los humanos uno a cada lado (en orden de jugador); cada uno se mueve a la izquierda (Azul) o a la derecha (Naranja) con su mando o teclado. Máximo 2 animales por balsa (local 2 vs 2); el segundo animal del control doble va con su dueño. Las dos balsas salen siempre con 2 animales: los bots de la sala van donde hay lugar y bots de relleno completan (con el número de jugador y el animal libres, como en la Fiesta).
  - Pistas: 3 al azar sin repetir entre las compatibles cuyo mundo está abierto (si hay menos de 3, se repiten; con solo el Mundo 1 abierto las 3 son W1-3). "Sortear pistas" elige otras. Mejor de 3: la serie termina al llegar a 2 victorias (2-0 no juega la tercera).
  - Carrera: la balsa Azul es la del nivel y la Naranja una segunda balsa; las dos esperan la cuenta 3-2-1. Cada una avanza por los mismos checkpoints y, al hundirse, volcarse, caer a un abismo, quedar fuera del mundo o atascarse (bots), reaparece sola en su último checkpoint, corrida a su lado del cauce lo que deje la pared (en la salida, en su TeamRaceSpawn). Sin penalización de tiempo: el tiempo perdido ya cuenta. La reaparición de la Naranja no reinicia los peligros del nivel (solo la de la Azul, como en Historia).
  - Gana la primera balsa que cruza la meta y la carrera termina en ese momento (la otra se detiene). Aviso "¡Gana el Equipo X!" y, 2 s después, el panel de la serie: ganador de la pista (o de la serie), marcador, una fila por pista con el equipo ganador y su tiempo, y "Siguiente pista (n/3)" o "Volver al menú". Sin límite de tiempo por carrera.
  - Pantalla dividida vertical: Azul a la izquierda y Naranja a la derecha, cada mitad con la cámara de M1-15 (mismas distancias, inclinación y giro) siguiendo a su balsa y a sus propios caídos. El HUD muestra el cronómetro de la carrera arriba al centro con "Carrera n/3" debajo, y arriba de cada mitad el equipo, su puesto (1.º/2.º según los metros recorridos sobre el cauce) y sus victorias; abajo, los paneles de los 4 animales, cada equipo en su lado. Se esconden las cámaras de aire y el avance por checkpoints (son de una sola balsa), las flechas de peligro y los iconos de caídos fuera de cámara (se calculan sobre la pantalla entera).
  - Sin estrellas, récords, fantasma, frijolitos (docs/06 §2 no los da en este modo) ni Ayuda Real; no cuenta como nivel terminado para estadísticas ni logros. La pausa la abre cualquiera y detiene a las dos balsas; "Reiniciar nivel" vuelve a correr la pista actual sin ganador y "Salir" abandona la serie y vuelve al menú principal. La dificultad es la de la sala.
  - Peligros que buscan "la balsa" con una sola referencia (cocodrilos, compuertas, rocas, cocos, grúa) siguen apuntando a una sola; el cocodrilo gigante de W5-5 persigue a la que entra en su zona y la hace reaparecer a ella.
- Decisiones provisionales, pendientes de playtest (M8-06 online, 2026-12-05). Lo demás es igual que en local:
  - Online es 2 vs 2, no 4 vs 4: usa la sala de 4 cupos de M8-04 (3 conexiones de Relay) y los 5 animales no se repiten en la sala. Los cupos libres son bots.
  - En la sala, el anfitrión cambia el modo entre Historia y Carrera por Equipos. Al elegir Equipos, los jugadores se reparten uno a cada lado en orden de cupo y quien entra después va al equipo con menos jugadores. Cada jugador puede pulsar "Cambiar de equipo" si en el otro hay lugar (2 humanos por balsa). El anfitrión sortea las 3 pistas con "Sortear pistas" (pistas compatibles de los mundos que él tiene abiertos). Al iniciar, los cupos de bots completan cada balsa hasta 2 y el reparto queda fijo para toda la serie.
  - Cada instancia ve solo la cámara de la balsa de su equipo, sin pantalla dividida y sin la línea divisoria del HUD. Los dos recuadros de equipo, el cronómetro y los paneles de los 4 animales se muestran igual que en local.
  - El anfitrión simula las dos balsas, los checkpoints, las reapariciones, la meta y la serie. El invitado recibe el ganador y el marcador 10 veces por segundo, con el resto del estado de la carrera.
  - En el panel de la serie, solo el anfitrión pulsa "Siguiente pista" (el invitado ve "Esperando al anfitrión…") y la pista siguiente se carga para los dos sin volver a la sala. Al terminar la serie, "Volver a la sala" lleva a todos a la sala. El invitado puede salir con "Salir de la sala".
  - Si un jugador se desconecta, un bot toma su animal en su balsa (M8-05) y puede recuperarlo con el mismo código mientras dure la pista. Al pasar a la pista siguiente su animal sigue con el bot hasta que vuelva a unirse.
- **M8-06 HECHA (2026-12-05).** En W1-3, el editor y el Development Build de Windows compartieron el resultado y cargaron la segunda carrera. Cerrar y volver a abrir la ventana del invitado confirmó el relevo por bot y la recuperación del mismo animal y cámara en Naranja sin reiniciar el reloj. [Pruebas y build](13-prueba-online.md#m8-06--carrera-por-equipos-online).

### Jefes de Historia: pulpo y dragón (PV-86)

- Solo en Historia (solo, local y en línea). El pulpo sale en W1-1, W1-2 y W1-3 con 90, 120 y 150 de vida (+50 % en v1.1 para que una pelea de humanos dure 45-90 s); el dragón en W1-4 (Mercado Flotante) con 270 (1,8 veces el pulpo de W1-3), antes de la grúa de W1-5, que no cambia. Aparecen en la antepenúltima marca de la barra de recorrido (checkpoint `Active.Count − 3`, mínimo 1), a unos 26 m por delante, y cierran el cauce hasta caer o rendirse.
- Arena libre (v1.1): el jefe se coloca en el primer tramo del cauce sin piezas sólidas ni móviles cerca de la marca. Se prueban desplazamientos de 0, ±3, ±6… hasta ±36 m (sin pasar del checkpoint siguiente) y se elige el de menos invasores. Elegidos con la escena actual: W1-1 a 29 m (+3), W1-2 a 26 m, W1-3 a 17 m (−9) y W1-4 a 17 m (−9). Las orillas y muros del cauce no cuentan. Lo que aún invada la caja de la arena se oculta durante la pelea (peligros enteros, en el anfitrión y en el invitado) y vuelve al terminar. El bloqueo y los jefes usan la capa `Boss`, que solo choca con la balsa y los animales: nada del escenario los aplasta, los atraviesa ni los mueve.
- Entrada invulnerable de 2-3 s (el pulpo sube desde el agua con un rugido; el dragón llega volando, aleteando y con sombra, y ruge). En ese tiempo no recibe daño.
- Anti soft-lock: a los 120 s de pelea (`bossGiveUpTime`, antes 90) el jefe se rinde («El pulpo se hundió…», «El dragón se fue volando…») y el cauce se abre. Vencerlo o que se rinda no cambia estrellas ni récords: la carrera sigue y el guardado lo hace el anfitrión al llegar a la meta, como siempre.
- Pulpo: siempre en el agua; sube desde abajo. Barre con un tentáculo el carril avisado (1,2 s de aviso rojo); el golpe empuja la balsa de lado y, si la dificultad deja reventar cámaras y quedan 2 o más sanas, revienta una. Daño: mango 6; si otro animal acertó en los 2 s anteriores, +5 de equipo; choque fuerte 3. Munición de equipo (máx. 8): 2 mangos al abrir y uno cada 2,5 s, flotando cerca del carril de la balsa; se recogen pasando cerca.
- Dragón: entra volando desde el cielo y se posa sobre el agua delante de la balsa, justo detrás del cierre (modelo a escala 0,5, a 0,9 m sobre el agua y 2,2 m más allá del cierre), entero en la cámara normal sin moverla. Ataca cada 3,5 s (×0,7 con media vida): bola de fuego al punto de la balsa (1,4 s de aviso) o picada (1,2 s de aviso). Le dañan los pedos (`FartDelivery`, Súper Pedo, extra por SYNC) y la balsa al embestirlo a velocidad (≥ 6 m/s: 4 de daño, `dragonRamDamage`, 1,2 s de espera).
- Bots: recogen mangos al seguir el cauce y los lanzan cada 1,1–2,3 s; contra el dragón disparan sus pedos de siempre. Medido con 4 bots: pulpo vencido en 18,6 s (W1-1), 23,6 s (W1-2) y 34,4 s (W1-3); dragón en 35,8 s.
- Todos los valores son decisión provisional, pendiente de playtest. `onlineStoryBosses` (activada) es la bandera de corte solo para el modo en línea.

## 2. Progresión

Tres sistemas separados:

| Sistema | Cómo se gana | Para qué sirve |
|---|---|---|
| Estrellas (93) | 3 por nivel (docs/04) | Abrir mundos y modificadores |
| Mangos dorados (93) | 3 escondidos por nivel | Hitos de colección y Mundo 6 |
| Frijolitos (moneda) | Jugando | Tienda de cosméticos |

### Desbloqueo de mundos
W1: inicio · W2: 8 estrellas · W3: 20 · W4: 32 · W5: 45 · W6: 60 mangos dorados.

### Frijolitos
- Terminar un nivel: 20 (primera vez +30).
- Por estrella nueva: 10.
- Por grupo de sync x4: 1 (máximo 10 por nivel).
- Fiesta, Infinito, Desafío Diario: 5 a 25 según resultado.

### Hitos de mangos dorados
10: color de gas "Mango" · 25: balsa "Mango gigante" · 40: sombrero "Cáscara de mango" · 60: Mundo 6 · 80: estela de mangos · 93: título "Coleccionista Real".

La galería muestra los artículos que registra la tienda, las viñetas ya vistas y los logros conseguidos. Los hitos de 10, 25, 40, 60, 80 y 93 mangos abren para escuchar las pistas base de W1 a W6 respectivamente. Títulos de viñetas, regla de repetición y asignación de pistas: decisión provisional, pendiente de playtest.

### Tienda de cosméticos (frijolitos)

| Categoría | Artículos (precio) |
|---|---|
| Sombreros | Gorra del zoológico (inicial), Gafas de buceo (100), Sombrero pirata (100), Casco de explorador (120), Corona de flores (120), Gorro de chef (150), Sombrero vaquero (150), Corona dorada (premio de W6-5) |
| Colores de gas | Verde clásico (inicial), Humo negro (100), Neón rosa (120), Burbujas (150), Arcoíris (200), Brillantina dorada (250) |
| Balsas | Balsa naranja (inicial), Hoja de nenúfar (150), Caja de embalaje del zoológico (150), Tronco hueco (180), Flotador de coco (200), Bote salvavidas (200), Cáscara de sandía (250) |
| Celebraciones | Aplauso (50), Baile robot (80), Reverencia (80), Saludo de capitán (80), Voltereta (120), Paso de conga (120) |

Los cosméticos de balsa son del equipo (los elige el anfitrión); sombreros, colores y celebraciones son por jugador.

## 3. Dificultad

| Ajuste | Familiar | Normal | Amistades Rotas |
|---|---|---|---|
| `syncWindow` | 0.40 s | 0.25 s | 0.18 s |
| Checkpoints | Normales + extra marcados `familiarOnly` | Normales | Solo los marcados `hardKeep` |
| Daño a cámaras (`chamberDamageSpeed`) | Solo pinchos y mordidas | Pinchos, mordidas y golpes a más de 7 m/s | Pinchos, mordidas y golpes a más de 5 m/s |
| Recarga de gas | +25 % | Base | -15 % |
| Penalización por reaparecer | 0 s | 3 s | 6 s |
| Velocidad de peligros | x0.85 | x1 | x1.15 |
| `autoRespawnTime` | 4 s | 6 s | 8 s |

Se elige al empezar la partida y se puede cambiar entre niveles. Las estrellas valen igual en todas.

### Ayuda Real (opcional)
Tras 3 reapariciones en el mismo checkpoint aparece una oferta:
1. Ventana de sync +0.1 s hasta el siguiente checkpoint.
2. Checkpoint extra 50 % más adelante.
3. Saltar la sección (el nivel queda con máximo 1 estrella).

## 4. Premios de la pantalla de resultados

Se muestran 3 al azar entre los que tengan ganador (al menos 1 positivo y 1 de vergüenza):

| Premio | Para quien | Tipo |
|---|---|---|
| Maestro de la Sincronía | Más participaciones en grupos de sync | Positivo |
| Salvavidas | Más rescates | Positivo |
| Rey del Show | Más habilidades usadas | Positivo |
| Tragón | Más power-ups recogidos | Positivo |
| Pedo más inoportuno | Más pedos en el segundo previo a un choque o hundimiento | Vergüenza |
| Capitán Titanic | Más caídas al agua | Vergüenza |
| Gas Desperdiciado | Más veces sin gas | Vergüenza |
| Bello Durmiente | Menos pedos en total | Vergüenza |

Además: repetición "¿Quién fue?" de 3 s del peor choque, con flecha al jugador cuyo pedo lo causó.

## 5. Logros (26)

| # | Logro | Condición |
|---|---|---|
| 1 | Primer Pedo | Tirarse el primer pedo |
| 2 | Dueto | Primer grupo de sync x2 |
| 3 | Orquesta | Grupo de sync x4 |
| 4 | ¡Súper Pedo! | Primer Súper Pedo |
| 5 | Honda de la Selva | Lograr la sinergia |
| 6 | Terremoto | Lograr la sinergia |
| 7 | Fiesta Total | Lograr la sinergia |
| 8 | Dúo Pesado | Lograr la sinergia |
| 9 | Rescate Real | Lograr la sinergia |
| 10 | Capitán Titanic | Hundir la balsa 10 veces |
| 11 | Sin un Rasguño | Terminar un nivel sin perder cámaras |
| 12-17 | Mundo 1 ... Mundo 6 | Terminar cada mundo |
| 18 | Perfeccionista | Todas las estrellas de un mundo |
| 19 | Constelación | 93 estrellas |
| 20 | Coleccionista Real | 93 mangos dorados |
| 21 | Velocista | 3 estrellas en 10 niveles |
| 22 | Amistades Rotas | Terminar la historia en esa dificultad |
| 23 | Fiestero | Jugar los 8 minijuegos (5 hasta M10-02) |
| 24 | Kilómetro | 1000 m en Infinito |
| 25 | Constante | Desafío Diario 7 días seguidos |
| 26 | Rey de la Balsa (secreto) | Terminar W6-5 La Corona del Rey. Se muestra como "???" hasta desbloquearlo; da la corona dorada (cosmético) |

## 6. Estadísticas guardadas
Pedos totales, grupos de sync por tamaño, Súper Pedos, caídas, rescates, hundimientos, distancia recorrida, tiempo de juego, personaje más usado.
