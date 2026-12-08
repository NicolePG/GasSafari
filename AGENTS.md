# Gas Safari — instrucciones para agentes

Gas Safari es un juego 3D cooperativo de físicas en Unity 2022.3.62f2 LTS con URP. De 1 a 4 jugadores eligen entre Alex, Marty, Melman, Gloria y Rey Julien e impulsan una misma balsa con pedos. La entrega del juego completo es el 8 de diciembre de 2026 e incluye 31 niveles, 8 modos, cooperativo local y en línea, y bots para jugar en solitario.

## Documentación y alcance

- Usa [CLAUDE.md](CLAUDE.md) para las reglas del proyecto, [SETUP.md](SETUP.md) para la instalación y [el backlog](docs/12-backlog.md) para el orden y estado de las tareas.
- Busca por encabezado y lee solo las secciones pertinentes de `docs/`. Los documentos son la fuente de verdad para diseño y balance. Si falta un dato de diseño, pregunta antes de decidirlo.
- Si el usuario pide explícitamente decidir con un valor provisional, esa instrucción prevalece sobre la regla de preguntar.
- Estado al 7 de diciembre de 2026 (PV-80): M0–M8 y M10 hechos salvo M8-02 (PARCIAL: falta la confirmación visual en dos ventanas), M9-04/M9-05 (playtest del equipo), M9-09 (PARCIAL: solape de mallas entre animales vecinos) y M10-06 (trailer). La auditoría de cierre y la guía para quien no programó el juego están en [docs/17](docs/17-guia-del-juego.md). Consulta siempre el backlog para conocer el estado actual.

## Procedimiento para la siguiente tarea

Equivalente a [`/next-task`](.claude/skills/next-task/SKILL.md) para agentes que trabajan fuera de Claude Code.

1. Sigue las comprobaciones de inicio de «Trabajo con otro agente».
2. Recorre en orden las líneas que empiecen con `- [ ]` en `docs/12-backlog.md`. Salta las marcadas como **BLOQUEADO** o **(TÚ)** y las tareas **PRE-xx** que dependan del usuario. Si una tarea dice **(TÚ)**, indica al usuario qué debe hacer, cita la sección de referencia y déjala sin marcar.
3. Localiza por encabezado las referencias de la tarea y lee solo esos bloques. Lee las instrucciones de la skill indicada en `.claude/skills/` y, si vas a tocar C#, aplica también el procedimiento de C# de esta guía.
4. Antes de escribir código, presenta el plan en 3–5 viñetas y enumera los archivos que crearás o modificarás. Si la tarea es grande o ambigua, espera confirmación.
5. Implementa una sola tarea. En Unity, agrupa operaciones con `batch_execute` y habilita grupos de herramientas adicionales solo cuando la tarea los requiera.
6. Aplica la verificación corta de `qa-check`: consola sin errores, 30 segundos en Play Mode en la escena afectada y pruebas relacionadas.
7. Marca la tarea completada con `- [x]` y añade `· hecho AAAA-MM-DD`. Si queda bloqueada, conserva `- [ ]` y añade `BLOQUEADO: motivo` al final de la línea.
8. Sigue el cierre de «Trabajo con otro agente». Entrega solo la lista de archivos cambiados y dos líneas de resumen que indiquen qué se hizo, cómo se verificó y qué sigue.

## Procedimiento de C# en Unity 2022.3

Aplica estas instrucciones de [`unity-csharp-2022`](.claude/skills/unity-csharp-2022/SKILL.md) antes de crear o editar scripts C#, paquetes o configuración de Unity.

1. Comprueba la compatibilidad con Unity 2022.3.62f2 LTS y C# 9 como máximo. Evita `required`, constructores primarios en clases y expresiones de colección `[...]`.
   - Rigidbody usa `velocity`, `angularVelocity`, `drag` y `angularDrag`. No uses `linearVelocity`, `linearDamping` ni `angularDamping`.
   - Cinemachine 2.x usa `CinemachineVirtualCamera`, `CinemachineTargetGroup` y `CinemachineImpulseSource`. No uses `CinemachineCamera` de 3.x.
   - Netcode for GameObjects 1.x usa `NetworkBehaviour`, `NetworkVariable<T>` y `[ServerRpc]` / `[ClientRpc]`, con los sufijos `ServerRpc` / `ClientRpc`. Evita APIs exclusivas de NGO 2.x como Distributed Authority.
   - Usa el nuevo Input System con `PlayerInput`, `PlayerInputManager` e `InputAction.CallbackContext`. Para pools, usa `UnityEngine.Pool.ObjectPool<T>`.
2. Escribe código propio solo en `Assets/_Project/`. Coloca los scripts en `Assets/_Project/Scripts/<Carpeta>/`, un archivo por clase y namespace `GasSafari.<Carpeta>`. Da a cada script una responsabilidad y divídelo si supera aproximadamente las 200 líneas.
3. Prioriza referencias `[SerializeField] private` y expón el estado con propiedades de solo lectura. Usa `FindFirstObjectByType<T>()` o `FindObjectsByType<T>(FindObjectsSortMode.None)` solo en la inicialización. Cachea componentes en `Awake`, suscribe eventos en `OnEnable` y desuscríbelos en `OnDisable`.
4. Ejecuta la física solo en `FixedUpdate`. Lee la entrada solo por `IPlayerCommandSource`, sin consultar Input System desde la lógica del avatar. Evita `GetComponent`, búsquedas `Find`, LINQ, `new` de clases y concatenación de cadenas en `Update` y `FixedUpdate`. Solo `TimeController` cambia `Time.timeScale`.
5. Guarda los valores de balance documentados en ScriptableObjects de `Assets/_Project/Data/`. Comenta solo cuando el motivo de una decisión no sea obvio. Evita código comentado y llamadas sueltas a `Debug.Log`. Usa `[Conditional("UNITY_EDITOR")]` para los logs de depuración.
6. Al terminar, usa `read_console` para revisar errores y advertencias de tus cambios. Corrige los errores antes de responder y aplica el formato de cierre de la tarea.

## Herramientas, idioma y recursos

- Para operar Unity, usa exclusivamente las herramientas del servidor `unityGasSafari`. Para configurar el proyecto, sigue la guía de MCP for Unity y la sección «Paquetes» de `docs/10-arquitectura.md`. Evita plugins y skills que dependan de Unity 6.
- Pide permiso antes de usar `execute_code`, `manage_build`, generar recursos con IA o importar desde Sketchfab. No subas capturas a Git.
- No leas `Library/`, `Temp/`, `Logs/`, `obj/`, `UserSettings/` ni archivos `.meta`. Para errores, filtra con `read_console` y evita leer el `Editor.log` completo.
- Escribe los textos del juego en español latino neutro. Usa «tú» para un jugador y «ustedes» para el equipo. Evita «vosotros» y sus formas.
- El proyecto con personajes y nombres de Madagascar es no comercial. No uses modelos, audios ni frases extraídos de las películas. Registra créditos y licencias de recursos externos en `Assets/_Project/CREDITS.md`.

## Trabajo con otro agente

- Trabaja con un solo agente a la vez sobre el repo. Antes de empezar, ejecuta `git pull` y revisa `git log --oneline -20`.
- Añade explícitamente solo los archivos que tú cambiaste. Nunca uses `git add -A` ni `git add .`. No subas `Library/`, `Temp/`, `Logs/`, otros archivos generados, capturas ni archivos de más de 50 MB.
- Excluye del commit los cambios en `EditorSettings.asset`, `GasSafari_URP.asset`, los archivos `*_StarShot.playable` y las escenas N01, N06, N13 y N20 cuando sean solo ruido de serialización de las pruebas.
- Al terminar una tarea, haz commit con el formato `<ID>: <tarea>`. Antes de cada push, ejecuta `git pull --rebase --autostash`. Haz push a `origin main` y comprueba que `git status` esté limpio.
- Si queda trabajo a medias, deja la tarea sin marcar y anota en el backlog qué quedó pendiente y el motivo del bloqueo, si lo hay.
