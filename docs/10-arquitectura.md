# 10 · Arquitectura técnica (Unity 2022.3.62f2)

## 1. Paquetes

| Paquete | Restricción | Uso |
|---|---|---|
| Universal RP (`com.unity.render-pipelines.universal`) 14.x + Shader Graph | La que trae 2022.3 | Render, shaders toon y agua |
| Input System (`com.unity.inputsystem`) | Última para 2022.3 | Controles, PlayerInputManager, rebinding |
| Cinemachine (`com.unity.cinemachine`) | **2.x** (2.10) | Cámara. No instalar 3.x |
| Splines (`com.unity.splines`) | 2.x | Cauce y corriente |
| ProBuilder (`com.unity.probuilder`) | 5.x | Greybox y canales |
| TextMeshPro | Incluido | Textos |
| Timeline (`com.unity.timeline`) | Incluido | Viñetas y jefes con secuencia |
| Test Framework (`com.unity.test-framework`) | Incluido | Pruebas |
| Netcode for GameObjects (`com.unity.netcode.gameobjects`) | **1.x**. La 2.x requiere Unity 6 | Online |
| Unity Transport | La que pida NGO | Online |
| Authentication, Relay, Lobby (UGS) | Últimas compatibles con 2022.3 | Salas online sin servidor propio |
| glTFast (`com.unity.cloud.gltfast`) | Opcional | Solo si algún modelo llega en GLB |

Configuración del proyecto: Active Input Handling = Input System Package (New). Color Space Linear. URP Asset con Depth Texture y Opaque Texture activados. Fixed Timestep 0.02. Default Solver Iterations 8.

## 2. Carpetas

```
Assets/_Project/
├── Art/ Characters/<Nombre>/  Characters/_Shared/  Environment/{W1..W6,Shared}/  Props/  PowerUps/  UI/  Materials/  Shaders/  VFX/
├── Audio/ SFX/  Music/  Voices/  Mixer/
├── Data/ Balance/  Characters/  Abilities/  Levels/  Worlds/  Hazards/  PowerUps/  Sounds/  Music/
│         Cosmetics/  Modes/  Modifiers/  Achievements/  Difficulty/  Endless/
├── Prefabs/ Raft/  Characters/  Hazards/  PowerUps/  Level/  UI/  VFX/  Endless/  Services/
├── Scenes/ Juego/ (00_Boot, 01_Titulo, Niveles/, Fiesta/, Infinito/)  Pruebas/ (TEST_*)  — ver Scenes/LEEME.md
├── Scripts/ Core/ Input/ Raft/ Characters/ Abilities/ Team/ Hazards/ PowerUps/ Level/ Modes/
│            Bots/ Progression/ Save/ UI/ Audio/ VFX/ Online/ QA/ Utils/ Editor/
│            (el código de red está en Online/; Net/ quedó vacía)
├── Settings/ (URP assets, GasSafariControls.inputactions, volúmenes)
├── Tests/ EditMode/  PlayMode/
└── CREDITS.md
```
Ensamblados (asmdef): `GasSafari.Runtime` (Scripts), `GasSafari.Tests.EditMode`, `GasSafari.Tests.PlayMode`.

## 3. Escenas

| Escena (`Scenes/Juego/`) | Contenido |
|---|---|
| 00_Boot | Prefab `GameServices` (persistente) y carga el título |
| 01_Titulo | Título con escena 3D animada; el menú principal, modos, selección de personajes, mapa de mundos, Tienda, Logros, Opciones y la carga son paneles de `MenuApp` y `SceneLoader` (no hay escenas 02-05 separadas) |
| Niveles/N00_T0_PiscinaZoo ... N30_W6-5_CoronaRey | Los 31 niveles, numerados en orden de juego (`N<índice>_<ID>_<Nombre>`; nombres exactos en docs/04) |
| Fiesta/ | Una escena por minijuego (BalsaGol, ReyBalsa, PescaMangos, CarreraBurbujas, CocoCaliente, BalsaChocona, RelevoPedos, TiroCoco); las arma `Gas Safari/Setup/Crear minijuegos de Fiesta (M7)` (`PartyArenaBuilder`). Cada una tiene un controlador que hereda de `PartyGameBase` (`Scripts/Modes/Party`: participantes y bots de relleno, cuenta 3-2-1, tiempo, puntaje, puestos y puntos de la Fiesta en `PartyCup`, HUD `PartyHud`) y es el objetivo de los bots (`IBotGoal` en `BotBrain.Goal`). Datos en `Data/Party/Party_<id>.asset` y `ModesConfig.partyGames` |
| Infinito/ | `Infinito.unity`: Infinito y Desafío Diario (el río lo arma `EndlessTrack` en tiempo de juego) |

| Escena (`Scenes/Pruebas/`) | Contenido |
|---|---|
| TEST_LevelTemplate | Plantilla: LevelManager, StartGate, FinishGate, cámara, agua, luz, HUD, Volume. De aquí salen los niveles |
| TEST_Sandbox_Raft, TEST_Sandbox_Hazards | Pruebas de física y obstáculos |

Solo las escenas de `Juego/` están en Build Settings (00_Boot primero). Las de `Pruebas/` se abren por ruta desde el editor y las pruebas. Detalle en `Assets/_Project/Scenes/LEEME.md`.

Arranque desde cualquier escena en el editor: `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` instancia `GameServices` desde `Resources/` si no existe.

## 4. Servicios persistentes (`GameServices`, DontDestroyOnLoad)

| Servicio | Responsabilidad |
|---|---|
| `Services` | Registro estático de acceso: `Services.Save`, `Services.Audio`, etc. Se llena en Boot |
| `GameSession` | Modo, dificultad, modificadores, nivel actual, `List<PlayerSlot>` (índice, dispositivo, personaje, esBot, color, cosméticos, esRemoto) |
| `SceneLoader` | Carga asíncrona con 99_Loading; en online usa el SceneManager de NGO |
| `InputHub` | `PlayerInputManager`; unión y salida de jugadores; asigna dispositivos |
| `SaveSystem` | JSON en `persistentDataPath/save.json`, escritura atómica, copia `.bak`, campo `version` |
| `ProgressionService` | Estrellas, mangos, frijolitos, desbloqueos de mundos, modos y modificadores |
| `AchievementService` | Escucha `GameEvents` y desbloquea logros |
| `StatsService` | Estadísticas acumuladas |
| `CosmeticsService` | Compras y equipamiento |
| `AudioDirector` / `MusicDirector` | Pool de SFX, música por capas y crossfade |
| `VfxPool` | Pool de partículas por ID |
| `TimeController` | Cámara lenta: ajusta `Time.timeScale` y `Time.fixedDeltaTime = 0.02f * timeScale`; restaura al terminar |
| `NetSession` | NetworkManager, Relay, Lobby, autenticación anónima |

## 5. Sistemas del nivel

| Componente | Responsabilidad |
|---|---|
| `LevelManager` | Máquina de estados: `Intro → Countdown → Running → Respawning → Finished → Results` (+ Pausa superpuesta). Referencia su `LevelData` |
| `RaftSpawner` | Crea la balsa y un `PlayerAvatar` por `PlayerSlot` en las posiciones iniciales (docs/02 §2) |
| `CheckpointSystem` | Lista ordenada de `Checkpoint`; guarda estado; reaparición; filtra `familiarOnly` / `hardKeep` según dificultad |
| `LevelTimer` | Cronómetro y penalizaciones |
| `FlowSpline` | `SplineContainer` del cauce: ancho, curva de intensidad de corriente, consulta `GetFlow(pos) → (dir, accel)` con caché por tramo |
| `GasWindZone` | Viento por ráfagas con aviso |
| `WaterSurface` | `GetHeight(x, z)`: raycast hacia abajo contra la capa Water (mallas de agua de cada tramo, solo para consultas). En toboganes, espirales y cascadas la malla de agua sigue la rampa y `FlowSpline` da la dirección. Fuera de un tramo devuelve el nivel base del nivel. La usan `RaftBuoyancy` y el nado |
| `TutorialStep` / `TutorialDirector` | T-0: lecciones con condición, cartel y barrera de burbujas (docs/07 §8) |
| `Anchor` | Punto enganchable por Melman |
| `StartGate`, `FinishGate`, `MangoSpot`, `TeamRaceSpawn` | Marcadores del nivel |
| `LevelMirror` | Aplica espejo (modo Espejo) |
| `GhostRecorder` / `GhostPlayer` | Contrarreloj |
| `ResultsBuilder` | Junta tiempo, estrellas, premios y repetición "¿Quién fue?" (buffer circular de 5 s con poses de la balsa) |

## 6. Balsa y personajes

| Componente | Responsabilidad |
|---|---|
| `RaftController` | Rigidbody (Interpolate, ContinuousDynamic), masa total, centro de masa, punto de entrada de fuerzas `ApplyThrust(fuerza, punto, modo)` |
| `RaftBuoyancy` | 4 puntos de flotación, arrastre agua/aire, estado `IsAirborne` |
| `RaftChambers` | Estado de las 4 cámaras, `PopChamberAt(punto)`, `Repair(i)`, escudo de coco, evento de hundimiento |
| `RaftFlowReceiver` | Aplica corriente y viento (`ForceMode.Acceleration`), multiplicadores de Gloria y modificadores |
| `RaftStateMonitor` | Detecta vuelco, hundimiento y aterrizajes torcidos |
| `PlayerAvatar` | Raíz del animal: `PlayerSlot`, `CharacterData`, fuente de comandos, máquina de estados del avatar |
| `AvatarStateMachine` | `Seated, Charging, Grabbing, AbilityCast, Falling, Swimming, Climbing, Respawning` |
| `PlayerSeat` | Ángulo en el borde, `WorldPoint`, separación mínima |
| `GasTank` | Gas, recarga, eventos |
| `FartThruster` | Toque, ráfaga y cargado; pide multiplicador al `SyncDetector`; aplica fuerza vía `RaftController` |
| `AbilityRunner` | Recarga y activación del `AbilityBase` del personaje |
| `PassiveBase` + `AlexShowPassive`, `MelmanMedkitPassive`, `GloriaHeavyPassive`, `JulienMagnetPassive` (Marty: solo datos) | Pasivas |
| `FartJuice` | Animación procedural de pedos (aplastar/estirar, inflado) |
| `CharacterAnimator` | Traduce estados a parámetros del Animator |

Los animales sentados son hijos de la balsa, sin Rigidbody propio (o kinematic). Al caer al agua pasan a tener Rigidbody dinámico y capa `CharacterInWater`.

## 7. Equipo

`SyncDetector` (grupos de sync y multiplicadores, docs/02 §5), `TeamMeter`, `SuperFartController`, `PingSystem`, `AbilitySynergySystem` (docs/03, Sinergias).

## 8. Entrada (clave para bots y red)

- Asset `Settings/GasSafariControls.inputactions`. Mapa `Player`: Move (Vector2), Aim (Vector2), Fart (Button), Hold (Button), Ability (Button), Grab (Button), SuperLeft (LB), SuperRight (RB) (en teclado R activa ambas), Ping (Vector2, cruceta), Jump (Button), Pause (Button). Mapa `UI` estándar.
- Toda fuente de control implementa `IPlayerCommandSource` y produce un `PlayerCommand` por frame:

```csharp
public struct PlayerCommand : INetworkSerializable
{
    public float SeatMove;      // -1..1
    public float Aim;           // -1..1
    public bool FartHeld, HoldHeld, AbilityHeld, GrabHeld, SuperHeld;
    public byte FartPresses, AbilityPresses, JumpPresses; // contadores: no se pierden pulsaciones en red
    public PingType Ping;
    public Vector2 Swim;
    // NetworkSerialize(...) serializa todos los campos
}
```
- Implementaciones: `HumanCommandSource` (PlayerInput), `BotCommandSource` (BotBrain), `RemoteCommandSource` (llega por red). La lógica del avatar nunca lee el Input System directamente.

## 9. Datos (ScriptableObjects)

| SO | Campos principales |
|---|---|
| `BalanceConfig` | Toda la tabla de docs/02 §14 |
| `DifficultyData` | syncWindow, regenMultiplier, chamberDamageSpeed, respawnPenalty, hazardSpeed, autoRespawnTime, checkpointFilter |
| `CharacterData` | id, nombre, prefab, gasCapacity, puffImpulse, blastForce, regenPerSecond, regenDelay, weight, height, ability (AbilityBase), passive, sfxSet, overrideController, icono, color de UI |
| `AbilityBase` (abstracto) | id, cooldown, icono, sonido, `Activate(AbilityContext)`, `CanActivate(AbilityContext)` |
| `LevelData` | id (W2-3), sceneName, world, goldTime, silverTime, mangoCount=3, musicId, mechanicText, raceCompatible, ordenEnMundo |
| `WorldData` | id, nombre, paleta, música, requisito de desbloqueo, niveles |
| `HazardConfig` | id, parámetros (docs/05), sonido de aviso, tiempo de aviso |
| `PowerUpData` | id, efecto, duración, sonido, vfx |
| `SoundDef` / `MusicTrack` | docs/08 |
| `CosmeticData` | id, categoría, precio, prefab o color, condición de desbloqueo |
| `GameModeData` | id, requisito, escena(s), reglas |
| `ModifierData` | id, efecto, requisito de estrellas |
| `AchievementData` | id, nombre, condición (tipo + valor) |
| `EndlessChunkData` | prefab, mundo, dificultad 1-5, largo |

## 10. Eventos (`GameEvents`, eventos estáticos de C#)

OnFart(avatar, tipo, impulso) · OnSync(cantidad, mult) · OnTeamMeterChanged(valor) · OnSuperFart(potencia) · OnChamberPopped(i) · OnChamberRepaired(i) · OnRaftSunk · OnPlayerFell(avatar) · OnPlayerRescued(rescatado, rescatador) · OnCheckpoint(i) · OnRespawn · OnPowerUp(avatar, id) · OnMango(i) · OnAbilityUsed(avatar, id) · OnSynergy(id) · OnHazardWarning(hazard) · OnPing(avatar, tipo) · OnGasEmpty(avatar) · OnLevelFinished(resultado).

Regla: suscribirse en `OnEnable` y desuscribirse en `OnDisable`. `GameEvents.ClearAll()` al descargar un nivel.

## 11. Física

| Capa | Choca con |
|---|---|
| Raft | Environment, Hazard, Raft, CharacterInWater, Trigger, PowerUp |
| Character (sentado) | Trigger, PowerUp |
| CharacterInWater | Environment, Raft, Hazard, Trigger |
| Environment | Raft, CharacterInWater |
| Hazard | Raft, CharacterInWater |
| Trigger | Raft, Character, CharacterInWater |
| PowerUp | Raft, Character |
| Water | Nada (solo consultas) |
| Ghost | Nada |

Las etiquetas Fragile, Heavy, Fauna, Burnable y Anchor se implementan con un `[Flags] enum HazardTag` en un componente, no con los Tags de Unity (un objeto puede tener varias).

## 12. Pools
`UnityEngine.Pool.ObjectPool<T>` para VFX, SFX, power-ups, proyectiles y tramos de Infinito. Cero `Instantiate` durante `Running`.

## 13. Guardado (ejemplo)

```json
{
  "version": 1,
  "frijolitos": 340,
  "levels": { "W1-1": { "best": 172.4, "stars": 3, "mangos": 7 } },
  "cosmetics": { "owned": ["hat_pirate"], "equipped": { "p1": { "hat": "hat_pirate", "gas": "gas_rainbow" } }, "raft": "raft_orange" },
  "achievements": ["first_fart", "duet"],
  "stats": { "farts": 1520, "sync2": 80, "sync3": 22, "sync4": 9, "superFarts": 6, "falls": 41, "rescues": 12, "sinks": 15, "meters": 18234, "playSeconds": 9021 },
  "daily": { "lastDate": "20261105", "streak": 3, "best": 412.8 },
  "settings": { "volMaster": 0.8, "shake": true, "textScale": 1.0, "colorblind": false, "difficulty": "Normal" }
}
```
`mangos` es una máscara de bits (3 bits por nivel). Escritura: archivo temporal → reemplazo atómico → copia `.bak`. Si el JSON falla, cargar `.bak`.

## 14. Online (NGO 1.x)

- Anfitrión con autoridad: solo el anfitrión simula la física de la balsa. `NetworkRigidbody` deja la balsa kinematic en clientes; `NetworkTransform` con interpolación.
- Cada cliente envía su `PlayerCommand` en cada tick de red con `ServerRpc` no confiable. Las pulsaciones viajan como contadores. Historia usa 50 Hz y `ServerBufferSec = 0` en el invitado (**decisión provisional, pendiente de playtest**). Los cambios de estado del nivel conservan 10 Hz.
- Sincronía calculada en el anfitrión con la hora de recepción menos la mitad del RTT del cliente.
- Estado visual replicado: ángulo de asiento (`NetworkVariable<float>`), estado del avatar (`NetworkVariable<byte>`), gas (`NetworkVariable<byte>` 0-255).
- Escenas con `NetworkManager.SceneManager`. Relay: hasta 3 conexiones (sala de 4 cupos, `NetRoomLobby.Capacity`) en cooperativo y en Carrera por Equipos online, que es 2 vs 2 (M8-06; el diseño original pedía 7 conexiones y 4 vs 4). Lobby con código de 6 caracteres. Autenticación anónima de UGS.
- Si un jugador se desconecta, su animal pasa a bot.
- Requiere vincular el proyecto a Unity Gaming Services (Project Settings > Services).

## 15. Bots (`BotBrain` → `BotCommandSource`)

- Percepción cada 0.1 s: punto objetivo en la `FlowSpline` 2 s adelante, SphereCast de 8 m hacia adelante para peligros, gas propio, estado del equipo.
- Navegación: calcula el rumbo deseado; los bots ocupan asientos traseros y usan toques para corregir el ángulo y ráfagas en rectas.
- Gas: en recta solo ráfagas (de `blastStartGas` a `blastStopGas`); los toques de corrección van espaciados más que `regenDelay` para que el gas recargue (con toques cada 0.5 s los bots vivían sin gas). No disparan si la balsa pasa de `maxTilt` y la inclinación sigue subiendo (`tiltRiseRate`); una inclinación quieta, como dos cámaras reventadas de un lado, no los bloquea.
- Sincronía: cuando un humano inicia un pedo y el bot tiene 20 de gas o más, dispara tras 0.05-0.15 s con probabilidad 0.9 / 0.75 / 0.6 (Familiar / Normal / Amistades Rotas).
- Habilidades: Alex ruge si hay `Fragile` o `Fauna` en el cono; Marty galopa antes de rampas y abismos; Melman engancha si hay ancla y curva cerrada, o rescata a un caído; Gloria hace Panzazo si el giro supera 90°/s o está en un remolino; Julien activa la Fiesta con 2 o más jugadores y el medidor por debajo de 80. Las marcas `BotHint` que lo permiten las pone `BotHintPass` al cerrar cada nivel (`GreyboxLevel.Finish`; menú `Gas Safari/Dev/Agregar marcas BotHint que faltan`): Ramp 4 m antes de cada subida del cauce (más de 4.5° sostenidos 4 m que suben 0.8 m o más), Drop 4 m antes de cada abismo H22 (borde de su trigger) y Whirlpool sobre cada remolino H09 con su radio; no duplica una marca Ramp o Drop que el builder ya puso entre 20 m antes y 10 m después.
- Se agarran ante avisos de fosas, murciélagos o golpes. Ante el aviso del cocodrilo gigante (H23) no se agarran: mientras los persigue, las ráfagas valen también en curva ("no detenerse"). Ante el aviso de un remolino, pinchos o una red, si su rumbo pasa a menos de radio + 3 m del obstáculo, lo rodean por el lado más corto hasta dejarlo atrás (provisional, pendiente de playtest). Pulsan el Súper Pedo apenas se abre la ventana (un humano la abre); única excepción: en una marca `BotHint` tipo `SuperFart` (despegue de un abismo que lo exige) lo pulsan solos con el medidor lleno. Responden a los pings "¡Ahora!" y "Espera". Una tripulación solo de bots (sin humanos a bordo) que lleva `stuckRestartSeconds` (25 s) con la balsa detenida en carrera, encajada contra una pared u obstáculo, pide el reinicio al checkpoint como lo haría un jugador desde la pausa (docs/02 §10); con un humano a bordo no lo hacen.

## 16. Presupuestos de rendimiento

| Métrica | Límite |
|---|---|
| FPS | 60 a 1080p en GTX 1050 Ti / RX 560 |
| CPU por frame | ≤ 12 ms |
| Física | ≤ 3 ms |
| Asignación de memoria (GC) en `Running` | 0 B por frame |
| Triángulos en pantalla | ≤ 500k |
| Texturas | ≤ 2048, atlas para props |
| Partículas activas | ≤ 300 |
| Voces de audio | ≤ 32 |
| Lightmaps por nivel | ≤ 4 de 1024 |

## 17. Convenciones
Detalle en la skill `unity-csharp-2022`. Nombres: clases PascalCase, campos privados `camelCase` con `[SerializeField]`, constantes `UPPER_CASE`, un archivo por clase, namespace `GasSafari.<Carpeta>`.
