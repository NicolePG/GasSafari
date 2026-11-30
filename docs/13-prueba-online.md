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
