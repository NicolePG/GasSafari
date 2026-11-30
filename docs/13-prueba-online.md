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

### Editor y build de Windows de la misma revisión

1. Abre `TEST_Online_Raft.unity`. En **File → Build Settings**, elige **Windows** y activa **Development Build**. Agrega la escena abierta y deja únicamente `TEST_Online_Raft` marcada para este build. Compila en `Builds/M8-02/GasSafari.exe`. Después del build puedes restaurar la lista habitual de escenas.
2. Pulsa **Play** en el editor. Aparecerá **M8-02 · Anfitrión** y la balsa se moverá con **Empujar la balsa** activado. Abre el ejecutable. Debe aparecer **M8-02 · Invitado** y **conexión 1** en ambos procesos. Pon las ventanas lado a lado.
3. Observa las dos vistas durante al menos 60 segundos. Comprueba que la balsa se desplace y gire con fluidez. Entre los segundos 12 y 24, el invitado envía un empuje adicional que aplica el anfitrión. Cerca del segundo 28, una cámara se pincha. Cerca de los segundos 34 y 36, se activa el hundimiento y luego se reinflan las cámaras. Ambos paneles deben mostrar los cambios. También puedes accionar esos estados desde el panel del anfitrión.
4. A los 65 segundos, el invitado se desconecta y vuelve a entrar unos tres segundos después. El anfitrión debe seguir moviéndose y el invitado debe mostrar **conexión 2**, reaparecer en la posición actual y recibir el estado vigente de las cámaras. Prueba también **Desconectar** y **Reconectar** en el panel del invitado. Mantén la segunda conexión unos cinco segundos antes de cerrar el ejecutable y detener Play Mode.
5. Repite la prueba con **Packet Delay Ms** y **Packet Loss Percent** del componente `RaftNetworkProbe`. Configura solo el lado del editor antes de entrar a Play Mode. Prueba 25, 75 y 150 ms de retardo por trayecto, con 2 % de pérdida, y registra cada caso por separado. Como referencia, los retardos solicitados en QA-11 son 50, 150 y 300 ms de ida y vuelta. Anota cualquier congelación, salto visible o desconexión. [Unity Transport en NGO 1.15](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@1.15/api/Unity.Netcode.Transports.UTP.UnityTransport.html)

### Medir la diferencia máxima

Cada proceso escribe su posición renderizada con hora UTC en `Builds/M8-02`. Cierra ambos antes de leer los archivos y conserva una copia de cada corrida si vas a repetirla. Desde PowerShell en la raíz del proyecto, compara 60 segundos de la primera conexión. El cálculo interpola las muestras del anfitrión al instante de cada muestra del invitado. La métrica incluye el retraso visible de la interpolación y requiere los dos procesos en el mismo equipo.

```powershell
$anfitrion = @(Import-Csv Builds/M8-02/balsa-anfitrion.csv | Where-Object connection -eq 1)
$invitado = @(Import-Csv Builds/M8-02/balsa-invitado.csv | Where-Object connection -eq 1)
if (!$anfitrion.Count -or !$invitado.Count) { throw 'Faltan muestras de la conexión 1.' }
$inicio = [math]::Max([long]$anfitrion[0].utcTicks, [long]$invitado[0].utcTicks) + 10000000L
$fin = $inicio + 600000000L
if ([long]$anfitrion[-1].utcTicks -lt $fin -or [long]$invitado[-1].utcTicks -lt $fin) {
    throw 'Faltan 60 segundos en común tras el primer segundo de conexión.'
}
$indice = 0
$maximo = 0.0
$muestras = 0
foreach ($muestra in $invitado) {
    $hora = [long]$muestra.utcTicks
    if ($hora -lt $inicio -or $hora -gt $fin) { continue }
    while ([long]$anfitrion[$indice + 1].utcTicks -lt $hora) { $indice++ }
    $a = $anfitrion[$indice]
    $b = $anfitrion[$indice + 1]
    $fraccion = ($hora - [long]$a.utcTicks) / ([long]$b.utcTicks - [long]$a.utcTicks)
    $suma = 0.0
    foreach ($eje in 'x', 'y', 'z') {
        $estimada = [double]$a.$eje + $fraccion * ([double]$b.$eje - [double]$a.$eje)
        $suma += ([double]$muestra.$eje - $estimada) * ([double]$muestra.$eje - $estimada)
    }
    $maximo = [math]::Max($maximo, [math]::Sqrt($suma))
    $muestras++
}
'60 s, {0} muestras, diferencia máxima {1:F3} m' -f $muestras, $maximo
```

### Frecuencias y presupuesto

- El tick de 30 Hz y los comandos acumulativos por `ServerRpc` no confiable siguen [Arquitectura §14](10-arquitectura.md#14-online-ngo-1x).
- **decisión provisional, pendiente de playtest** · Posición y rotación interpoladas con deltas no confiables de hasta 30 Hz. Umbrales de 2 cm y 0,5°, quaternion comprimido y escala fija. Un delta completo de pose contiene aproximadamente 16 B de coordenadas y rotación, hasta 480 B/s por invitado, más cabeceras y sincronizaciones completas de NGO.
- **decisión provisional, pendiente de playtest** · Velocidad lineal fiable de hasta 10 Hz, 12 B por cambio de al menos 0,05 m/s, hasta 120 B/s por invitado más cabeceras. Las cuatro cámaras, el escudo y el hundimiento ocupan un byte fiable al cambiar. El gas pertenece al avatar.
- **decisión provisional, pendiente de playtest** · El comando y su secuencia ocupan 29 B de campos serializados por muestra, hasta 870 B/s por invitado más cabeceras. El anfitrión limpia la entrada mantenida tras 0,5 s sin paquetes y conserva los contadores de pulsaciones. Estas cifras son estimaciones de los campos, sin medición de tráfico.

### Resultado en el editor

En Play Mode, dos participantes NGO en un mismo proceso se conectaron por UDP local durante 60,01 s. En 2.980 muestras del mismo frame, se registraron 0,543 m de diferencia máxima de posición y 5,04° de diferencia angular máxima. La réplica se desplazó hasta 7,67 m y recibió una velocidad máxima de 2,20 m/s. La prueba comprobó que el invitado mantuvo el Rigidbody cinemático, que su comando llegó al anfitrión y que la réplica recibió pinchazos, hundimiento y reinflado. También comprobó la reconexión con el simulador del invitado configurado a 75 ms y 2 % de pérdida. Pasaron las ocho pruebas EditMode de comandos y las nueve PlayMode de cámaras de aire.

**decisión provisional, pendiente de playtest** · La prueba de integración exige una diferencia máxima inferior a 1 m durante el movimiento de referencia sin latencia simulada. Queda pendiente medir y observar ambos procesos con un build de Windows de la misma revisión.
