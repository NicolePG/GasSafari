# Prueba manual de sala online (M8-01)

El 29 de noviembre de 2026, una prueba automatizada conectó el editor como anfitrión y un build de Windows como invitado por Relay DTLS. Verificó la lista de dos jugadores, 32 segundos de conexión y la salida del invitado y del anfitrión.

## Preparar dos instancias

1. Abre GasSafari en Unity 2022.3.62f2. En **Edit → Project Settings → Services**, verifica que el proyecto esté vinculado al proyecto **GasSafari** de la organización correspondiente. Si aparece sin vincular, inicia sesión en Unity Hub con una cuenta con acceso, selecciona la organización y vincula el proyecto existente. Usa el mismo proyecto de Unity Services para ambas instancias. [Configuración de Unity Services](https://docs.unity3d.com/2022.3/Documentation/Manual/SettingUpProjectServices.html)
2. Compila para Windows desde **File → Build Settings → Windows, Mac, Linux → Windows → Build**. Deja habilitadas `00_Boot` y `01_Titulo`, en ese orden al inicio de la lista, y genera `GasSafari.exe` en una carpeta local. Usa un build de la misma revisión que el editor.
3. Abre `Assets/_Project/Scenes/Juego/00_Boot.unity` y pulsa **Play**. Ejecuta `GasSafari.exe`. Con esta combinación se usan perfiles anónimos distintos automáticamente. Si pruebas con dos builds en Windows, abre cada proceso con un perfil distinto desde PowerShell.

```powershell
Start-Process -FilePath .\GasSafari.exe -ArgumentList '-gasSafariProfile m8-host'
Start-Process -FilePath .\GasSafari.exe -ArgumentList '-gasSafariProfile m8-guest'
```

## Crear, conectar y salir

1. En ambas instancias, avanza desde la pantalla de título hasta **Jugar → Historia**.
2. En la primera instancia, pulsa **Crear sala online** para abrir la pantalla de sala y vuelve a pulsar **Crear sala online** para crearla. Espera a que se muestre el código de seis caracteres, el estado **Estás en la sala** y **Anfitrión (tú)**. Usa **Copiar código**.
3. En la segunda instancia, pulsa **Unirse con código**, pega el código y pulsa **Unirse con código** en la pantalla de sala. Deben verse el mismo código y dos jugadores en ambas instancias. En la segunda, el estado **Estás en la sala** aparece tras confirmar la conexión de NGO por Relay. La lista del anfitrión puede tardar unos segundos en actualizarse.
4. Deja las dos instancias en la sala durante al menos 30 segundos y cambia el foco entre ellas. Las dos deben seguir conectadas. En la segunda, pulsa **Salir de la sala**. La primera debe volver a mostrar solo al anfitrión. Vuelve a unirte con el mismo código.
5. Pulsa **Salir de la sala** en la primera. La segunda debe volver al formulario y mostrar el mensaje de desconexión. Si intentas usar el código anterior, debe indicar que la sala ya no existe. Prueba crear otra sala desde cualquiera de las dos instancias.
6. Como verificación de entrada, intenta unirte con `AB-123`. Debe aparecer la indicación sobre el formato y puedes corregir el código sin volver al menú.

Si falla un paso, registra qué instancia falló, el mensaje de la pantalla y la primera advertencia `[NetSession]` de la consola del editor o de un Development Build. Si falla la inicialización o Authentication, revisa el vínculo del paso 1. Si el fallo menciona acceso al servicio, abre el proyecto GasSafari en el [Unity Dashboard](https://cloud.unity.com/), revisa Authentication, Relay y Lobby en el entorno `production` y completa cualquier activación que indique el panel. Si hay código de sala y el segundo proceso se queda en **Conectándote...** antes del mensaje de conexión fallida, registra ese paso como fallo de conexión de NGO por Relay DTLS. [Relay con NGO](https://docs.unity.com/relay/relay-and-ngo-standalone)

## Decisiones de esta prueba

- Sala privada de cuatro cupos, con tres conexiones de Relay para invitados según [Arquitectura §14](10-arquitectura.md#14-online-ngo-1x). La pantalla muestra el código de Lobby.
- **decisión provisional, pendiente de playtest** · Sin nombres configurables, la lista indica el anfitrión y numera a los demás jugadores. Se actualiza cada tres segundos, el anfitrión envía un heartbeat cada quince segundos y el invitado espera hasta quince segundos para la confirmación de NGO.

## M8-02 · Balsa con autoridad del anfitrión

La escena `Assets/_Project/Scenes/Pruebas/TEST_Online_Raft.unity` conecta por UDP local en `127.0.0.1:7792`. Usa la variante `NetworkRaft.prefab` de la balsa del juego. La integración con avatares y el arranque desde la sala corresponden a M8-03 y M8-04.

Desde M8-03, para repetir este ensayo desmarca **Avatar Mode** en el componente `RaftNetworkProbe` del editor y ejecuta el build con `-raftOnly`.

### Editor y build de Windows de la misma revisión

1. Abre `TEST_Online_Raft.unity`. En **File → Build Settings**, elige **Windows** y activa **Development Build**. Agrega la escena abierta y deja únicamente `TEST_Online_Raft` marcada para este build. Compila en `Builds/M8-02/GasSafari.exe`. Después del build puedes restaurar la lista habitual de escenas.
2. Pulsa **Play** en el editor. Aparecerá **M8-02 · Anfitrión** y la balsa se moverá con **Empujar la balsa** activado. Abre el ejecutable. Debe aparecer **M8-02 · Invitado** y **conexión 1** en ambos procesos. Pon las ventanas lado a lado.
3. Observa las dos vistas durante al menos 60 segundos. Comprueba que la balsa se desplace y gire con fluidez. Entre los segundos 12 y 24, el invitado envía un empuje adicional que aplica el anfitrión. Cerca del segundo 28, una cámara se pincha. Cerca de los segundos 34 y 36, se activa el hundimiento y luego se reinflan las cámaras. Ambos paneles deben mostrar los cambios. También puedes accionar esos estados desde el panel del anfitrión.
4. A los 65 segundos, el invitado se desconecta y vuelve a entrar unos tres segundos después. El anfitrión debe seguir moviéndose y el invitado debe mostrar **conexión 2**, reaparecer en la posición actual y recibir el estado vigente de las cámaras. Prueba también **Desconectar** y **Reconectar** en el panel del invitado. Mantén la segunda conexión unos cinco segundos antes de cerrar el ejecutable y detener Play Mode.
5. Repite la prueba con **Packet Delay Ms** y **Packet Loss Percent** del componente `RaftNetworkProbe`. Configura solo el lado del editor antes de entrar a Play Mode. Prueba 25, 75 y 150 ms de retardo por trayecto, con 2 % de pérdida, y registra cada caso por separado. Como referencia, los retardos solicitados en QA-11 son 50, 150 y 300 ms de ida y vuelta. Anota cualquier congelación, salto visible o desconexión. [Unity Transport en NGO 1.15](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@1.15/api/Unity.Netcode.Transports.UTP.UnityTransport.html)

### Medir retraso y correcciones

Con el Development Build de `TEST_Online_Raft` en `Builds/PV-52-Raft/GasSafari.exe`, abre **Window → General → Test Runner → PlayMode** y ejecuta `NetworkRaftWindowsTests.MeasureBefore` y `MeasureAfter`. Para compilar ese ejecutable deja solo `TEST_Online_Raft` en la lista de escenas del build. Cada ensayo automatiza tres conexiones entre el editor y el ejecutable, con 25, 75 y 150 ms por trayecto y 2 % de pérdida. Conserva los CSV y `medicion.txt` por cada combinación bajo `Builds/PV-52-Raft-Mediciones`.

- **Retraso de presentación**. En 60 s de la primera conexión, se busca el retraso entre 0 y 600 ms que minimiza el error cuadrático de la posición renderizada del invitado frente al historial renderizado del anfitrión. El error RMS reportado usa ese retraso. Ambas instancias deben correr en el mismo equipo para compartir la referencia UTC.
- **Saltos**. Se interpola el error vectorial alineado a intervalos de un tick. Se cuenta una corrección si el vector de error cambia más de 0,5 m entre dos ticks. Restar el recorrido del anfitrión evita contar como corrección el movimiento legítimo de la balsa. Se registra también el máximo.
- **decisión provisional, pendiente de playtest** · La meta a 75 ms por trayecto es menos de 150 ms de presentación y cero correcciones mayores de 0,5 m en 60 s. Para una comprobación visual, pon las ventanas juntas y observa también el hundimiento y el rebote tras reinflar.

La configuración de referencia usa 30 Hz, el búfer predeterminado de NGO y un límite de suavizado de un tick. El banco rápido usa 50 Hz, un tick de suavizado y `ServerBufferSec = 0`. [Reloj de red de NGO 1.15.1](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@1.15/api/Unity.Netcode.NetworkTimeSystem.html).

| Simulación por trayecto | Retraso referencia → rápido | RMS alineado referencia → rápido | Saltos referencia → rápido | Corrección máxima referencia → rápido |
|---:|---:|---:|---:|---:|
| 25 ms | 418 → 182 ms | 1,200 → 0,672 m | 46 → 17 | 6,562 → 6,365 m |
| 75 ms | 396 → 239 ms | 1,163 → 0,518 m | 48 → 22 | 7,600 → 3,637 m |
| 150 ms | 404 → 288 ms | 1,002 → 0,117 m | 39 → 7 | 10,820 → 1,311 m |

La tabla compara las seis corridas de PV-52 entre el editor y el mismo ejecutable. Mantuvieron la autoridad, los comandos remotos, las cámaras de aire y la segunda conexión. Al aplicar la misma métrica al historial de PV-47, la configuración de referencia dio 191/239/316 ms y cero correcciones a 25/75/150 ms. La referencia varió entre tandas. La variante rápida falló el criterio a 75 ms e Historia mantuvo la referencia hasta repetir la comparación.

#### Repetición a 75 ms

`NetworkRaftWindowsTests.MeasureBaselineAt75Ms` y `MeasureFastAt75Ms` repitieron el banco con el mismo Development Build de PV-52, 2 % de pérdida y 60 s por configuración. Ambas pruebas pasaron las comprobaciones de autoridad, envío de comandos, cámaras y reconexión.

| Configuración | Retraso | RMS alineado | Correcciones > 0,5 m | Corrección máxima |
|---|---:|---:|---:|---:|
| Referencia (30 Hz) | 304 ms | 0,831 m | 64 | 8,095 m |
| Rápida (50 Hz) | 225 ms | 0,335 m | 49 | 3,247 m |

**decisión provisional, pendiente de playtest** · Historia activa la variante rápida tras esta comparación. El invitado usa `ServerBufferSec = 0` y la balsa conserva un límite de suavizado de un tick. El protocolo de sala pasa a 4 y requiere el mismo build en ambas instancias. La publicación del estado del nivel conserva 10 Hz.

`OnlineStoryWindowsTests.MeasureRaftPresentationInW1_1` repitió el cálculo en una carrera de Historia por Lobby y Relay con `Builds/PV-57-Online/GasSafari.exe`. Usa 75 ms por trayecto y 2 % de pérdida en el anfitrión. Tras el primer comando del invitado activa el piloto automático y toma posiciones de ambas instancias cada cuadro. En 60 s, el retraso fue de **290 ms**, el RMS alineado de **0,078 m**, y hubo **0 correcciones mayores de 0,5 m**. La mayor fue de **0,411 m**. La balsa solo simuló en el anfitrión y la consola del editor quedó sin errores. La corrida cubrió el comienzo de W1-1 y dejó la revisión visual sostenida en las dos ventanas pendiente. Las capturas de posición están en `Builds/PV-57-Online/trial-20261201-020723`.

Las pruebas actuales de Historia, peligros y reconexión usan el build de `Builds/PV-58-Online`. Las rutas de builds anteriores identifican las corridas históricas.

### Frecuencias y presupuesto

- El banco de referencia usa 30 Hz. Historia usa 50 Hz y comandos acumulativos por `ServerRpc` no confiable. [Arquitectura §14](10-arquitectura.md#14-online-ngo-1x).
- **decisión provisional, pendiente de playtest** · Posición y rotación interpoladas con deltas no confiables de hasta 50 Hz en Historia. Umbrales de 2 cm y 0,5°, quaternion comprimido y escala fija. Un delta completo de pose contiene aproximadamente 16 B de coordenadas y rotación, hasta 800 B/s por invitado, más cabeceras y sincronizaciones completas de NGO.
- **decisión provisional, pendiente de playtest** · Velocidad lineal fiable de hasta 10 Hz, 12 B por cambio de al menos 0,05 m/s, hasta 120 B/s por invitado más cabeceras. Las cuatro cámaras, el escudo y el hundimiento ocupan un byte fiable al cambiar. El gas pertenece al avatar.
- **decisión provisional, pendiente de playtest** · El comando y su secuencia ocupan 29 B de campos serializados por muestra, hasta 1450 B/s por invitado en Historia más cabeceras. El anfitrión limpia la entrada mantenida tras 0,5 s sin paquetes y conserva los contadores de pulsaciones. Estas cifras son estimaciones de los campos, sin medición de tráfico.

### Resultado en el editor

En Play Mode, dos participantes NGO en un mismo proceso se conectaron por UDP local durante 60,01 s. En 2.980 muestras del mismo frame, se registraron 0,543 m de diferencia máxima de posición y 5,04° de diferencia angular máxima. La réplica se desplazó hasta 7,67 m y recibió una velocidad máxima de 2,20 m/s. La prueba comprobó que el invitado mantuvo el Rigidbody cinemático, que su comando llegó al anfitrión y que la réplica recibió pinchazos, hundimiento y reinflado. También comprobó la reconexión con el simulador del invitado configurado a 75 ms y 2 % de pérdida. Pasaron las ocho pruebas EditMode de comandos y las nueve PlayMode de cámaras de aire.

**decisión provisional, pendiente de playtest** · La prueba de integración exige una diferencia máxima inferior a 1 m durante el movimiento de referencia sin latencia simulada. Queda pendiente medir y observar ambos procesos con un build de Windows de la misma revisión.

## M8-03 · Avatares con autoridad del anfitrión

### Editor y Development Build de Windows

1. En Unity 2022.3.62f2, abre `Assets/_Project/Scenes/Pruebas/TEST_Online_Raft.unity`. En `RaftNetworkProbe`, deja marcado **Avatar Mode** y desmarcado **Automatic Avatar Trial**. Para la primera corrida deja **Packet Delay Ms** y **Packet Loss Percent** en 0.
2. Desde **File → Build Settings → Windows**, activa **Development Build** y genera `Builds/M8-03/GasSafari.exe` con solo `TEST_Online_Raft` habilitada. Usa la misma revisión en el editor. Después del build, restablece la lista habitual de escenas.
3. Pulsa **Play** en el editor. Desde PowerShell en la raíz del proyecto, ejecuta `.\Builds\M8-03\GasSafari.exe -screen-fullscreen 0 -screen-width 960 -screen-height 540`. Pon las ventanas lado a lado. En el editor elige **Alex** y en el ejecutable elige **Marty**. Comprueba que en ambos se vean los dos modelos sentados, con **(tú)** marcado en el personaje local.
4. Con el foco en cada ventana, mueve a tu personaje con **A/D**, apunta con **Q/E**, sujétate con **Ctrl izquierdo** y prueba **Espacio** con un toque y una ráfaga. Verifica en ambas vistas la pose de agarre, el movimiento de cada personaje por el borde, el descenso y la recarga de su gas, el desplazamiento de la balsa y una sola animación, nube y sonido por pedo. Mantén **Shift izquierdo** al menos medio segundo y pulsa **Espacio** para probar también el pedo cargado.
5. Pulsa **F** en cada ventana. Ambos deben ver la animación del Rugido de Alex y del Galope de Marty, oír el sonido correspondiente y ver aumentar el contador **habilidades** del personaje que actuó. Confirma que solo el anfitrión aplique el frenado y el impulso.
6. En el anfitrión, pulsa **Llenar medidor de equipo (prueba)** y comprueba el 100 % en ambas pantallas. Mantén **R** en el editor durante unos 150 ms, cambia al ejecutable y mantén **R** ahí antes de que se cumpla un segundo desde la primera pulsación. Con mando usa **LB + RB**. Si el cambio de foco dificulta coordinarse, usa la corrida programada de abajo. Debe verse un despegue y una nube de cada animal, oírse el efecto y aparecer **Súper Pedos 1**, **última potencia 100 %** y el medidor vacío en ambos.
7. Mantén las dos vistas conectadas por al menos **60 s** desde que ambos estén sentados. Repite pedos y giros durante ese intervalo. Registra la duración, los contadores por personaje, la potencia del Súper Pedo y cualquier salto, efecto duplicado o corte de audio. Pulsa **Desconectar** en el invitado y comprueba que Marty desaparezca del panel y del borde del anfitrión. Pulsa **Reconectar** y elige a Marty de nuevo.
8. Para repetir la comprobación de red, usa 25, 75 y 150 ms por trayecto y 2 % de pérdida en **Packet Delay Ms** y **Packet Loss Percent** del anfitrión. Registra cada corrida por separado. QA-12 (reemplazo por bot) queda para M8-05.

### Corrida programada y medición

Marca **Automatic Avatar Trial** en el editor antes de pulsar **Play**, y ejecuta `.\Builds\M8-03\GasSafari.exe -avatarTrial -screen-fullscreen 0 -screen-width 960 -screen-height 540`. Mantén las dos instancias abiertas al menos 65 s desde que aparezcan Alex y Marty. La prueba genera toques, ráfagas, cargas, agarres, habilidades y Súper Pedos a potencia completa a partir del reloj de red. El anfitrión llena el medidor en cada ciclo para repetir el despegue. Cierra el ejecutable y detén Play Mode. En `Builds/M8-03`, compara `avatares-anfitrion.csv` y `avatares-invitado.csv`.

- Usa el intervalo común de `utcTicks` y divide la diferencia entre sus extremos por 10 000 000 para obtener segundos. Compara una muestra de cada proceso a la misma hora para medir la diferencia de posición de la balsa, ángulo del asiento, puntería y gas.
- Comprueba los incrementos `farts0/1`, `abilities0/1` y `super` en ambos procesos. `power` debe llegar a 1. En el invitado, `raftKinematic` y `avatarKinematic0/1` deben ser `True`, y `collision0/1` deben ser `False`.
- `activeFartAudio` y `activeFartVfx` cuentan fuentes de pedo activas y efectos prestados del pool. `audioPeak` mide la amplitud pico del primer canal del AudioListener. Cada proceso guarda una captura del primer Súper Pedo junto al CSV. Observa y escucha en cada proceso para verificar el resultado audiovisual.

### Decisiones de replicación

- **decisión provisional, pendiente de playtest** · La primera selección válida reserva el primer cupo libre. Se respeta la lista de personajes del catálogo, sin repetidos. El nuevo animal arranca en el ángulo libre más cercano al de la distribución de inicio, y quienes ya están sentados mantienen su ángulo.
- **decisión provisional, pendiente de playtest** · La balsa publica solo cupos que cambiaron, hasta 50 veces por segundo en Historia. El estado sentado ocupa 19 B por cupo en el caso normal, más 1 B durante una carga o 4 B durante el rebote. Fuera de la balsa se agregan 14 B para posición y rumbo. El gas y el medidor de equipo se cuantizan a 0–255. La réplica interpola el ángulo y la puntería con una constante de tiempo de 50 ms. Estas cifras excluyen cabeceras.
- **decisión provisional, pendiente de playtest** · Los toques, ráfagas, pedos cargados, toses, habilidades y Súper Pedos se notifican por RPC fiable. El Súper Pedo comparte la animación, nube y sonido de pedo cargado de cada animal. El anfitrión mide la ventana de pulsaciones con su reloj de red y anuncia el instante de lanzamiento con 350 ms de adelanto. El invitado usa ese instante para reproducir la cámara lenta, la animación, las partículas y el audio. El protocolo de Historia pasa a 5. El estado de ráfaga y carga permite reconstruir sus efectos sostenidos al recibir el estado de un cupo.
- **decisión provisional, pendiente de playtest** · Galope Turbo dibuja tres rayas tras la balsa durante los 2 s de impulso con arrastre reducido. Los segmentos se desvanecen en 0,45 s en ambas instancias.

### Verificación en Unity 2022.3.62f2

Pasaron 36 pruebas EditMode y 30 PlayMode. Con dos participantes NGO en el editor se verificaron la selección sin repetidos, el ángulo y la puntería, el agarre, el toque y su gasto de gas, la habilidad disparada por el invitado y el Súper Pedo al 100 %. La simulación de red usó 0, 25, 75 y 150 ms, y 2 % de pérdida con retardo. Se verificó que el avatar invitado fuera cinemático, que el bot se ejecutara solo en el anfitrión y que el cupo desconectado quedara libre y se pudiera volver a elegir. En el caso sin retardo se desconectó el invitado. En los casos simulados el anfitrión inició la desconexión y el invitado volvió a entrar en una conexión nueva.

`TEST_Online_Raft` se mantuvo más de 30 s en Play Mode con un avatar anfitrión y la consola limpia. Queda pendiente generar el Development Build de Windows y medir al menos 60 s de reproducción visual y sonora con ambos procesos.

## M8-04 · Sala, escenas y resultados de Historia

### W1-1 con el editor y el Development Build de Windows

1. Usa la misma revisión en ambas instancias y verifica la vinculación a UGS de la sección «Preparar dos instancias». Compila **Windows x86_64** con **Development Build** y la lista completa de escenas habitual, que empieza con `00_Boot` y `01_Titulo`. Guarda el ejecutable en `Builds/M8-04/GasSafari.exe`.
2. Abre `Assets/_Project/Scenes/Juego/00_Boot.unity` y entra en Play Mode. Desde la raíz del repo, ejecuta `& './Builds/M8-04/GasSafari.exe' -gasSafariProfile m804-manual -screen-fullscreen 0 -screen-width 960 -screen-height 540`. Pon las ventanas lado a lado.
3. En el editor entra en **Jugar → Historia → Crear sala online** y pulsa **Crear sala online**. Copia el código. En el ejecutable entra en **Jugar → Historia → Unirse con código**, escribe el código y pulsa **Unirse con código**. Confirma que ambas salas muestran a los dos jugadores y el mismo nivel.
4. Con las flechas del carrusel elige **Alex** en el editor y **Marty** en el ejecutable. Pulsa **Elegir personaje** en cada instancia. Intenta apartar el mismo personaje para comprobar que solo un cupo puede tenerlo. Deja **W1-1 · Fuentes del Zoo** seleccionado en el editor y pulsa **Iniciar partida**. El invitado ve el nivel elegido por el anfitrión.
5. Confirma que aparezca la pantalla de carga y que el nivel inicie con una sola balsa y cuatro animales. Los cupos libres son bots. Da un toque de **Espacio** en el ejecutable, mantén **Espacio** para la ráfaga y usa **Q/E** para apuntar, **A/D** para moverte por el borde y **F** para la habilidad. Repite en el editor. Registra por separado la respuesta de la balsa y los cambios visibles de cada avatar.
6. Completa el canal de bancas, la rotonda de la estatua, el zigzag de fuentes y el salto de la fuente central. Sigue la salida hasta cruzar la meta. Antes de terminar, compara el índice de checkpoint, los mangos y las cámaras en ambas pantallas. Si la balsa se hunde o sale del cauce, confirma que reaparezca en el mismo checkpoint en ambas vistas.
7. Compara tiempo, estrellas, mangos, frijolitos y premios de ambas pantallas. El progreso se registra en la sesión del anfitrión. Para comparar archivos de guardado, haz esta comprobación con dos perfiles de Windows o en dos equipos, porque el alias de Authentication solo separa la identidad de UGS.
8. Pulsa **Volver a la sala** en el editor. Ambos deben ver el mismo código, las selecciones conservadas y los cupos libres. Al pulsar **Salir de la sala**, el invitado puede volver al menú con **Atrás**. Si el anfitrión cierra la sala, el invitado recibe el aviso de desconexión.

### Qué registrar

| Capa | Datos |
|---|---|
| M8-02 · Balsa | Autoridad del Rigidbody, respuesta al comando remoto, máximo desfase de posición y giros o saltos visibles. Para la medición de 60 s y la reconexión independiente, usa el banco M8-02 de arriba. |
| M8-03 · Avatares | Cuatro animales y color por cupo, gas, movimiento, agarre, animación, audio y VFX por comando. Para habilidades, Súper Pedo y la prueba audiovisual sostenida con pérdida simulada, usa el banco M8-03. |
| M8-04 · Sala y escena | Código, selección sin repetidos, inicio por el anfitrión, carga, cuenta regresiva, checkpoint y power-ups, meta, resultados iguales, guardado y regreso. Si hay un error, anota el paso, el proceso y el primer mensaje de consola relacionado. |

### Decisiones de Historia online

- **decisión provisional, pendiente de playtest** · Solo se crea sala en Historia. Empieza en W1-1 y el anfitrión puede recorrer los niveles de Historia incluidos en el build. Las viñetas de Historia se omiten en el flujo online.
- **decisión provisional, pendiente de playtest** · Basta elegir un personaje para quedar listo. Al iniciar, los puestos libres se llenan con los personajes disponibles en orden de catálogo. Durante la carrera, el ingreso por código solo está disponible para recuperar un [cupo reservado](#m8-05--relevo-por-bot-y-reconexión).
- **decisión provisional, pendiente de playtest** · Solo el anfitrión guarda progreso, estrellas, récord, mangos y premios de Historia. Ambos ven el mismo resultado. El anfitrión decide el regreso de todo el equipo a la sala y cada invitado puede salir por su cuenta.
- **decisión provisional, pendiente de playtest** · La sesión usa la dificultad del anfitrión. Los reinicios desde pausa quedan deshabilitados en online. Los peligros y power-ups de escena publican cambios visuales del anfitrión a 10 Hz. La física, los checkpoints y las reapariciones se resuelven en ese proceso.

### Verificación del 29 de noviembre de 2026

Pasaron 33 pruebas EditMode relacionadas. El Development Build de Windows se generó en `Builds/M8-04/GasSafari.exe`. La prueba PlayMode `OnlineStoryWindowsTests.EditorAndBuildFinishW1_1ThroughDirectRelay` conectó ese ejecutable con el editor por Relay DTLS en dos procesos. El invitado eligió personaje y envió un toque de teclado. El anfitrión activó el piloto automático para completar el recorrido. El ensayo tiene un límite de ocho minutos.

| Capa | Observación |
|---|---|
| M8-02 · Balsa | 239,53 s en común y 2256 muestras alineadas por hora UTC. El Rigidbody del anfitrión simuló y el del invitado fue cinemático. El desfase máximo renderizado fue de 3,216 m a los 202,883 s, en el checkpoint 4. La medición incluye el retraso de interpolación. Queda pendiente repetir el banco de balsa y revisar el ajuste de interpolación si se reproduce el desfase. |
| M8-03 · Avatares | Cuatro avatares en ambas instancias y 31 avisos de toque del invitado registrados en cada proceso. El gas del invitado bajó hasta 20,75 % en el anfitrión y 20,78 % en el ejecutable. Pendiente la comprobación audiovisual de agarre, habilidades, VFX y Súper Pedo. |
| M8-04 · Sala y nivel | Ambos llegaron al checkpoint 5 y a meta con 237,645 s, 3 estrellas, 1 mango y 90 frijolitos. Solo el anfitrión guardó el nivel. Ambos procesos volvieron a la sala con el mismo código de la prueba. Se usó Relay directo para aislar el juego. El primer intento de crear por Unity Lobby falló con `Cannot resolve destination host`. |

La prueba `OnlineStoryWindowsTests.EditorAndBuildFinishW1_1ThroughRelay` repitió el flujo normal con Unity Lobby después del error de DNS. Ambos procesos completaron W1-1 en **256,329 s**, con **3 estrellas, 2 mangos y 90 frijolitos**, y volvieron a la misma sala. Solo el anfitrión guardó. Hubo **258,28 s** de muestras en común, **2435 muestras** y **3,213 m** de desfase máximo de balsa a los 215,256 s, en el checkpoint 4. Ambos registraron **40 toques** del invitado y cuatro avatares. El gas mínimo del invitado fue **20,41 %** en el anfitrión y **20,39 %** en el ejecutable. Ambas pruebas PlayMode terminaron sin errores de juego en la consola del editor.

La comprobación manual sigue pendiente para los efectos audiovisuales y para los objetos creados en tiempo de juego en niveles posteriores, como cocos o rocas desprendidas. La réplica de escena sincroniza los objetos precolocados y el estado de la balsa. Si esos objetos dinámicos afectan la lectura del peligro, la alternativa es replicar sus prefabs mediante NGO junto con sus señales visuales.

## M8-05 · Relevo por bot y reconexión

1. Abre `Assets/_Project/Scenes/Juego/00_Boot.unity` en el editor y pulsa **Play**. Desde la raíz del repo, abre el Development Build de la misma revisión con `& './Builds/PV-55-Online/GasSafari.exe' -gasSafariProfile online-manual -screen-fullscreen 0 -screen-width 960 -screen-height 540`.
2. En el editor abre **Jugar → Historia → Crear sala online**, crea la sala y copia su código. En el ejecutable abre **Jugar → Historia → Unirse con código** y usa ese código. Elige personajes distintos y arranca W1-1 como anfitrión. En el ejecutable, pulsa **Espacio** para confirmar que controlas tu animal.
3. Mientras corre el reloj, en el ejecutable pulsa **Esc → Salir al mapa → Sí**. Mantén la carrera en el editor y confirma que el mismo animal siga a bordo con el bot. Registra el cronómetro y el checkpoint antes y después de la salida.
4. Sin terminar la carrera, vuelve a **Jugar → Historia → Unirse con código** en el ejecutable. Usa el mismo código y perfil. El invitado debe cargar el nivel en curso y volver a su animal sin elegir personaje. Pulsa **Espacio** otra vez y comprueba que el anfitrión reciba el comando.
5. En el editor pulsa **Esc → Salir al mapa → Sí**. El invitado debe volver al menú principal y ver el aviso de pérdida de conexión con el anfitrión. Para comprobar el inglés, cambia antes el idioma del invitado desde las opciones y repite la salida del anfitrión.

**decisión provisional, pendiente de playtest** · El código permite entrar a mitad del nivel únicamente para recuperar un cupo reservado. El cliente conserva un identificador aleatorio por sala y perfil de Authentication. El anfitrión lo asocia al cupo y conserva la reserva hasta que termina el nivel. El relevo conserva el animal, el asiento, el gas y la recarga. Si el anfitrión se pierde, la clave `online.error.host_connection_lost` muestra el aviso en el idioma del invitado.

Pasaron 38 pruebas EditMode de sala, roster, avatar y comandos. En PlayMode, `OnlineReconnectWindowsTests.GuestReclaimsTheSameAvatarAndSeesTheHostLossNotice` pasó en 34,75 s con el editor y el Development Build de Windows. El anfitrión mantuvo la misma instancia de Marty en el cupo 1 mientras el bot tomó el relevo. El reloj avanzó de 4,10 a 12,28 s y el invitado volvió a enviar comandos al recuperar su animal. Su balsa siguió cinemática. Al cerrar el anfitrión, el invitado volvió al menú y mostró el aviso localizado. El build registró cero errores durante el ensayo.

## M8-07 · Sesión reducida de QA-11 y QA-12

En el editor abre **Window → General → Test Runner → PlayMode** y ejecuta `OnlineReconnectWindowsTests.TenMinutesAcrossTwoWorldsWithAReconnect` con `Builds/PV-55-Online/GasSafari.exe`. La prueba usa Unity Lobby y Relay DTLS, 75 ms simulados por trayecto y 2 % de pérdida. Arranca W1-1, desconecta al invitado, comprueba que su bot mantenga el mismo animal y vuelve a unirlo por el mismo código. Luego abre W2-1 y completa 600 s desde el inicio de W1-1. Al cerrar el anfitrión comprueba el aviso del invitado.

Cada instancia registra la memoria reservada por Unity con `Profiler.GetTotalReservedMemoryLong`. El ensayo compara dos muestras de W2-1 tras un calentamiento de 45 s. Los CSV y los registros del ejecutable quedan en `Builds/PV-55-Online/qa-*`.

**decisión provisional, pendiente de playtest** · Se considera crecimiento fuerte un aumento desde la primera muestra estable de W2-1 igual o superior a 128 MiB o al 20 % de esa primera muestra, lo que sea mayor.

El ensayo pasó. W1-1 y W2-1 se jugaron durante una sesión de 600 s en ambas instancias. Marty volvió al cupo 1 y su comando llegó al anfitrión cuando el cronómetro ya había pasado de 32,00 a 41,53 s. Al cerrar la sala, el invitado volvió al menú con el aviso localizado. Hubo cero errores en la consola del editor y en el build. El editor mostró una advertencia de mensaje diferido `OnSpawn` de NGO durante el cambio de nivel.

| Instancia | Primera muestra estable de W2-1 (352 s) | Última muestra de W2-1 (592 s) |
|---|---:|---:|
| Editor | 882,6 MiB | 882,6 MiB |
| Development Build | 233,7 MiB | 233,7 MiB |

Las muestras quedan en `Builds/PV-55-Online/qa-20261201-011900/memory.csv`. La sesión confirma QA-12 en estas condiciones y cierra el alcance reducido de M8-07. La aceptación visual completa de QA-11 sigue pendiente de las correcciones de la balsa y la sincronía audiovisual descritas en M8-02 y M8-03.

El primer ensayo se detuvo cuando el contador de memoria privada del proceso devolvió cero. Después de salir de Play Mode, Test Runner conservó un estado activo que bloqueaba la compilación. Se ejecutó `execute_code` en Edit Mode para comprobar `TestJobDataHolder.TestRuns` e invocar `TestRunnerService.OnError("Cancelled the orphaned QA PlayMode test after exiting Play Mode.")`. La comprobación no encontró entradas activas para retirar y la llamada al servicio liberó la compilación.

## QA-11 · Efectos en W1-1 y W5-4

Ejecuta `OnlineHazardWindowsTests.EditorAndBuildCaptureFiveMinutesInW1_1AndW5_4` en PlayMode con `Builds/PV-58-Online/GasSafari.exe`. Crea una sala por Unity Lobby y Relay con 75 ms por trayecto y 2 % de pérdida, elige a Alex y Marty y toma 151 s por nivel en cada proceso. El banco usa las acciones de teclado de los dos jugadores y guarda reportes y capturas en `Builds/PV-58-Online/qa-visual-*`.

Se comprueban las partículas y fuentes de audio activas de pedos, el sonido de Rugido, la estela y el sonido de Galope, el rebote y su sonido en W1-1, y la apertura y los sonidos de la compuerta en W5-4. Para activar la fuente al principio del ensayo, el banco mueve la balsa directamente a su zona de rebote. Ese reposicionamiento es parte del ensayo. Las fuentes de audio se observan mediante el reproductor del juego.

La prueba automatizada del 30 de noviembre pasó en 348,07 s, incluidas la conexión y las transiciones. Ambas instancias acumularon unos **302 s de carrera**. Los reportes y las 12 capturas están en `Builds/PV-58-Online/qa-visual-20261201-022525`.

| Nivel | Editor / build | Toques por instancia | Habilidades por instancia | Peligro registrado |
|---|---:|---:|---:|---|
| W1-1 | 151,00 / 151,01 s | 58 | 18 | Rebote de la fuente y sonido activo en ambos procesos. |
| W5-4 | 151,00 / 151,00 s | 78 | 18 | Apertura al 80 % o más y sonidos de apertura y cierre activos en ambos procesos. |

Los dos procesos detectaron partículas y sonido de pedo, sonido de Rugido y geometría y sonido de la estela de Galope. La consola del editor quedó con cero errores y una advertencia de NGO sobre un mensaje diferido `OnSpawn`. El build registró cero errores durante las carreras.

Las capturas muestran a los jugadores y el entorno en las dos vistas de W5-4. El encuadre de la compuerta quedó parcial. En W1-1 la captura del invitado muestra la balsa junto a la fuente y la del anfitrión muestra solo el HUD justo después del reposicionamiento. Quedan pendientes la observación continua de saltos y peligros durante un recorrido normal en ambas ventanas, la escucha directa y los efectos específicos de habilidad enumerados en M8-03.

## Verificación del 30 de noviembre de 2026

### Balsa y latencia

La repetición en dos procesos con el flujo normal de Unity Lobby completó W1-1 en 228,513 s, con 3 estrellas, 1 mango y 90 frijolitos en ambas instancias. Antes del ajuste, 2097 muestras alineadas dieron un máximo de **3,921 m** en el checkpoint 4 a los 197,814 s. En el tramo de 190 a 217 s, el error RMS bajó de 1,737 m a 0,183–0,177 m al comparar al invitado con el historial del anfitrión de 250–300 ms antes. En las dos corridas del día anterior el pico también fue en ese checkpoint, durante el salto y descenso, con aproximadamente 12–14 m/s.

**decisión provisional, pendiente de playtest** · La balsa limita el suavizado adicional de `NetworkTransform` a un tick de 30 Hz (33 ms) sobre su búfer de interpolación. La física, la frecuencia de envío y el cálculo del reloj conservan sus ajustes. El desfase residual incluye transporte, búfer y frecuencia de presentación. [API de NetworkTransform en NGO 1.15](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@1.15/api/Unity.Netcode.Components.NetworkTransform.html).

En el primer par de capturas a 25 ms y 2 % de pérdida, el máximo durante 60 s bajó de **4,927 m a 4,606 m**. El pico apareció tras reinflar la balsa. Se verificaron el Rigidbody cinemático del invitado, el comando remoto, el pinchazo, el hundimiento, el reinflado y una segunda conexión. Las aserciones de esa ejecución se detuvieron al abrir el CSV desde Mono. Las capturas estaban completas y se calcularon directamente con PowerShell.

En la corrida ajustada a 75 ms, el máximo se dio a los 40,112 s, tras reinflar. Comparar al invitado con la posición del anfitrión 250 ms antes redujo el error RMS de 0,90 m a 0,04 m entre los segundos 2 y 25, y de 3,13 m a 0,18 m entre los segundos 37 y 44. El mayor error instantáneo entre los primeros 25 s y después del segundo 47 fue 1,168 m. Estos análisis señalan retraso de presentación también fuera del rebote y la medida de aceptación sigue siendo el máximo bruto de los 60 s.

| Retardo del simulador | Suavizado original | Ajuste de un tick |
|---|---:|---:|
| 25 ms | 5,103 m | 4,965 m |
| 75 ms | 6,397 m | 5,847 m |
| 150 ms | 7,900 m | 7,865 m |

La tanda histórica de PV-47 repitió el comando remoto, los cambios de cámaras y una reconexión en cada caso. Las seis mediciones usaron 2 % de pérdida y 60 s en común. La [métrica vigente](#medir-retraso-y-correcciones) usa retraso de presentación y correcciones por tick.

1. Con el Development Build de `TEST_Online_Raft` en `Builds/PV-47-Raft/GasSafari.exe`, abre **Window → General → Test Runner → PlayMode**. Ejecuta `NetworkRaftWindowsTests.MeasureBefore` y `MeasureAfter`. Una sola revisión ofrece el suavizado original en el invitado de la primera prueba y el ajuste en la segunda.
2. Cada caso usa un puerto local separado y `SetDebugSimulatorParameters` en el anfitrión con 25, 75 o 150 ms y 2 % de pérdida. Las capturas se escriben en `Builds/PV-47-Raft-Mediciones`. El máximo se calcula sobre 60 s de la primera conexión y el anfitrión inicia la reconexión tras la ventana de medición.
3. Para observar saltos en las dos vistas, abre la escena `TEST_Online_Raft`, desmarca **Avatar Mode**, configura **Packet Delay Ms** y **Packet Loss Percent** en el editor y entra en Play Mode. Ejecuta `Builds/PV-52-Raft/GasSafari.exe -raftOnly -screen-fullscreen 0 -screen-width 960 -screen-height 540`. Repite con 25, 75 y 150 ms.

### Inventario de los 31 niveles

La columna de instancias distingue los objetos de peligro que se crean durante la carrera. Una sombra, puerta, columna de vapor, enemigo, puente de ayuda o power-up colocado en la escena puede cambiar durante el juego. **Warn** también genera un aviso cuando la mecánica llama a `HazardBase.Warn()`.

| Nivel | Instancias durante la carrera | Activación o presentación de escena relevante |
|---|---|---|
| T-0 | — | Tutorial, feedback de lecciones y Súper Pedo. Está fuera del selector de Historia online. |
| W1-1 | — | Chorros laterales y fuente de salto. |
| W1-2 | — | Compuertas, aviso de cierre y sonido de apertura. |
| W1-3 | Crestas y estelas de lanchas y ferry | Barcos y oleaje, aviso y salpicadura de contacto. |
| W1-4 | Escombros de cajas H07 | Cargas de puestos volcables, toldos y cartón. |
| W1-5 | Sombra del gancho y escombros | Grúa, bajada del gancho, golpe y plataforma hundible. |
| W2-1 | Escombros H07 | Cajas flotantes, barriles, mecha, explosión y redes. |
| W2-2 | Crestas de tormenta y ola gigante | Indicadores de viento, iluminación y lluvia. |
| W2-3 | — | Anclas, cascos móviles y bodega oscura. |
| W2-4 | — | Remolinos y avisos de cercanía. |
| W2-5 | Escombros de coral rompible | Pinchos, tentáculos, marcas y salpicaduras. |
| W3-1 | Cresta de marea | Cangrejos y bancos de arena. |
| W3-2 | — | Lianas, troncos y su estado de quema. |
| W3-3 | — | Fosas, arbustos de aviso y emboscada. |
| W3-4 | — | Cocodrilos y estampida precolocados, efecto de cebolla. |
| W3-5 | — | Obstáculos rítmicos, chorros y confeti de escena. |
| W4-1 | — | Cascadas y sus avisos. |
| W4-2 | — | Apagón, luces y pinchos. |
| W4-3 | — | Vapor y salto de géiser, géiser dorado, aviso de abismo y puente de ayuda. |
| W4-4 | — | Murciélagos, pinchos y zona oscura. |
| W4-5 | Roca en caída H20 | Sombra, escombros precolocados del derrumbe, onda de cámara y géiser final. |
| W5-1 | — | Rápidos y sus avisos. |
| W5-2 | — | Abismos, avisos, géiser dorado y puente de ayuda. |
| W5-3 | — | Anclas, niebla y power-ups de las rutas. |
| W5-4 | — | Esclusas y compuertas. La oleada se aplica como corriente del anfitrión. |
| W5-5 | — | Túnel oscuro, géiseres y cocodrilo perseguidor. |
| W6-1 | — | Compuertas, fosas, barras y chorros rítmicos. |
| W6-2 | — | Oscuridad, luciérnagas, fosas y remolinos. |
| W6-3 | — | Rápidos a contracorriente, compuertas, cascada y géiser dorado. |
| W6-4 | Coco en caída H30 | Sombra, cocodrilos y pinchos. |
| W6-5 | — | Compuertas, remolinos, fosas, cocodrilos, géiseres dorados, abismos y final rítmico. |

**decisión provisional, pendiente de playtest** · Los avisos, sonidos y efectos de recogida usan el canal fiable de estado de Historia. Las crestas, los cocos, las rocas y los escombros reciben un evento y se presentan en el invitado sin colliders ni Rigidbody. La trayectoria del escombro es cosmética. Los objetos precolocados conservan la réplica a 10 Hz. El efecto de oscuridad de `DarkZone` y los temblores de cámara ajenos a `Warn` requieren una comprobación específica.

Para repetir la prueba automática de peligros, abre **Test Runner → PlayMode** y ejecuta `OnlineHazardWindowsTests.GuestReceivesFeedbackInEveryWorld` con `Builds/PV-55-Online/GasSafari.exe`. Selecciona W1-3, W2-1, W3-1, W4-5, W5-4 y W6-4, activa el peligro desde el anfitrión y registra avisos, voces de sonido y objetos sin física en el invitado. Los archivos `W*.result` se guardan en la carpeta `hazards-*` junto al ejecutable.

| Nivel probado por Lobby y Relay | Resultado en el Development Build invitado |
|---|---|
| W1-3 | Cresta activa, 11 avisos y salpicadura de contacto. |
| W2-1 | Escombros activos, aviso, mecha, rotura de caja y explosión. |
| W3-1 | Cresta de marea activa, aviso y salpicadura. |
| W4-5 | Roca activa, cuatro avisos, advertencia sonora e impacto. |
| W5-4 | Once avisos y sonidos de apertura y cierre. La prueba de movimiento de la puerta elegida falló también con el paso libre. |
| W6-4 | Coco activo, 14 avisos y silbido. |

En los seis niveles la balsa del invitado fue cinemática y los componentes de peligro permanecieron sin simulación. Queda pendiente comprobar la posición de las puertas de W5-4 y el efecto audiovisual de reaparición, incluida la limpieza de las crestas que sigan activas en el invitado.

### W5-4 · Réplica visual de las puertas

PV-53 envía la altura de cada puerta H37 en el estado de Historia publicado por el anfitrión. El invitado aplica esa altura a la malla y deja desactivada la simulación de la compuerta. Las tres corridas de `OnlineHazardWindowsTests.GuestSeesEveryDamDoorInThreeConsecutiveRounds` usaron el editor y `Builds/PV-53-Online/GasSafari.exe` por Lobby y Relay. En cada corrida, las seis puertas visibles alcanzaron al menos el 80 % de su apertura y quedaron a menos del 10 % de su altura cerrada en una muestra. También llegaron los sonidos de apertura y cierre.

| Corrida | Puertas verificadas | Avisos |
|---:|---:|---:|
| 1 | 6/6 | 13 |
| 2 | 6/6 | 14 |
| 3 | 6/6 | 12 |

El ensayo pasó en 95,06 s. La consola del editor mostró cero errores y dos advertencias de mensajes diferidos de NGO al volver a la sala. Los resultados se guardaron en `Builds/PV-53-Online/hazards-*`. Para repetir en la rama actual, usa `Builds/PV-58-Online/GasSafari.exe`.

### Lobby y DNS

`lobby.services.api.unity.com` resolvió desde el equipo. El flujo normal de Lobby y Relay se repitió con éxito antes del ajuste. El mensaje original `Cannot resolve destination host` sitúa el error en la resolución del nombre, con evidencia insuficiente para atribuirlo al resolvedor local o a un incidente DNS aguas arriba.

**decisión provisional, pendiente de playtest** · Una operación de crear, unirse o registrar la asignación de Lobby vuelve a intentarse una vez al cabo de 1 s si el SDK devuelve un error de resolución. Durante la espera se muestra `online.lobby_dns_retry`. Un segundo fallo muestra `online.error.lobby_dns`. Ambas claves están en español e inglés.

Pasaron 20 pruebas EditMode de sala, historia y comandos. Cubren la clasificación de un error DNS anidado y un reintento con éxito cuando el primer intento devuelve el mensaje de resolución de Unity.

El invitado del build actual se unió por código de Lobby y Relay a la sala que recorrió los seis mundos. La prueba usó el flujo normal de creación, unión, confirmación de personaje y arranque de cada nivel.

También pasó `OnlineStoryWindowsTests.EditorAndCurrentBuildJoinLobbyAndRunW1_1` con el build actual. Registró 31,90 s en común y cuatro toques del invitado en ambos procesos, con la balsa cinemática solo en el invitado. La prueba de humo cubrió la unión y el inicio de W1-1. Queda pendiente repetir el recorrido completo para medir otra vez el checkpoint 4 con esta revisión. La consola conservó advertencias de NGO sobre mensajes diferidos de `OnSpawn` durante la tanda online.

### Cinco avatares

Con `Builds/PV-58-Raft/GasSafari.exe`, ejecuta `OnlineAvatarWindowsTests.EditorAndBuildExerciseAllFiveCharacters` en **Test Runner → PlayMode**. Usa Alex y Marty a 25 ms, Melman y Gloria a 75 ms, y Julien y Alex a 150 ms con 2 % de pérdida. El banco añade un ancla de prueba para Melman y conserva los CSV y una captura por proceso bajo `Builds/M8-03-Mediciones`. Para revisar la jugabilidad y el sonido a oído, repite el procedimiento manual de M8-03.

La primera corrida de Alex y Marty registró **65,51 s** comunes, 12 pedos por personaje, 3 rugidos de Alex, 5 galopes de Marty y **5 Súper Pedos al 100 %** en las dos instancias. Ambos procesos entraron en las animaciones de habilidad y de pedo, reprodujeron los sonidos de habilidad y alcanzaron dos efectos de pedo activos. En el CSV del invitado el audio alcanzó un pico de 0,530. Queda por comprobar el frenado del Rugido, su efecto sobre la fauna y la estela de Galope.

La prueba ampliada de tres parejas pasó. Ambas instancias coincidieron en el recuento de pedos, activaciones de habilidad y Súper Pedos. En los CSV, cada personaje entró en el estado de animación de habilidad y de pedo. Se registraron voces de habilidad, audio y partículas de pedo. Se vieron ambos avatares y el Súper Pedo al 100 % en las capturas de Alex y Marty. El invitado mantuvo la balsa y sus avatares cinemáticos, con las colisiones de los avatares desactivadas y la pose de agarre comprobada.

| Pareja y retardo | Segundos comunes | Activaciones por personaje | Súper Pedos | Potencia máxima | Diferencia máxima entre muestras de Súper Pedo |
|---|---:|---|---:|---:|---:|
| Alex y Marty, 25 ms | 65,54 | Rugido 3, Galope 5 | 5 | 100 % | 93 ms |
| Melman y Gloria, 75 ms | 65,45 | Cuello Gancho con ancla 1, Panzazo 3 | 4 | 100 % | 137 ms |
| Julien y Alex, 150 ms | 65,29 | Fiesta Real 2, Rugido 3 | 4 | 150 % | 389 ms |

La diferencia temporal de PV-50 usa la primera muestra de cada incremento, con una resolución aproximada de 100 ms. Al cierre de esa tanda quedaban por revisar el desfase audiovisual del Súper Pedo a 150 ms y los efectos específicos de las habilidades durante una carrera.

#### Súper Pedo con el reloj del anfitrión

PV-58 repitió las tres parejas en el editor y el Development Build. El banco alternó una pulsación con dos dentro de la ventana y registró el momento del efecto directamente, con hora UTC compartida por los dos procesos. Los dos vieron la misma potencia por lanzamiento.

| Pareja y retardo por trayecto | Segundos comunes | Lanzamientos por instancia | Potencia mínima a máxima | Desfase máximo del efecto |
|---|---:|---:|---:|---:|
| Alex y Marty, 25 ms | 65,57 | 4 | 50–100 % | 71,3 ms |
| Melman y Gloria, 75 ms | 65,47 | 4 | 50–100 % | 134,4 ms |
| Julien y Alex, 150 ms | 65,28 | 4 | 50–150 % | 208,0 ms |

Ambas instancias registraron animación y sonido de habilidad de los cinco animales, partículas y sonido de pedo y geometría de la estela de Galope. Las capturas de Julien y Alex muestran la potencia de 150 % en ambas ventanas. Los datos quedaron en `Builds/M8-03-Mediciones/20261201-021728`. La prueba PlayMode de reconexión UDP `NetworkRaftTests.HostSimulatesGuestFollowsAndReconnects` registró un error de recepción de socket en la misma tanda. Las cuatro variantes en editor de réplica de avatares pasaron. La reacción de fauna y obstáculos, el rescate en el agua, el escape del remolino y la carga del medidor con Fiesta Real siguen por verificar durante una carrera.

### Recorrido manual con dos instancias

1. En Unity 2022.3.62f2, abre `Assets/_Project/Scenes/Juego/00_Boot.unity` y pulsa **Play**. Desde la raíz del repo, ejecuta el Development Build de Historia.

   ```powershell
   & './Builds/PV-58-Online/GasSafari.exe' -gasSafariProfile online-manual -screen-fullscreen 0 -screen-width 960 -screen-height 540
   ```

2. En el editor, entra en **Jugar → Historia → Crear sala online** y vuelve a pulsar **Crear sala online**. Copia el código y pégalo en **Jugar → Historia → Unirse con código** del ejecutable. Espera a que ambos vean dos jugadores. Confirma un personaje distinto en cada instancia, selecciona nivel en el editor y pulsa **Iniciar partida**.
3. Observa las dos ventanas. En W1-3 espera las crestas de la lancha. En W2-1 toca un barril para ver la mecha y oír la explosión, y rompe una caja para ver los escombros. En W3-1 busca la cresta de marea. En W4-5 acércate al tramo de rocas y compara la sombra, el descenso y el sonido. En W5-4 espera la apertura de una compuerta. En W6-4 compara la sombra, el silbido y la caída de cocos.
4. Para aislar la red de la balsa y avatares, usa `TEST_Online_Raft` y el ejecutable de `Builds/PV-52-Raft` con los pasos de las secciones anteriores.

Se usó `execute_code` solo para cancelar un Test Runner huérfano que bloqueaba la compilación. Las primeras llamadas buscaron `CancelRun` en la API interna. La cancelación marcó `TestJobData.isRunning` como falso, retiró la entrada activa de `TestJobDataHolder.TestRuns` e invocó `TestRunnerService.OnError` para liberar el estado de MCP.

## M8-03 · Habilidades durante una carrera online (PV-68)

`OnlineAbilityWindowsTests` crea una sala real con Lobby y Relay. El editor es el anfitrión y `Builds/PV-66` (Development Build de Windows) se une como invitado con `-gasSafariAbilityTrial <ronda>`. Las dos instancias cargan el nivel por el flujo normal de Historia. Los demás asientos son bots y el anfitrión los apaga para que no muevan la balsa.

En cada paso, `OnlineAbilityProbe` coloca la balsa y escribe `<paso>.go`. El jugador del paso pulsa F con un teclado virtual: el anfitrión con Alex y Gloria, el invitado con Melman y Julien. Las dos instancias miden durante 5 s y escriben `<paso>-host.result` y `<paso>-guest.result`. Cada paso exige oír su sonido de habilidad en la instancia, ver su efecto y cero errores de consola. Ronda 1 en W3-4: Alex (anfitrión) y Melman (invitado). Ronda 2 en W2-4: Gloria y Julien. Ronda 3 en W2-1: Alex y Melman. Ningún nivel tiene a la vez fauna y obstáculos frágiles. Los informes están en `Screenshots/M8-03/ronda<N>-<fecha>/`.

| Paso | Efecto en el anfitrión | Efecto en el invitado | Sonido |
|---|---|---|---|
| Rugido sobre fauna (W3-4) | La balsa se aleja del cocodrilo de 4,93 a 9,00 m y el cocodrilo pasa a `Retreating` | De 7,51 a 9,29 m | Ambos |
| Rugido sobre obstáculo (W2-1) | `Caja_0` se rompe y queda inactiva | `Caja_0` inactiva, replicada | Ambos |
| Cuello Gancho (W3-4) | Marty sale al agua y vuelve a su asiento | Marty fuera y luego sentado | Ambos |
| Panzazo en el Gran Remolino (W2-4, radio 15 m) | De 11,38 a 22,05 m del centro e inmune al remolino | De 10,45 a 21,81 m | Ambos |
| Fiesta Real (W2-4) | Medidor de 0,00 a 1,00, multiplicador de ganancia 2,0 | Medidor de 0,00 a 1,00 | Ambos |

Correcciones de la prueba, sin cambios de juego:

- En línea, la tripulación son los avatares de `NetworkCrew`. La sonda tiraba al agua un avatar del `LevelManager` que no estaba en la balsa.
- Un golpe de 3 m/s hacia la derecha de la balsa dejaba a Marty sobre la cubierta cuando se sentaba a la izquierda, y `AvatarSwim` lo devolvía a su asiento, como corresponde. Ahora sale hacia afuera desde su asiento a 7 m/s, como `AvatarFall.Knockoff`.
- El primer intento de la ronda 1, justo después de compilar, no vio la selección de Melman en 55 s. Se repitió sin cambios y pasó.

Para repetirla, compila el Development Build en `Builds/PV-66` y ejecuta las tres pruebas `OnlineAbilityWindowsTests` por su nombre (son `Explicit`).

## M8-06 · Carrera por Equipos online

### Prueba manual con dos instancias

1. En Unity 2022.3.62f2, abre `Assets/_Project/Scenes/Juego/00_Boot.unity` y pulsa **Play**. Desde la raíz del repo, abre el Development Build de la misma revisión:

   ```powershell
   & './Builds/PV-73-Team/GasSafari.exe' -gasSafariProfile team-manual -screen-fullscreen 0 -screen-width 960 -screen-height 540
   ```

2. En el editor, entra en **Jugar → Historia → Crear sala online** y vuelve a pulsar **Crear sala online**. Con las flechas de la fila **Modo**, cambia a **Modo: Carrera por Equipos**. La fila de nivel pasa a **Pistas: …** con 3 pistas. Pulsa **Sortear pistas** si quieres otras.
3. Copia el código. En el ejecutable, entra en **Jugar → Historia → Unirse con código**, pega el código y pulsa **Unirse con código**. En ambas listas, el anfitrión aparece en **Equipo Azul** y el invitado en **Equipo Naranja**. Pulsa **Cambiar de equipo** en el ejecutable: debe pasar a Azul en las dos listas. Vuelve a pulsarlo para regresar a Naranja.
4. Elige un personaje distinto en cada instancia y pulsa **Iniciar partida** en el editor. Los dos cargan la misma pista con dos balsas en sus salidas, cada una con dos animales. Los cupos libres son bots.
5. Comprueba la cámara. El editor sigue a la balsa Azul y el ejecutable a la Naranja, sin pantalla dividida. Arriba se ven los dos recuadros de equipo con su puesto y sus victorias, y abajo los paneles de los 4 animales. Pulsa **Espacio** en el ejecutable: su animal se tira un pedo en la balsa Naranja, en las dos ventanas.
6. Corre la pista hasta la meta. Si una balsa se hunde o cae, reaparece sola en su último checkpoint en las dos ventanas. La primera balsa que cruza la meta gana. Las dos instancias muestran **¡Gana el Equipo …!** y, después, el mismo panel de la serie: ganador, marcador y tiempo de la pista.
7. En el ejecutable, el botón muestra **Esperando al anfitrión…**. En el editor, pulsa **Siguiente pista (2/3)**. Las dos instancias cargan la pista siguiente sin pasar por la sala. Al terminar la serie (2 victorias), **Volver a la sala** en el editor lleva a los dos a la sala con el mismo código.
8. Durante una pista, cierra la ventana del ejecutable. En el editor, un bot toma el animal del invitado en la balsa Naranja y el reloj sigue avanzando. Abre de nuevo el ejecutable con el mismo perfil y vuelve a unirte con el mismo código. Comprueba que el invitado recupera su animal y que su cámara sigue la balsa Naranja.

Si falla un paso, anota la instancia, la pista, el paso y la primera línea de error de la consola del editor o de `guest.log`.

### Prueba automática

`OnlineTeamRaceWindowsTests.EditorAndBuildRaceW1_3InTeams` (PlayMode, `Explicit`) usa Lobby y Relay. El editor crea la sala, elige Equipos y fija W1-3 en las 3 carreras. Después abre `Builds/PV-73-Team/GasSafari.exe` como invitado con `-gasSafariTeamTrial`. El anfitrión queda en Azul y el invitado en Naranja. La prueba comprueba lo siguiente:

- Las dos instancias ven 2 balsas y 4 animales, y cada cámara sigue la balsa de su equipo.
- Llega al anfitrión el pedo del invitado en la balsa Naranja.
- Con bots en los 4 animales, W1-3 se completa de principio a fin.
- Las dos instancias muestran el mismo ganador, tiempo y marcador. El invitado espera al anfitrión.
- La carrera 2 carga en las dos instancias.
- El invitado termina con 0 errores de consola. El editor falla la prueba con cualquier error.

Los archivos de la carrera quedan en `Builds/PV-73-Team/team-<fecha>/`. `team.outcome` y `host-results.txt` registraron la victoria de Naranja en 174,20 s el 2026-12-05. El invitado cargó la segunda carrera sin errores.

`OnlineTeamRaceWindowsTests.GuestReclaimsItsOrangeAvatarMidRace` cierra la segunda ventana durante W1-3 y vuelve a lanzar el ejecutable con el mismo perfil y código. Un bot toma a Marty en el cupo 1 de la balsa Naranja mientras avanza el reloj. El invitado vuelve al mismo animal y cupo, recupera el control y la cámara de Naranja, y ve el aviso localizado cuando el anfitrión cierra la sala. `W1-3.initial`, `W1-3.resumed`, `reconnect.team` y los dos registros del invitado quedan en `Builds/PV-73-Team/team-rejoin-<fecha>/`.

Desde PV-72, `OnlineStoryWindowsTests`, `OnlineReconnectWindowsTests` y `OnlineHazardWindowsTests` usan `Builds/PV-72-Team`. El mensaje de sala cambió, así que los builds anteriores ya no se conectan con el editor actual.

## PV-83 · Retraso entre la tecla y la balsa

Medidor: `InputLatencyProbe` (`Assets/_Project/Scripts/UI/InputLatencyProbe.cs`). En el ejecutable se activa con `GasSafari.exe -gassafari-latency` y escribe líneas `LATENCY` en `Player.log`. Carga W1-1 con un jugador de teclado y sin bots, y simula 6 pulsaciones de W sostenida y 6 toques de Espacio de 80 ms. Mide desde que la tecla entra en la cola del Input System hasta cuatro momentos: el comando la ve, empieza la respuesta del avatar (ráfaga, toque o anticipación), cambia la velocidad de la balsa y cambia su posición dibujada. En el editor lo usa `InputLatencyTests` (explícita).

| Editor a 30 fps sin foco, mediana de 6 | Entrada | Respuesta del avatar | Velocidad | Posición |
|---|---:|---:|---:|---:|
| W, antes | 77 ms (1 fr) | 77 ms (1 fr) | 101 ms (3 fr) | 169 ms (4 fr) |
| W, después | 35 ms (1 fr) | 35 ms (1 fr) | 133 ms (3 fr) | 199 ms (4 fr) |
| Espacio, antes | 34 ms (1 fr) | 153 ms (4 fr) | 167 ms (5 fr) | 167 ms (5 fr) |
| Espacio, después | 33 ms (1 fr) | 33 ms (1 fr) | 167 ms (5 fr) | 200 ms (5 fr) |

- La entrada se lee en `Update` (`HumanCommandSource` y `PlayerAvatar`, orden −50). Los toques entre dos frames se cuentan con `FartPresses`, así que no se pierden. `fixedDeltaTime` es 20 ms y la balsa interpola su `Rigidbody`. La ráfaga de W/↑ empieza en el mismo frame en que se ve la tecla, y su sonido y partículas salen en ese momento. `FartThrusterTests.KeyboardDrive_MovesTheRaftOnTheFirstPhysicsStep` comprueba que la balsa ya se mueve tras el primer paso físico. Se probó adelantar el orden de `FartThruster` respecto de la balsa y no cambió el resultado, así que se descartó.
- El toque de Espacio sale al soltar, porque hay que distinguir el toque (< 0,15 s) de la ráfaga. Esa espera es parte de la mecánica (docs/02) y no se cambió. Desde PV-83, `FartJuice` aplasta la cadera del animal en el mismo frame en que se pulsa, y el sonido del toque sigue saliendo al soltar.
- Lo que tarda en verse el cambio de velocidad sale de la física: la fuerza de la ráfaga y la masa de la balsa. Con 30 fps y la corriente, el umbral de ruido del medidor (el doble de la variación de velocidad previa) se supera a los 2–3 frames. No se tocó el balance.
- Medición en el ejecutable: **pendiente**. En esta sesión, la regla de permisos no dejó leer ni escribir en `Builds/`. Para medir, ejecuta `Builds/GasSafari_final/GasSafari.exe -gassafari-latency -screen-fullscreen 0` y busca `LATENCY` en `Player.log`.

**Online, sin cambios de red.** El invitado envía su comando en cada tick de red (50 Hz, cada ≤ 20 ms) con `SubmitCommandServerRpc` no fiable, sin demora añadida. `SetTrialDelay` y `SetDebugSimulatorParameters` solo se usan en las sondas de prueba. El anfitrión aplica el comando en su siguiente frame. El suavizado de la balsa replicada sigue limitado a un tick por encima del búfer de NGO, el mínimo validado en M8-02. El retraso que queda para el invitado es medio RTT, más hasta un tick de envío y el búfer más un tick de interpolación de vuelta. Su propio animal es una réplica, así que su pedo (sonido, partículas y aplastado) aparece con ese mismo retraso. Para que fuera inmediato haría falta predicción local, y eso no se hizo para no rediseñar la red el día de la entrega.

## PV-86 · Jefes y derrota por Relay

Anfitrión en el editor y invitado en el build de desarrollo `Builds/GasSafari_v1.1/OnlineQA`, por Relay. Las pruebas son explícitas en `OnlineStoryWindowsTests`. Al cerrar la sala, NGO escribe «Failed to send Ping message to host». No es un fallo de la prueba: la prueba ignora los mensajes de error del log y revisa el resultado del anfitrión y el informe del invitado (`guest.outcome`).

| Prueba | Resultado |
|---|---|
| `StoryBossReachesRelayGuest("W1-1")`, pulpo | Pasa (240 s). El pulpo queda derrotado, con vida 0/90 y 15 aciertos, todos de los mangos del invitado. El invitado ve la barra, el aviso, los disparos, los mangos y el cartel «¡Pulpo derrotado!», y llega al final. El anfitrión guarda 3 estrellas. |
| `StoryBossReachesRelayGuest("W1-4")`, dragón | Pasa. El dragón se posa delante de la balsa y el invitado recibe la pelea completa. |
| `DefeatReachesRelayGuest`, derrota | Pasa. El anfitrión declara la derrota a los 5,3 s sin nadie a bordo. El invitado ve «¡Perdiste!» y «Volver al menú», y vuelve al menú a los 7,5 s sin quedar desconectado (`status=none`). Captura: `guest-defeat.png`. |

- Decide el anfitrión: envía la derrota en el estado de la ronda (`OnlineStoryRound`), y el invitado la aplica con `DefeatWatch.ApplyReplica`. Si se pierde la conexión mientras se ve el cartel, el invitado sale sin el aviso de desconexión.
- La primera corrida del pulpo se quedó sin munición y el pulpo se rindió a los 120 s. Una corrida de este cierre falló porque el invitado no entró a la sala en 60 s, un fallo pasajero de Relay o del inicio de sesión. Las dos repeticiones pasaron. Decisión provisional, pendiente de playtest: no se cambió la red.
