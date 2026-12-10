# 07 · Interfaz y experiencia

Tecnología: UGUI + TextMeshPro. Canvas Scaler: Scale With Screen Size 1920x1080, match 0.5. Navegación completa con mando (`InputSystemUIInputModule`). Idioma: español e inglés (tabla `Resources/Strings.asset`, de `Tools/Export/Localization/strings.csv`). Una fuente de títulos redondeada y gruesa + una fuente de texto legible (ambas con licencia OFL).

## 1. Flujo de pantallas

```
Boot ─▶ Splash (logo, 2 s, saltable) ─▶ Pantalla de título ("Pulsa cualquier botón")
   ─▶ Menú principal
        ├─ Jugar ─▶ Elegir modo ─▶ Local / Crear sala online / Unirse con código
        │            ─▶ Selección de personajes (lobby) ─▶ Mapa de mundos (Historia)
        │                                                ─▶ Ficha del nivel ─▶ Carga ─▶ Nivel
        │                                                                     ─▶ Resultados ─▶ siguiente / repetir / mapa
        ├─ Cómo jugar
        ├─ Tienda (cosméticos)
        ├─ Logros y estadísticas
        ├─ Galería de extras
        ├─ Opciones
        ├─ Créditos
        └─ Salir
```

## 2. Pantallas

| Pantalla | Contenido |
|---|---|
| Título | Logo, balsa flotando con los 5 animales en idle, "Pulsa cualquier botón" |
| Menú principal | Botones verticales grandes; fondo: la balsa en la piscina del zoológico |
| Elegir modo | Tarjetas de los 8 modos; los bloqueados muestran el requisito |
| Selección de personajes | Cuatro pasos visibles y tarjetas numeradas con el color de J1–J4. Espacio o A/Cruz une a un jugador. Su tarjeta muestra el animal y «Eligiendo…» o «Listo». Los bots muestran «BOT» y su animal. Se conservan el carrusel, los cosméticos y la dificultad. |
| Cómo jugar | Guía corta desde el menú principal y la pausa, con objetivo, tabla de controles, barra de progreso, Súper Pedo y cómo jugar solo, local o en línea. Complementa la práctica del tutorial T-0. |
| Sala online | Código de 6 letras grande, lista de jugadores, ping, botón de copiar código |
| Mapa de mundos | Mapa ilustrado con los 6 mundos como islas; niveles como puntos en el río; estrellas y mangos por nivel; candados con requisito |
| Ficha del nivel | Nombre, mecánica nueva en una frase, tiempos oro/plata, mejor tiempo, mangos 0/3, botón Contrarreloj si está desbloqueado, botón Modificadores |
| Carga | Consejo aleatorio + animación de la balsa |
| Resultados | Tiempo, estrellas animadas, mangos, frijolitos ganados, 3 premios, repetición "¿Quién fue?", botones Siguiente / Repetir / Mapa |
| Tienda | Pestañas Sombreros / Gas / Balsas / Celebraciones; vista previa 3D giratoria; saldo de frijolitos |
| Logros | Rejilla de 26 con progreso (el 26, secreto, sale como "???" hasta desbloquearlo); pestaña de estadísticas |
| Galería de extras | Sombreros, balsas, celebraciones, viñetas, logros y música desbloqueados. Reutiliza las vistas previas de la tienda. |
| Opciones | Ver sección 5 |
| Créditos | Equipo, herramientas, assets y licencias (desde `CREDITS.md`) |

## 3. HUD en el nivel

| Zona | Elemento |
|---|---|
| Arriba al centro | Cronómetro + medidor de equipo (barra que brilla al llegar a 100 con "¡SÚPER PEDO LISTO!") |
| Arriba a la izquierda | 4 iconos de cámaras de aire (verde sana, gris reventada, escudo azul si hay coco) |
| Arriba a la derecha | Mangos dorados del nivel 0/3 y checkpoint actual |
| Debajo del checkpoint actual | Barra de distancia sobre el cauce, con una balsa, marcas de los checkpoints activos y bandera de meta. En Carrera por Equipos va debajo del panel de cada equipo local o del equipo propio online, con porcentaje. La ubicación y el tamaño son una decisión provisional, pendiente de playtest. |
| Esquinas inferiores (una por jugador) | Retrato del personaje con el color del jugador, barra de gas, icono de habilidad con recarga radial, uso de Botiquín (Melman) |
| Abajo al centro | Leyenda de movimiento, empuje, Súper Pedo y pausa durante los primeros 6 s de la carrera. La segunda línea muestra el botón y el nombre de la habilidad de cada humano local, con aviso de recarga. |
| Sobre cada animal | Anillo de gas del color del jugador, pings |
| Centro (eventos) | "¡SYNC x2!", "¡SYNC x4!", cuenta 3-2-1 "¡YA!", nombre de sinergia, "CHECKPOINT" |
| Bordes de pantalla | Flechas de aviso de peligro fuera de cámara; flecha de corriente en zonas confusas |

Animaciones: los textos de evento entran con escala 0 → 1.2 → 1 en 0.25 s y salen con fade en 0.4 s. Nunca tapar el centro de la balsa más de 1 s.

## 4. Pausa
Continuar · Reiniciar desde checkpoint (votación en multijugador) · Reiniciar nivel · Opciones · Controles · Cómo jugar · Salir al mapa. En online la pausa no detiene el juego: abre el menú solo para ese jugador.

**Cómo jugar** muestra los controles durante la partida. En teclado, WASD y las flechas se pueden combinar. A/D e izquierda/derecha cambian de asiento, WASD y las cuatro flechas permiten nadar, Q/E apuntan, Espacio empuja, R pide Súper Pedo, F usa la habilidad, Esc abre la pausa y Enter confirma. Con mando, el stick izquierdo mueve al animal, el derecho apunta, RT/R2 empuja y Y/Triángulo activa la habilidad. En la selección se admite un jugador por teclado, además de los mandos emparejados.

En partidas locales, **Modo foto** conserva la pausa, oculta el HUD y guarda un PNG en `Application.persistentDataPath/Photos`. Retroceso o B/Círculo devuelve al menú de pausa y restaura la cámara y el HUD. La cámara se mueve con WASD o el stick izquierdo, gira con flechas o el stick derecho y sube y baja con Q/E o LT/RT. F o Y/Triángulo cambia el filtro y Enter o X/Cuadrado toma la foto.

Radio de 24 m desde la posición inicial, velocidad de 8 m/s, giro de 95°/s, inclinación máxima de 85° y filtros original, cálido y blanco y negro como decisión provisional, pendiente de playtest.

## 5. Opciones

| Pestaña | Ajustes |
|---|---|
| Audio | Volumen general, música, efectos, voces, interfaz |
| Video | Resolución, pantalla completa/ventana, VSync, calidad (Baja/Media/Alta), límite de FPS (30/60/120/sin límite) |
| Controles | Remapeo por dispositivo (Input System rebinding), vibración on/off, intensidad de vibración de 0 a 100 %, sensibilidad de puntería, invertir puntería |
| Accesibilidad | Sacudida de cámara on/off, cámara lenta on/off, reducir destellos, paleta para daltonismo (colores de jugador alternativos), tamaño de textos (100/125/150 %), alto contraste en pings, mantener vs pulsar para "Aguantar" y "Agarrarse" |
| Juego | Dificultad por defecto, mostrar consejos, idioma (español o inglés; guarda en el save y cambia al instante) |

Paleta de jugadores para daltonismo: J1 `#E69F00`, J2 `#56B4E9`, J3 `#F0E442`, J4 `#CC79A7` y además una forma distinta por jugador (círculo, triángulo, cuadrado, rombo).

La vibración solo llega a los mandos vinculados al jugador que lanzó la ráfaga o a la tripulación que recibe el impacto o activa el Súper Pedo. El interruptor de vibración y el nivel de intensidad se guardan por separado. La vibración se corta al apagarla, pausar la partida local o perder el foco. Se ensaya con un umbral de impacto de 2 m/s, pulsos de 0,12 a 0,28 s en impactos, 0,16 s en ráfagas y 0,42 s en el Súper Pedo. Intensidad inicial de 100 %, duraciones y fuerza de pulsos como decisión provisional, pendiente de playtest.

Apagar la sacudida de cámara desactiva el rebote de selección y la animación de escala de las estrellas. Reducir destellos apaga el destello del Súper Pedo y el halo de las estrellas. El resaltado de selección y las estrellas conseguidas siguen visibles.

## 6. Iconos de botones
Se muestran según el último dispositivo usado por cada jugador: Xbox, PlayStation o teclado. Sprites en `Art/UI/InputIcons/{Xbox,PlayStation,Keyboard}` (pack CC0 "Input Prompts" de Kenney, registrado en `CREDITS.md`); `Resources/InputIconSet.asset` los reúne (menú `Gas Safari/Setup/Importar iconos de botones (Kenney)`) y `InputGlyphs.Icons` elige los de cada acción. El cartel del tutorial los muestra en lugar del texto.

## 7. Textos clave (español)

| Clave | Texto |
|---|---|
| ui.press_any | Pulsa cualquier botón |
| ui.join | Pulsa A para unirte |
| select.join.prompt | Pulsa {0} para unirte, según los dispositivos disponibles |
| select.status.choose | Elige tu animal y confirma |
| select.status.ready | Listo. Añade bots o pulsa Empezar |
| ui.ready | ¡Listo! |
| hud.sync2 / sync3 / sync4 | ¡SYNC x2! / ¡SYNC x3! / ¡SYNC x4! |
| hud.superfart_ready | ¡SÚPER PEDO LISTO! |
| hud.go | ¡YA! |
| hud.checkpoint | CHECKPOINT |
| hud.level_cleared | ¡Nivel superado! |
| hud.no_gas | Sin gas |
| hud.abyss | ¡Abismo adelante! (30 m antes de cada abismo, con borde rojo de pantalla) |
| ping.now / wait / left / right | ¡Ahora! / Espera / Gira a la izquierda / Gira a la derecha |
| results.who | ¿Quién fue? |
| assist.offer | ¿Necesitan una Ayuda Real? |
| story.skip | Pulsa cualquier botón para saltar (ayuda de las viñetas de historia; los pies de cada imagen son story.<momento>.<n>) |

Consejos de carga (rotativos): "Empujar juntos vale más que empujar fuerte." · "Un toque corrige; una ráfaga acelera." · "Agárrate cuando tiemble la orilla." · "Gloria a bordo, viento a raya." · "Si no hay micrófono, usa los pings." · "El Cuello Gancho de Melman también rescata." · "Los frijoles recargan todo tu gas."

En la selección local, todos los humanos deben confirmar su animal antes de habilitar **Empezar** y **Jugar solo**. El anfitrión puede empezar con Start/Options o usar Enter en el botón elegido. **Jugar solo** completa los espacios libres con bots en la dificultad seleccionada y sigue al destino del modo. Mostrar durante un instante la tripulación completa al iniciar es una decisión provisional, pendiente de playtest.

En la primera entrada al menú principal aparece el aviso «¿Primera vez? Mira Cómo jugar en el menú». El guardado registra que ya se mostró.

## 8. Tutorial (T-0)

En Historia, después de la leyenda inicial, W1-1 recuerda el movimiento y la habilidad, W1-2 recuerda el empuje y Súper Pedo y W1-3 recuerda los mangos y checkpoints. Estos carteles se muestran una vez por guardado. Con las ayudas activadas, también rotan recordatorios durante la carrera, de 10 s cada 30 s de juego activo. En teclado, ↑/W impulsa la balsa hacia adelante y ↓/S hacia atrás usando el gas del animal sentado. ←/→ y A/D cambian de asiento, y Q/E orientan el empuje. Los carteles y la leyenda usan claves es/en.

- Cada lección es un `TutorialStep` (ScriptableObject): título, texto corto, acción de entrada cuyo icono se muestra según el dispositivo de cada jugador (§6) y condición para cumplirla (docs/04 T-0).
- `TutorialDirector` muestra el cartel grande de la lección actual (título + texto + un icono por jugador) al entrar en su zona; una barrera de burbujas cierra el paso hasta cumplir la condición. Al cumplirse: la barrera revienta, suena `checkpoint`, el cartel sale y empieza la siguiente lección.
- En multijugador la condición la cumple cualquier jugador, salvo la de sincronía (lección 5).
- PV-83 · Tutorial guiado: un paso = un objetivo. La tarjeta va arriba (1180×226 px, ancla superior) y deja libres la balsa, los retratos y el aviso «¡SYNC x2!». Muestra «Paso N de 11», el título como orden corta, la tecla real de cada dispositivo (en teclado «W / ↑» como tecla dibujada) y una ayuda: en la lección de sincronía, «Si todos empujan casi a la vez, la balsa avanza el doble.»; con bots, «Los bots te ayudan: empujan contigo cuando tú empujas.»; con varios humanos, «Cada jugador empuja con su tecla o botón.». Encima, el cartel fijo «Meta: llega al final de la pista».
- Al cumplir un paso: tarjeta verde con «¡Bien hecho!» y el sonido `checkpoint` durante 0,9 s; después entra el paso siguiente. Tras 4 s sin ninguna entrada de los humanos, la tarjeta parpadea en dorado y las teclas rebotan. El paso 1 se cumple con un toque o con la ráfaga de ↑/W. Tras la última lección sale «Paso 11 de 11 · Llega a la meta» durante 8 s.

## 9. Avisos de equipo, sala online y cartel de inicio (PV-83)

- Al empezar una carrera, tras la leyenda de 6 s: con dos o más humanos locales, «Cada jugador empuja con su tecla o botón. ¡Coordínense para el SYNC!» (6 s); online (anfitrión con invitados o invitado), «Carrera online: empujas con {1} y te mueves con {0}. ¡Coordínense para el SYNC!» con tus teclas reales. Respeta el interruptor de ayudas y no gasta los carteles de W1-1 a W1-3.
- Sala online, línea de ayuda bajo el panel según el rol: sin sala, «Crea una sala y comparte el código, o escribe el código que te dio el anfitrión.» (o solo la segunda parte al entrar por Unirse); anfitrión, «1. Comparte este código con tus amigos  2. Espera a que se unan (X/4)  3. Si faltan, juegan bots  4. Pulsa Iniciar partida»; invitado, «Esperando al anfitrión… (X/4 jugadores) Elige tu personaje: el anfitrión elige el nivel y pulsa Iniciar partida.». X cuenta personas, no bots. El estado («Conectándote...», ping) sigue en su línea propia.
- Cartel de inicio de nivel: nombre del nivel y su mecánica en una línea (`level.*.name` / `.mechanic`), entra desde arriba en 0,35 s, dura 2,8 s y se desvanece. Queda entre la barra de progreso y la cuenta atrás. No sale en T-0 ni en Infinito.

## 10. Historia y cocodrilos (PV-85)

- La viñeta inicial se reproduce cada vez que se inicia W1-1 en Historia. El cuadro superior indica «OMITIR · Enter / A / Cruz». La balsa, sus comandos y el cronómetro esperan a la cuenta regresiva. En línea, cada jugador puede omitir por su cuenta. El anfitrión abre la cuenta cuando terminan todos los clientes conectados o pasan 20 s.
- En la primera salida de W1-1 de la sesión, el cartel superior muestra el nivel y el aviso de cocodrilos, pulpo y trabajo en equipo durante 7 s. En las siguientes salidas vuelve el cartel habitual de nivel. La intro no modifica estrellas, récords ni el indicador de viñetas vistas del guardado.
- En W1-1, W1-2 y W1-3 de Historia, la primera marca de checkpoint lleva un icono de cocodrilo. Cuando sale el grupo por primera vez en la sesión, el panel inferior de pistas muestra 7 s «¡Cocodrilos! ¡Tírate un pedo [{0}] para escapar!» con los botones de empuje reales de los jugadores locales. La leyenda inicial del teclado avisa del empuje de W/↑ durante 6 s la primera vez de la sesión.
- La viñeta, los carteles y las pistas tienen claves es/en. El aviso de salida se ubica arriba, al centro, y el del encuentro va en la zona inferior de la leyenda. Los retratos del HUD y el marcador del recorrido conservan su espacio.

## 12. Pantalla de derrota (PV-86)

- Si no queda nadie a bordo ni reaparición pendiente durante 5 s (`DefeatWatch`), aparece el cartel grande «¡Perdiste!» con «Todos cayeron de la balsa y nadie puede volver. ¡Inténtenlo otra vez!» y el botón verde «Volver al menú». A los 6 s vuelve solo; Intro, Espacio, A o Start confirman antes. No salta por un relevo de bots, por una caída con reaparición en curso ni en la Carrera por Equipos.
- En línea decide el anfitrión: el estado viaja en la réplica de la ronda, todos ven el cartel y salen limpios (la desconexión que sigue no muestra error). Textos `defeat.*` en es/en.

## 11. Jefes de Historia: pulpo y dragón (PV-86)

- Barra del jefe: arriba al centro, bajo el cronómetro y el medidor de equipo (760×70 px, a 224 px del borde), con el nombre («Pulpo gigante», «Dragón»), relleno naranja o carmesí, rastro claro del daño, destello al acertar, 4 tramos y una franja fina con el tiempo que le queda antes de rendirse. Aparece al salir el jefe y se desvanece al vencerlo o al rendirse. No tapa la balsa, los retratos ni la barra de recorrido.
- Icono en la barra de recorrido: pulpo o dragón sobre la antepenúltima marca (debajo de la marca si coincide con el cocodrilo).
- Pistas en el panel inferior en cada aparición (v1.1), 7 s, con la tecla real de los jugadores locales: «Recojan mangos y láncenselos [habilidad]. ¡Choca contra él con velocidad! ¡Trabajen juntos!» y «Dispárenle pedos [pedo], sincronícense para más daño y choca contra él con velocidad. ¡Esquiven el fuego!». Cuando aparecen los primeros mangos de munición, 4 s: «¡Mangos de munición! Pasa sobre ellos y lánzalos [habilidad]».
- Recordatorio fijo bajo la barra del jefe durante la pelea (20 pt, dorado con contorno): «Munición N · Lanza mangos [tecla] · Choca con velocidad» o «Pedos [tecla] · SYNC = más daño · Choca con velocidad · Esquiva el fuego». No tapa la balsa.
- Textos de evento: «¡Pulpo derrotado!», «¡Dragón derrotado!», las rendiciones y «¡Mangos en equipo! Daño extra» / «¡Pedos en equipo! Daño extra». Todas las claves (`boss.*`, `gameplay.tip.octopus*`, `gameplay.tip.dragon`) tienen es/en.
- Diseños originales: pulpo de cuerpo ovalado verde azulado oscuro con manchas naranjas, ojos amarillos que brillan con cejas enojadas, ventosas y 8 tentáculos; dragón de escamas negras y carmesí, cuernos curvos, alas de murciélago rasgadas, cola con púas y ojos ámbar estrechos. Mallas procedurales animadas por script (Blender no estaba disponible).

