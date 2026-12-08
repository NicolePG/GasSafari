# 17 · Guía del juego para quien no lo programó

Versión del juego: **1.0.0** (Unity 2022.3.62f2, URP, Windows x64, Mono). Guía escrita el 7 de diciembre de 2026 a partir del código y las escenas del repositorio, no solo de los documentos de diseño. Donde algo es una decisión provisional o no está terminado, se dice.

Índice: [1. Qué es](#1-qué-es-gas-safari) · [2. Estructura](#2-estructura-mundos-niveles-estrellas-y-guardado) · [3. Modos](#3-los-8-modos-de-juego) · [4. Controles](#4-controles-unirse-jugar-solo-y-bots) · [5. Local](#5-multijugador-local) · [6. Online](#6-multijugador-online) · [7. Arquitectura](#7-arquitectura-del-proyecto) · [8. Prueba en 20 minutos](#8-cómo-probar-el-juego-en-20-minutos) · [9. Limitaciones](#9-limitaciones-conocidas-y-decisiones-provisionales) · [10. Defensa](#10-preguntas-que-podrían-hacerte-en-la-defensa)

---

## 1. Qué es GAS SAFARI

**GAS SAFARI: ¡Todos a la Balsa!** es un juego 3D cooperativo de físicas para 1 a 4 personas. Cinco animales escapados del zoológico van en **una sola balsa inflable sin remos**. La única forma de moverla es tirarse pedos, y funciona mucho mejor si lo hacen **al mismo tiempo**.

- **Objetivo de cada nivel:** llevar la balsa por un río con obstáculos desde la puerta de salida hasta la meta, lo más rápido posible y sin hundirla.
- **Tono:** humor familiar (10+), sin violencia: nadie muere, los animales caen al agua y vuelven. Fallar es gracioso: cámara lenta, premios de vergüenza y una repetición "¿Quién fue?" del peor choque.
- **Idea central:** coordinarse rinde más que empujar fuerte. Dos pedos juntos valen más que dos pedos por separado.

### La balsa

Es un cuerpo físico redondo (radio 2 m) que flota sobre 4 **cámaras de aire** (una por cuadrante). Cada animal se sienta en un punto del borde y su pedo sale hacia afuera, así que empuja la balsa **hacia el lado contrario**. Ejemplo: si estás en la popa (atrás) y te tiras un pedo, la balsa avanza; si estás a la izquierda, la balsa se va a la derecha y además gira.

| Concepto | Cómo funciona |
|---|---|
| Toque | Pulsar y soltar rápido (menos de 0,15 s). Gasta poco gas. Sirve para corregir. |
| Ráfaga | Mantener el botón. Empuje continuo. Sirve para acelerar en rectas. |
| Pedo cargado | Mantener "Aguantar" de 0,5 a 1,5 s y soltar con el botón de pedo: un impulso grande para saltar o escapar. |
| Puntería | Girar el trasero hasta ±40°: el empuje deja de pasar por el centro y la balsa gira. |
| Gas | Cada animal tiene su tanque, que se recarga solo si deja de disparar un rato. Sin gas sale un humito y el animal tose. |
| Sincronía (sync) | Si dos o más animales **distintos** empiezan un pedo dentro de 0,25 s (en Normal), el pedo vale x1,3 (2 animales), x1,6 (3) o x2 (4) y se ve "¡SYNC x2!". |
| Medidor de equipo | Sube con cada sync y con los mangos dorados. Al llegar a 100 aparece "¡SÚPER PEDO LISTO!". |
| Agarrarse | Mantener un botón: el animal se sujeta a la cuerda y no cae por golpes, pero no puede disparar ni moverse. |
| Cámaras de aire | Pinchos, mordidas y choques fuertes revientan la cámara de ese lado y la balsa se inclina. Sin cámaras, se hunde y el equipo vuelve al checkpoint. |
| Caída al agua | Un choque fuerte tira a los que no están agarrados. Nadan de vuelta y suben a la balsa; si tardan más de 6 s, reaparecen solos sobre ella. |

### El Súper Pedo

Con el medidor lleno, cada jugador pulsa su botón de equipo (LB + RB en mando, R en teclado). La ventana dura 1 s desde la primera pulsación. La **potencia es la proporción de animales que pulsaron** (los bots pulsan solos). La balsa sale lanzada hacia adelante y hacia arriba (un arco de unos 25 m a potencia completa) con cámara lenta. Algunos abismos (W4-3, W5-2 y W6-5) **solo se cruzan con Súper Pedo**: justo antes hay un géiser de gas dorado que llena el medidor. Si el equipo cae dos veces en el mismo abismo, aparece un puente de boyas.

### Mangos, frijoles y checkpoints

- **Mangos dorados:** 3 escondidos por nivel (uno en la ruta, uno que pide habilidad o riesgo y uno escondido). Son coleccionables, suman 15 al medidor de equipo y abren premios.
- **Power-ups:** frijoles (gas al 100 %), locoto (pedos de fuego que queman lianas y cajas), mango (+50 % de gas al equipo), coco escudo (para un golpe), gaseosa (la balsa flota 3 s), cebolla (la fauna huye).
- **Checkpoints:** cada 70-190 m. Si la balsa se hunde o vuelca, reaparece en el último checkpoint con el gas lleno. En Normal cuesta +3 s.

### Los 5 personajes

Cada balsa lleva de 1 a 4 animales, sin repetir. Cada uno tiene estadísticas, una pasiva y una habilidad (recarga en segundos).

| Animal | Rol | Pasiva | Habilidad (botón Y / F) |
|---|---|---|---|
| **Alex** (león) | Líder todoterreno, fácil | *Estrella del Show*: si entra en un sync, la ventana de sync de todo el equipo sube +0,08 s durante 3 s | *Rugido de la Selva* (18 s): cono de 8 m hacia adelante que rompe objetos frágiles (cajas, barriles), espanta a la fauna 4 s y frena la balsa |
| **Marty** (cebra) | Velocista | *Pulmones de Cebra*: recarga gas más rápido y antes | *Galope Turbo* (12 s): impulso fuerte y menos roce con el agua durante 2 s, con estela de rayas |
| **Melman** (jirafa) | Soporte y navegante | *Vista Alta*: los avisos de peligro salen 3 s antes. *Botiquín*: mantener la habilidad 1,5 s repara una cámara (1 vez por checkpoint) | *Cuello Gancho* (15 s): rescata a un compañero en el agua a menos de 10 m o se engancha a un ancla y la balsa gira alrededor de ella |
| **Gloria** (hipopótama) | Motor y ancla | *Peso Pesado*: el viento y la corriente lateral empujan 30 % menos | *Panzazo* (20 s): cae de panza, frena el giro, empuja en la dirección de la corriente y escapa de remolinos |
| **Rey Julien** (lémur) | Caos y coordinador, difícil | *Corona Magnética*: atrae power-ups a 6 m. *Salto* (A / C): salta hasta 4 m fuera de la balsa para atrapar algo | *Fiesta Real* (30 s): 4 s en los que todo pedo cuenta como sync completo y el medidor sube al doble |

**Sinergias** (combinaciones de habilidades con nombre y logro): Honda de la Selva (Galope durante el Cuello Gancho), Terremoto (Panzazo y Rugido a menos de 1 s: rompe rocas), Fiesta Total (Súper Pedo durante la Fiesta Real: 150 %), Dúo Pesado (Alex y Gloria juntos en un sync) y Rescate Real (Melman rescata a Julien, que vuelve con el gas lleno).

---

## 2. Estructura: mundos, niveles, estrellas y guardado

### Los 31 niveles

Un tutorial más 6 mundos de 5 niveles. El nivel 5 de cada mundo es un **jefe** (persecución o evento). Cada nivel enseña una mecánica nueva y tiene un "momento estrella" (por ejemplo, una fuente que lanza la balsa por encima de una reja).

| Mundo (desbloqueo) | Niveles | Jefe |
|---|---|---|
| **T-0** Piscina del Zoológico (inicio) | Tutorial de 10 lecciones con barreras de burbujas: toque, borde, puntería, ráfaga, sync, frijoles, pings, agarrarse, cargado y Súper Pedo | — |
| **W1** Fuga del Zoológico, ciudad de noche (inicio) | W1-1 Fuentes del Zoo · W1-2 Alcantarillas · W1-3 Río de la Ciudad · W1-4 Mercado Flotante | W1-5 Persecución en el Puerto: una grúa sigue a la balsa con ganchos y contenedores |
| **W2** Mar Abierto (8 estrellas) | W2-1 Cajas a la Deriva · W2-2 La Tormenta · W2-3 Cementerio de Barcos · W2-4 El Gran Remolino | W2-5 Arrecife de Coral: tentáculos gigantes en 3 fases |
| **W3** Selva de Madagascar (20 estrellas) | W3-1 Playa de Llegada · W3-2 Río de Lianas · W3-3 Territorio de las Fosas · W3-4 Pantano de los Cocodrilos | W3-5 La Gran Fiesta Lémur: obstáculos que se mueven al ritmo de la música |
| **W4** Cuevas y Volcán (32 estrellas) | W4-1 Cascadas Escalonadas · W4-2 Cueva de Cristal · W4-3 Géiseres de Vapor · W4-4 Río Subterráneo | W4-5 Corazón del Volcán: rocas que caen y un derrumbe que persigue a la balsa |
| **W5** El Gran Regreso, cañón (45 estrellas) | W5-1 Rápidos del Cañón · W5-2 Rampas del Abismo · W5-3 Laberinto de Manglares · W5-4 La Represa | W5-5 El Megatobogán Final: un cocodrilo gigante persigue a la balsa |
| **W6** Reino de Julien, secreto (60 mangos dorados) | W6-1 Fiesta en Espejo · W6-2 Noche sin Luz · W6-3 Todo a Contracorriente · W6-4 Lluvia de Cocos | W6-5 La Corona del Rey: un tramo de cada mundo y dos Súper Pedos obligatorios |

Entre mundos hay **viñetas** cortas de historia (se pueden saltar): la fuga del zoológico, el mar abierto, la isla, la fiesta de los lémures, el volcán, el regreso a casa y el Reino de Julien.

### Estrellas y progresión

- **Estrellas (93 en total, 3 por nivel):** 1 por terminar, 2 si el tiempo es igual o menor que Plata, 3 si es igual o menor que Oro **y** la balsa no se hundió. Abren mundos y modificadores.
- **Mangos dorados (93):** hitos a los 10, 25, 40, 60 (Mundo 6), 80 y 93 mangos, con cosméticos y pistas de música en la galería.
- **Frijolitos (moneda):** se ganan jugando (20 por terminar un nivel, +30 la primera vez, 10 por estrella nueva, hasta 10 por syncs de 4) y se gastan en la **tienda**: sombreros, colores de gas, balsas y celebraciones (31 artículos). Todo se ve en el nivel.
- **26 logros** (el último es secreto, "Rey de la Balsa") y estadísticas (pedos, syncs, caídas, rescates, distancia, tiempo de juego).
- **Dificultad:** Familiar, Normal y Amistades Rotas. Cambian la ventana de sync (0,40 / 0,25 / 0,18 s), los checkpoints, el daño a las cámaras, la recarga de gas, la penalización (0 / 3 / 6 s) y la velocidad de los peligros. Las estrellas valen igual.
- **Ayuda Real:** tras 3 reapariciones en el mismo checkpoint, el juego ofrece una ventana de sync más amplia, un checkpoint extra o saltar la sección (el nivel queda con máximo 1 estrella).

### Guardado

- **Dónde:** `%USERPROFILE%\AppData\LocalLow\DefaultCompany\GasSafari\save.json` (la ruta usa el `companyName` de Unity, que quedó en `DefaultCompany`). Junto a él quedan `save.json.bak`, la carpeta `ghosts\` (fantasmas de Contrarreloj) y `Photos\` (modo foto).
- **Cómo:** JSON con escritura atómica: primero a un archivo temporal, luego reemplazo, y copia `.bak` del guardado anterior. Si el JSON está dañado, carga el `.bak`; si tampoco sirve, empieza de cero.
- **Qué guarda:** mejor tiempo, estrellas y mangos de cada nivel (los mangos como máscara de bits), récords de Espejo, tabla de 5 mejores de Contrarreloj, frijolitos, cosméticos comprados y equipados, logros, estadísticas, récord de Infinito, Desafío Diario (fecha, mejor tiempo y racha), viñetas vistas, si ya se mostró el aviso "¿Primera vez?" y las opciones (volúmenes, video, controles, accesibilidad, idioma y dificultad).

---

## 3. Los 8 modos de juego

| Modo | Jugadores | Se desbloquea | Cómo se gana |
|---|---|---|---|
| **Historia** | 1-4, local u online, con bots | Desde el inicio | Terminar los 31 niveles; cada nivel da estrellas, mangos y frijolitos |
| **Contrarreloj** | 1-4 | Al terminar un nivel | Batir el tiempo del **fantasma** (la balsa semitransparente de tu mejor intento). Muestra la diferencia en cada checkpoint y guarda los 5 mejores tiempos |
| **Espejo** | 1-4 | Terminar W5-5 | Terminar el nivel visto al revés. Récords propios y frijolitos x1,5. Mínimo Normal |
| **Modificadores (Caos)** | 1-4 | 30 estrellas | Jugar con reglas locas combinables: balsa jabonosa, gas infinito, gravedad lunar, pedos al revés, cabezones, turbo corriente, cámara mareada y cámara única. No dan estrellas ni récords |
| **Fiesta** | 2-4 (los bots completan) | Terminar W1-5 | 8 minijuegos sueltos o la Fiesta completa. Cada minijuego da 3-2-1-0 puntos por puesto; gana quien sume más |
| **Infinito** | 1-4 | Terminar W2-5 | Llegar lo más lejos posible en un río que se genera solo. La dificultad sube cada 200 m; termina al hundirse 3 veces. La puntuación son los metros |
| **Desafío Diario** | 1-4 | Terminar W2-5 | El mismo río de 1500 m para todos en un día (se genera con la fecha) con 1 modificador del día. Se gana el mejor tiempo y se guarda la racha de días seguidos |
| **Carrera por Equipos** | 2 balsas: Azul contra Naranja | Terminar W1-5 | Llegar primero a la meta. Mejor de 3 pistas (W1-3, W2-2, W3-2, W4-1, W5-1 y W5-5) |

### Los 8 minijuegos de la Fiesta

| Minijuego | Reglas en una frase | Duración | Cómo se gana |
|---|---|---|---|
| Balsa-Gol | Dos balsas (Azul: J1 y J3; Naranja: J2 y J4) empujan una pelota de playa gigante a la portería rival | 3 min o 5 goles | Más goles |
| Rey de la Balsa | Todos en una balsa que gira; cada pedo tira al agua a los vecinos a menos de 2,5 m (agarrarse protege) | Mejor de 3 rondas | Ganar 2 rondas siendo el último a bordo |
| Pesca de Mangos | Una mini balsa por jugador en una piscina con 8 mangos que reaparecen | 90 s | Más mangos |
| Carrera de Burbujas | Mini balsas flotando con gaseosa en una pista ovalada con obstáculos | 3 vueltas | Llegar primero (los demás tienen 20 s más) |
| Coco Caliente | Balsa compartida: el pedo de quien tiene el coco-bomba lo pasa al más cercano; al explotar, quien lo tiene sale volando | Rondas hasta que quede uno | Ser el último en pie |
| Balsa Chocona | Autos chocones con mini balsas: cada choque fuerte da un punto al que embiste y tira al agua al chocado | 90 s | Más choques |
| Relevo de Pedos | Dos balsas por equipos en un canal: ida y vuelta dos veces; en cada tramo solo empuja el animal de turno y en cada extremo pasa el relevo | 4 tramos o 3 min | Terminar primero los 4 tramos |
| Tiro al Coco | Mini balsas amarradas frente a una feria: cada pedo dispara un coco hacia atrás contra cocos sobre postes | 60 s | Más puntos (coco normal 1, dorado 3) |

La **Fiesta completa** juega los 8 en ese orden ("Siguiente (n/8)") y termina con un ranking final que reparte frijolitos.

---

## 4. Controles, unirse, Jugar solo y bots

| Acción | Mando (Xbox / PlayStation) | Teclado |
|---|---|---|
| Unirse en la selección | A / Cruz | Espacio |
| Confirmar en menús | A / Cruz | Enter |
| Moverse por el borde de la balsa | Stick izquierdo | A / D |
| Apuntar el pedo (±40°) | Stick derecho | Q / E |
| Pedo: toque o ráfaga (mantener) | RT / R2 | Espacio |
| Aguantar (cargar) | LT / L2 | Shift izquierdo |
| Habilidad (mantener 1,5 s: Botiquín de Melman) | Y / Triángulo | F |
| Agarrarse (mantener) | B / Círculo | Ctrl izquierdo |
| Súper Pedo (botón de equipo) | LB + RB / L1 + R1 | R |
| Pings: ¡Ahora!, Espera, izquierda, derecha | Cruceta | 1, 2, 3, 4 |
| Nadar / subir / salto de Julien | Stick izquierdo + A / Cruz | WASD + C |
| Pausa | Start / Options | Esc |

- Todo se puede remapear en **Opciones → Controles**, por dispositivo, con vibración e intensidad.
- **Pings:** sirven para coordinarse sin micrófono. Si dos jugadores marcan "¡Ahora!" en 2 s, aparece una cuenta 3-2-1 y en "¡YA!" la ventana de sync se amplía.
- **Selección de personajes:** muestra cuatro pasos y una tarjeta por jugador con el color de J1 (naranja), J2 (azul), J3 (verde) y J4 (morado). Cada jugador pulsa Espacio o A para unirse, elige su animal con izquierda/derecha y confirma. La tarjeta pasa de vacía a "Eligiendo…" y "Listo". **Empezar** (o Start/Options) se habilita cuando todos los humanos confirmaron.
- **Jugar solo:** el botón completa los asientos libres con bots en la dificultad elegida y sigue al mapa o al modo. También se pueden agregar bots uno por uno (la tarjeta dice "BOT").
- **Control doble:** con un mando, el interruptor "Doble: Sí" de la selección deja manejar dos animales (mitad izquierda y mitad derecha del mando). Solo con mando.
- **Bots:** navegan siguiendo el cauce, se suman a los syncs de los humanos (90 % en Familiar, 75 % en Normal, 60 % en Amistades Rotas), usan su habilidad cuando corresponde, se agarran ante peligros y pulsan el Súper Pedo cuando un humano abre la ventana (o solos en los abismos que lo exigen).

---

## 5. Multijugador local

- **Hasta 4 jugadores en el mismo equipo y la misma balsa**, en **una sola pantalla**. Cada uno usa su mando o el teclado (el teclado sirve para un jugador). La cámara encuadra la balsa y a quien esté en el agua; si alguien sale de cámara, aparece su icono en el borde.
- Los asientos libres se completan con bots si se pide (Jugar solo o agregar bot).
- **Carrera por Equipos local:** **pantalla dividida vertical**, Azul a la izquierda y Naranja a la derecha, cada mitad con su propia cámara. Después de elegir animales, la pantalla **"Arma los equipos"** reparte a los humanos uno a cada lado en orden de jugador; cada uno se cambia con izquierda (Azul) o derecha (Naranja). Máximo 2 animales por balsa; si falta alguien, entra un bot. "Sortear pistas" elige 3 pistas al azar entre las de mundos abiertos.
- En la **Fiesta**, Balsa-Gol y Relevo de Pedos usan los mismos equipos: Azul = J1 y J3, Naranja = J2 y J4.

---

## 6. Multijugador online

### Qué usa

| Pieza | Para qué |
|---|---|
| **Netcode for GameObjects 1.15.1** (NGO) | Conexión anfitrión-cliente, objetos en red, RPC y escenas en red |
| **Unity Transport** con **Relay** (protocolo DTLS, cifrado) | Conecta a los jugadores a través de un servidor de retransmisión de Unity, sin abrir puertos ni conocer IP |
| **Lobby** | Crea la sala privada de 4 cupos y su **código de 6 caracteres**; guarda el código de Relay para que los invitados se conecten |
| **Authentication** (anónima) | Da a cada instancia una identidad de Unity Gaming Services sin cuenta ni contraseña. El argumento `-gasSafariProfile <nombre>` elige un perfil distinto por ventana |

El código está en `Assets/_Project/Scripts/Online/` (`NetSession`, `NetRoomLobby`, `NetRoomConnection`, `OnlineMatch`, `NetworkRaft`, `NetworkCrew`, `RemoteCommandSource`, `OnlineRoster`).

### Cómo se juega

1. **Anfitrión:** Jugar → Historia → **Crear sala online** → Crear sala online. Aparece el código (por ejemplo `K7QF2M`), "Estás en la sala" y "Anfitrión (tú)". Copiar código.
2. **Invitado:** Jugar → Historia → **Unirse con código**, escribe el código y pulsa Unirse. Si el formato está mal (por ejemplo `AB-123`), el juego lo indica sin salir de la pantalla.
3. Cada uno elige un animal distinto (el juego no deja repetir). El anfitrión elige el nivel o cambia el modo a **Carrera por Equipos** y pulsa Iniciar. Los cupos vacíos son bots.
4. Al terminar, ambos ven el mismo resultado; el anfitrión decide volver a la sala. Cualquier invitado puede salir con "Salir de la sala".

Solo **Historia** y **Carrera por Equipos** tienen modo online.

### Anfitrión con autoridad

El **anfitrión** es quien crea la sala. Su computadora es la única que **simula la física**: la balsa, los animales, los peligros, los checkpoints, las reapariciones, la meta y los puntajes. Los invitados **no simulan**: envían lo que pulsan y dibujan el estado que les llega.

Por qué así:

- La balsa es **un solo objeto físico compartido por 4 personas**. Si cada computadora simulara su propia balsa, las simulaciones físicas se separarían en segundos (la física de Unity no es determinista entre máquinas) y habría que corregirlas a la fuerza todo el tiempo.
- Con una sola autoridad no hay discusiones sobre quién tiene razón: lo que dice el anfitrión es la verdad. También evita trampas simples de un invitado.
- No hace falta pagar ni mantener un servidor propio: el anfitrión es un jugador más.

### Qué se envía y qué se sincroniza

| Dato | Dirección | Cómo |
|---|---|---|
| Comandos del jugador (`PlayerCommand`: borde, puntería, botones mantenidos y **contadores de pulsaciones**) | Invitado → anfitrión | `ServerRpc` no confiable a 50 Hz en Historia. Las pulsaciones viajan como contadores para que un paquete perdido no borre un pedo. Si no llega nada en 0,5 s, el anfitrión suelta los botones mantenidos |
| Posición y rotación de la balsa | Anfitrión → invitados | `NetworkTransform` con **interpolación**, deltas de hasta 50 Hz con umbral de 2 cm y 0,5°; el Rigidbody del invitado queda cinemático |
| Cámaras de aire, escudo, hundimiento | Anfitrión → invitados | 1 byte fiable al cambiar |
| Avatares: asiento, puntería, estado, gas, medidor de equipo | Anfitrión → invitados | Solo los cupos que cambiaron, hasta 50 Hz; el invitado suaviza ángulo y puntería en 50 ms |
| Pedos, toses, habilidades y Súper Pedo (animación, nube y sonido) | Anfitrión → invitados | RPC fiables. El Súper Pedo se anuncia con **350 ms de adelanto** con el reloj de red para que la cámara lenta y el sonido coincidan en todas las ventanas |
| Peligros y power-ups precolocados (compuertas, fuentes, rocas, cocodrilos) | Anfitrión → invitados | Estado visual a 10 Hz |
| Checkpoint actual, cronómetro, resultados, puntaje y serie de Equipos | Anfitrión → invitados | Mensajes de estado a 10 Hz y foto final de resultados |

La **sincronía** (sync) se calcula en el anfitrión con la hora de recepción menos la mitad del retardo de ida y vuelta del invitado, para no castigar a quien está lejos.

### Latencia medida y aceptada

| Prueba | Condición | Resultado |
|---|---|---|
| Historia W1-1 por Lobby y Relay (`OnlineStoryWindowsTests`) | 75 ms por trayecto y 2 % de pérdida simulados, 60 s | Retraso de presentación **290 ms**, error medio 0,078 m, **0 correcciones mayores de 0,5 m** (la mayor, 0,411 m) |
| Banco de la balsa, configuración rápida usada en Historia | 75 ms, 2 % de pérdida | 225 ms de retraso (antes 304 ms) |
| Súper Pedo con el reloj del anfitrión | 150 ms simulados | 12 lanzamientos coincidentes, desfase máximo 208 ms |
| Sesión larga (QA-11 y QA-12) | 600 s en W1-1 y W2-1, 75 ms y 2 % | Relevo y reconexión correctos, memoria estable, 0 errores |

**Qué se aceptó:** jugar a 75 ms por trayecto sin saltos de la balsa (0 correcciones grandes). **Qué no se cumplió:** la meta provisional de menos de 150 ms de retraso de presentación (se midieron 290 ms) y la confirmación visual sostenida en dos ventanas; por eso M8-02 figura como PARCIAL en el backlog.

### Desconexiones

- **Si un invitado se cae o sale**, un **bot toma su animal** en el mismo asiento, con su gas y su recarga, y la partida sigue sin reiniciar el reloj.
- **Si vuelve a unirse con el mismo código y el mismo perfil** mientras dura el nivel (o la pista de Equipos), recupera **su animal, su cupo y su cámara**. El cliente guarda un identificador por sala y perfil que el anfitrión asocia al cupo reservado. A mitad de nivel, el código solo sirve para eso: recuperar un cupo reservado.
- **Si el anfitrión sale**, la sala se cierra: los invitados vuelven al menú con el aviso localizado "conexión perdida con el anfitrión". No hay migración de anfitrión.

### Otras reglas online

- **Solo el anfitrión guarda** progreso, estrellas, récords, mangos y premios de Historia. Los invitados ven el mismo resultado pero no lo guardan.
- La sesión usa la **dificultad del anfitrión**. Los reinicios desde la pausa están desactivados y la pausa no detiene el juego (solo abre el menú en esa ventana). Las viñetas de historia se omiten.
- **Límite:** 4 jugadores por sala (el anfitrión y 3 conexiones de Relay). **Carrera por Equipos online es 2 vs 2** con la misma sala; cada ventana ve solo la cámara de su balsa, sin pantalla dividida.
- **Qué se necesita:** Internet en todas las computadoras (para Authentication, Lobby y Relay de Unity), el **mismo build** en todas (el protocolo de sala es la versión 5; versiones distintas no se entienden) y que el proyecto siga vinculado a Unity Gaming Services. No hace falta abrir puertos.

### Diagrama

```mermaid
flowchart LR
    subgraph UGS["Unity Gaming Services (nube)"]
        Auth["Authentication<br/>anónima"]
        Lobby["Lobby<br/>sala de 4 cupos<br/>código de 6 caracteres"]
        Relay["Relay<br/>DTLS"]
    end
    Host["ANFITRIÓN<br/>simula la física<br/>balsa, peligros, checkpoints,<br/>puntaje, guardado"]
    G1["Invitado 1<br/>envía comandos<br/>dibuja con interpolación"]
    G2["Invitado 2"]
    G3["Invitado 3"]
    Host -- "crea sala y asignación" --> Lobby
    G1 -- "se une con el código" --> Lobby
    Host <-- "estado 10-50 Hz" --> Relay
    Relay <-- "comandos 50 Hz" --> G1
    Relay <--> G2
    Relay <--> G3
    Host -. "inicia sesión" .-> Auth
    G1 -. "inicia sesión" .-> Auth
```

En texto: todos inician sesión anónima; el anfitrión crea una sala en Lobby y una asignación en Relay; los invitados buscan la sala por código, leen el código de Relay y se conectan al anfitrión **a través de Relay**. Los invitados mandan comandos; el anfitrión simula y devuelve el estado.

---

## 7. Arquitectura del proyecto

Todo el código propio está en `Assets/_Project/` con el namespace `GasSafari.<Carpeta>`. Es Unity 2022.3 con URP, Input System nuevo, Cinemachine 2.x y NGO 1.x.

- **Scripts (`Scripts/`, unos 470 archivos C#).** `Core` (servicios, sesión, eventos, idioma), `Input` (comandos de jugador y unión local), `Raft` (flotación, cámaras, pedos, estabilidad), `Characters` y `Abilities` (animales, pasivas, habilidades y sinergias), `Team` (sync, medidor, Súper Pedo, pings), `Hazards` y `PowerUps` (59 y 17 archivos), `Level` (gestor del nivel, checkpoints, corriente del cauce, tutorial), `Modes` (los 8 modos y los 8 minijuegos), `Bots`, `Progression` y `Save`, `UI` (menús y HUD), `Audio`, `VFX`, `Online` (red), `QA` (herramientas de medición) y `Editor` (constructores de niveles y menús de setup).
- **Entrada y bots.** La lógica de un animal nunca lee el teclado: recibe un `PlayerCommand` por cuadro de una fuente que implementa `IPlayerCommandSource`. Hay tres fuentes: humana, bot y remota (red). Por eso un bot puede reemplazar a un jugador desconectado sin tocar nada más.
- **Patrón de niveles.** Cada nivel es una escena `Scenes/Juego/Niveles/N<índice>_<ID>_<Nombre>.unity` armada por código desde una plantilla con constructores de editor (menús `Gas Safari/Setup/...`): un `LevelManager` con estados (cuenta, carrera, reaparición, resultados), un `FlowSpline` que define el cauce y la corriente, checkpoints, puertas de salida y meta, peligros y marcas `BotHint` para los bots. Los modos (`ModeDirector`) se enganchan al nivel sin copiarlo: Espejo, Caos y Contrarreloj reutilizan las mismas 31 escenas.
- **Datos.** Los valores de balance viven en ScriptableObjects de `Data/` (balance de la balsa, 3 dificultades, 5 personajes, 31 niveles, 6 mundos, peligros, power-ups, 8 modificadores, 26 logros, 31 cosméticos, 8 minijuegos, tramos de Infinito). Los documentos `docs/02` a `docs/06` son la fuente de esos valores.
- **UI.** UGUI con TextMeshPro, armada por código (`UiFactory`) en la escena `01_Titulo` como una pila de pantallas (`MenuApp`). Textos en español e inglés desde `Tools/Export/Localization/strings.csv` (866 claves) importados a `Resources/Strings.asset`.
- **Audio.** `AudioDirector` con pools y límite de voces, `MusicDirector` con música por mundo y capa de intensidad, mezclador `GasSafariMixer` con snapshots Normal, Pausa y Cámara lenta. Pedos sintetizados por script, efectos y música CC0, voces de animales hechas con la voz de Windows.
- **Red.** Ver la sección 6.
- **Pruebas.** 243 pruebas EditMode y unas 520 PlayMode (`Tests/`), con NUnit y Unity Test Framework: física de la balsa, pedos, sync, habilidades, peligros por mundo, bots que terminan niveles, menús, guardado, modos, minijuegos con 4 bots y pruebas online entre el editor y un build de Windows.
- **Herramientas de build y QA.** `BuildModeSmokeTest` arranca un build con `-gassafari-mode <modo>` y sale con código 0 si el modo empieza y termina sin errores; `PerformanceSweep` mide FPS con `-perf`; `CollisionAudit` revisa colisiones; el modelo 3D y el audio se generan con scripts de `Tools/Blender` y `Tools/Audio`.

---

## 8. Cómo probar el juego en 20 minutos

Usa `Builds/GasSafari_Final.zip` (descomprímelo en una carpeta sin acentos) o `Builds/GasSafari_final/GasSafari.exe`.

| Minuto | Qué hacer | Qué deberías ver |
|---|---|---|
| 0-2 | Abre `GasSafari.exe`. Pulsa cualquier botón en el título. | Aviso "¿Primera vez? Mira Cómo jugar". Abre **Cómo jugar** y vuelve. |
| 2-5 | Jugar → Historia → Local. Pulsa **Espacio** para unirte, elige con las flechas, **Enter** para confirmar y **Jugar solo**. | Tres bots ocupan los asientos libres. Viñeta de introducción (sáltala) y mapa de mundos. |
| 5-10 | Entra a **W1-1 Fuentes del Zoo**. Espacio = pedo, mantener = ráfaga, A/D = borde, Q/E = apuntar, F = habilidad, R = Súper Pedo cuando el medidor esté lleno. | Syncs con los bots ("¡SYNC x2!"), barra de progreso, checkpoints, la fuente que lanza la balsa y, en la meta, "¡Nivel superado!" y resultados con estrellas y premios. |
| 10-12 | Menú principal → Jugar → **Fiesta** → Local → Jugar solo → **Balsa-Gol** o **Tiro al Coco**. | Minijuego con bots, puntaje y resultados. (Si la Fiesta está bloqueada, usa un guardado avanzado.) |
| 12-13 | Opciones → Juego → idioma **English** y vuelve a Español. Mira **Créditos**. | Todo cambia de idioma al instante; créditos con la autoría de Nicole, licencias y aviso legal. |
| 13-20 | **Prueba online en la misma PC con dos ventanas** (abajo). | Sala con código, mismo nivel en ambas ventanas, pedos del invitado que mueven la balsa del anfitrión. |

### Dos ventanas en la misma computadora

Desde PowerShell, en la carpeta del juego. Cada ventana necesita un perfil distinto para que Unity Services las trate como jugadores diferentes:

```powershell
Start-Process -FilePath .\GasSafari.exe -ArgumentList '-gasSafariProfile anfitrion -screen-fullscreen 0 -screen-width 960 -screen-height 540'
```

```powershell
Start-Process -FilePath .\GasSafari.exe -ArgumentList '-gasSafariProfile invitado -screen-fullscreen 0 -screen-width 960 -screen-height 540'
```

1. En la primera: Jugar → Historia → **Crear sala online** → Crear sala online → **Copiar código**.
2. En la segunda: Jugar → Historia → **Unirse con código**, pega el código (Ctrl+V) y Unirse.
3. Elige animales distintos (por ejemplo, Alex y Marty). En el anfitrión, W1-1 → **Iniciar partida**.
4. Con el foco en la ventana del invitado, pulsa Espacio: la balsa se mueve en las dos.
5. **Reconexión:** en el invitado, Esc → Salir al mapa → Sí. Un bot toma a Marty. Vuelve a **Unirse con código** con el mismo código: recuperas a Marty.
6. **Caída del anfitrión:** en el anfitrión, Esc → Salir al mapa → Sí. El invitado vuelve al menú con el aviso de conexión perdida.

Nota: las dos ventanas comparten el mismo `save.json` porque es el mismo usuario de Windows. Solo el anfitrión guarda Historia, así que no se pisan los resultados, pero las opciones sí son compartidas.

### Con otra computadora

1. Copia el **mismo** zip a la otra PC (versiones distintas no se conectan) y descomprímelo.
2. Las dos necesitan Internet. No hace falta estar en la misma red ni abrir puertos: Relay hace de puente.
3. Abre `GasSafari.exe` normalmente en cada una (no hace falta `-gasSafariProfile`: son usuarios distintos).
4. Repite los pasos 1-6 de arriba. Para Equipos: en la sala, el anfitrión cambia el modo a **Carrera por Equipos**, "Sortear pistas" e inicia; cada uno ve solo la cámara de su balsa.

Si algo falla, anota qué ventana, el mensaje en pantalla y el paso. Las pruebas detalladas están en [docs/13](13-prueba-online.md) y la lista completa de comprobación en [docs/16](16-checklist-playtest.md).

---

## 9. Limitaciones conocidas y decisiones provisionales

**No terminado o parcial**

- **Playtest con personas (M9-04) y ajustes de balance (M9-05): no hechos.** Los tiempos de Oro y Plata salen de bots (media de 4 bots x 1,25). Muchos valores están marcados "decisión provisional, pendiente de playtest" en los docs.
- **M8-02 PARCIAL:** la balsa online no muestra saltos en la medición, pero el retraso de presentación (290 ms a 75 ms simulados) supera la meta provisional de 150 ms y falta la observación visual continua en dos ventanas.
- **M9-09 PARCIAL:** en la voltereta y en la habilidad de Gloria, Alex y Gloria se superponen visualmente cuando están en asientos contiguos.
- **M10-06:** no hay trailer.
- **Hardware mínimo** (GTX 1050 Ti / RX 560) **no validado**: se midió en una portátil con GTX 1650 (218-229 FPS medios en la pasada final).

**Decisiones provisionales importantes**

- **Online es 2 vs 2 en Equipos**, no 4 vs 4 como pedía el diseño original, y solo Historia y Equipos tienen online. Sin migración de anfitrión: si el anfitrión sale, termina la partida.
- Online: los reinicios desde la pausa están desactivados, las viñetas se omiten y la dificultad es la del anfitrión. Los objetos creados en tiempo de juego (cocos que caen, rocas sueltas) no se replican como objetos de red; se sincronizan los objetos precolocados y el estado de la balsa.
- **Espejo** invierte la imagen y la entrada, no la geometría: las letras pintadas y los animales se ven espejados.
- **Infinito y Diario** usan tramos planos (sin rampas, cascadas ni abismos) para que encajen en cualquier orden.
- Las reglas de los 3 minijuegos nuevos (Balsa Chocona, Relevo de Pedos, Tiro al Coco) y los valores de la Fiesta son provisionales.

**Riesgos de entrega**

- Las **voces de los animales** usan las voces del sistema de Windows (Microsoft David y Zira) modificadas. Se aceptaron para esta entrega no comercial, pero no se confirmaron sus condiciones de redistribución.
- El juego usa personajes y nombres de *Madagascar*: es un proyecto **no comercial**; no se usaron modelos, audio ni frases de las películas.
- El online depende de los servicios de Unity: sin Internet o sin el proyecto vinculado a Unity Gaming Services, solo funciona el juego local.
- El guardado queda bajo `DefaultCompany\GasSafari` porque no se cambió el nombre de compañía en Unity.
- La prueba automática `NetworkRaftTests` con UDP directo puede fallar en Windows por un error de socket en loopback; el juego real usa Relay y su reconexión está probada aparte.

---

## 10. Preguntas que podrían hacerte en la defensa

1. **¿Por qué el anfitrión tiene la autoridad y no cada cliente?**
   Porque hay una sola balsa física compartida. Si cada computadora la simulara, la física (no determinista entre máquinas) se separaría y habría que corregir a la fuerza. Con una sola autoridad, el estado es uno, no hay conflictos y no necesitamos servidor propio.

2. **¿Por qué Relay y no conexión directa por IP?**
   Para que funcione desde cualquier red doméstica sin abrir puertos ni conocer la IP, con tráfico cifrado (DTLS). Lobby da un código corto de 6 caracteres fácil de compartir y guarda el código de Relay.

3. **¿Cómo manejan la latencia?**
   El invitado no espera al anfitrión para enviar: manda sus comandos a 50 Hz y ve la balsa interpolada. Las pulsaciones van como contadores para que un paquete perdido no borre un pedo. La sincronía se calcula restando medio retardo del invitado, y el Súper Pedo se anuncia 350 ms antes con el reloj de red para que todos lo vean a la vez.

4. **¿Cuánta latencia aguanta?**
   Se midió con 75 ms por trayecto y 2 % de pérdida simulados: 0 correcciones de más de 0,5 m en 60 s de W1-1 y una sesión de 10 minutos sin errores. El retraso de presentación fue de 290 ms, por encima de la meta provisional de 150 ms; es lo que queda pendiente.

5. **¿Cómo funciona el relevo por bot?**
   La lógica del animal solo recibe un `PlayerCommand` de una fuente intercambiable. Al desconectarse un invitado, el anfitrión cambia la fuente remota por la de un bot en el mismo asiento, con el mismo gas. El cupo queda reservado con un identificador por sala y perfil; si vuelve con el mismo código, se le devuelve la fuente remota.

6. **¿Qué se sincroniza y con qué frecuencia?**
   Comandos a 50 Hz (no confiable); pose de la balsa con deltas de hasta 50 Hz; asientos, gas y estado de avatares hasta 50 Hz; cámaras de aire al cambiar (fiable); efectos de pedos y habilidades por RPC fiable; peligros, checkpoints y puntaje a 10 Hz.

7. **¿Qué pasa si se va el anfitrión?**
   Termina la sesión para todos y vuelven al menú con un aviso. No implementamos migración de anfitrión porque toda la simulación vive en él; queda como mejora futura.

8. **¿Cómo lo probaron?**
   243 pruebas EditMode y unas 520 PlayMode: física, sync, habilidades, peligros por mundo, bots que terminan los niveles, menús, guardado, modos y minijuegos con 4 bots. Para online, pruebas automáticas que lanzan un build de Windows como invitado y el editor como anfitrión por Lobby y Relay, con latencia y pérdida simuladas. Además, un smoke test del build final que inicia y termina cada modo.

9. **¿Cómo se generan los bots y cómo navegan?**
   Cada 0,1 s miran un punto del cauce 2 s adelante, buscan peligros con un SphereCast de 8 m y eligen asiento y pedo para corregir el rumbo. Las marcas `BotHint` les dicen dónde hay rampas, abismos o remolinos para usar habilidades. Se suman a los syncs de los humanos con una probabilidad según la dificultad.

10. **¿Qué medirían en rendimiento y qué midieron?**
    FPS medio y p95, tiempo de CPU y GPU por cuadro, espera de presentación, memoria y asignaciones por cuadro, con un protocolo fijo (1080p, calidad Ultra, VSync apagado, 30 s por escena, equipo con corriente). En la pasada final, todas las escenas medidas dieron 218-229 FPS medios; el presupuesto era 60. Falta validar el hardware mínimo.

11. **¿Por qué la física corre en `FixedUpdate` y cómo hacen la cámara lenta?**
    La física necesita pasos fijos (0,02 s) para ser estable. Solo `TimeController` cambia `Time.timeScale` y ajusta `fixedDeltaTime` en proporción, así la cámara lenta no rompe la simulación.

12. **¿Cómo evitaron que la balsa se diera vuelta con 4 pedos sincronizados?**
    Lo medimos: empujar a la altura del asiento daba un torque que volcaba la balsa por la proa. Los pedos empujan ahora a la altura del centro de masa (giran la balsa sin hacerla cabecear), hay un enderezado suave sobre 25° y un tope de 12 m/s en el agua.

13. **¿Cómo se guarda el progreso sin corromperlo?**
    JSON escrito primero a un archivo temporal, luego reemplazo atómico y copia `.bak`. Si el archivo principal falla al leer, se carga el respaldo. En online solo guarda el anfitrión.

14. **¿Por qué el modo Espejo no invierte el nivel?**
    Las escenas usan static batching (unas 800 piezas combinadas): escalar a -1 movería los colisionadores pero no lo que se ve, y duplicar 31 escenas sumaba unos 100 MB. Invertimos la imagen de la cámara y la entrada, y todo lo demás (bots, física, peligros) funciona igual en los 31 niveles.

15. **¿Qué quedó pendiente y por qué?**
    El playtest con personas y el balance que depende de él, la confirmación visual online de la balsa, el solape de mallas entre Alex y Gloria y el trailer. Se priorizó tener los 31 niveles, los 8 modos, el online y las pruebas automáticas funcionando para la entrega.
