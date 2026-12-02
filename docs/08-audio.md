# 08 · Audio

## 1. Mezclador (AudioMixer `GasSafariMixer`)

```
Master
├── Music      (ducking -6 dB cuando suena un evento grande)
├── SFX
│   ├── Farts
│   ├── World  (agua, obstáculos, ambiente)
│   └── Hazards
├── Voices
└── UI
```
Parámetros expuestos: `vol_master`, `vol_music`, `vol_sfx`, `vol_voices`, `vol_ui` (en dB, de -80 a 0). Snapshots: `Normal`, `Pausa` (música filtrada pasa-bajos), `SlowMo` (pitch 0.6 y reverb).

### Ajuste de mezcla de M9-02

Valores de mezcla como decisión provisional, pendiente de playtest. La tabla indica el ajuste de cada bus con su control de Opciones al máximo. Los ajustes se suman en los buses descendientes.

| Bus | Ajuste |
|---|---:|
| Master | −10 dB |
| MusicPlayback, bajo Music | −10 dB |
| SFX, con World y Hazards | −3 dB |
| Farts, bajo SFX | −4 dB adicionales |
| Voices | −6 dB |
| UI | −6 dB |

- El ducking baja MusicPlayback otros 6 dB. El ataque dura 50 ms y la recuperación, 280 ms. Lo activan la sincronía x4 (0,65 s), el Súper Pedo (1,3 s), la meta (1,5 s), el hundimiento (0,9 s) y los golpes de barril, grúa, géiser o roca (0,85 s).
- La transición de snapshot dura 120 ms. Pausa filtra la música a 1.200 Hz. SlowMo lleva el pitch de SFX a 0,6 y deja su reverberación en −9 dB de mezcla húmeda. La música conserva el tempo para las pistas rítmicas.
- Los cinco controles aplican `20 × log10(valor)` sobre su ajuste. En cero, el bus pasa a −80 dB. El límite de cuatro pedos se comparte entre ambos pools y el +3 dB de sincronía también se aplica al inicio de una ráfaga.

La prueba de salida estéreo con 20 fuentes de efectos y dos capas de música, todos los controles al máximo y un pedo a +3 dB, registró un pico de −4,76 dBFS durante 3 s. Se verificaron los 36 `SoundId` reproducibles. `None` queda reservado como ausencia de sonido.

## 2. Reglas de reproducción
- Todo pasa por `AudioDirector.Play(SoundId id, Vector3 pos)`: pool de 16 `AudioSource` 3D + 4 2D para UI.
- Variación: pitch aleatorio 0.9-1.15 y nunca el mismo clip dos veces seguidas del mismo `SoundId`.
- Límite de voces: máximo 4 pedos simultáneos; el pedo que completa un grupo de sync suena +3 dB.
- Voces de personaje (`CharacterVoice`, clips `voice_<pj>_<tipo>` del `SfxSet`): cada personaje tiene 3 s de enfriamiento entre voces y nunca dice dos a la vez. Cuándo suena cada una: §4 "Voces".
- Cada `SoundId` apunta a un `SoundDef` (SO): lista de clips, grupo del mixer, volumen, rango de pitch, 2D/3D, distancia máxima.

## 3. Importación
| Tipo | Load Type | Formato | Otros |
|---|---|---|---|
| SFX cortos (< 2 s) | Decompress On Load | Vorbis 70 % | Force To Mono |
| Loops (ráfaga, agua) | Compressed In Memory | Vorbis 60 % | Force To Mono |
| Música | Streaming | Vorbis 50 % | Estéreo, Preload off |

Ruta: `Assets/_Project/Audio/{SFX,Music,Voices}/`. Nombre: `<categoria>_<nombre>_<nn>.wav`.

## 4. Lista de efectos (IDs)

### Pedos (por personaje: alex, marty, melman, gloria, julien)
| ID | Clips | Nota |
|---|---|---|
| fart_puff_<pj> | 6 | 0.2-0.4 s |
| fart_blast_<pj> | 2 loops | se reproduce mientras dura la ráfaga |
| fart_charge_<pj> | 1 loop | sube de pitch con la carga |
| fart_mega_<pj> | 2 | cargado y Súper Pedo |
| fart_cough_<pj> | 2 | sin gas |
| fart_fire | 3 | variante con locoto (capa extra) |
| fart_bubble | 3 | variante con gaseosa |

### Habilidades y voces
| ID | Nota |
|---|---|
| ability_roar | Rugido de Alex (rugido caricaturesco propio) |
| ability_gallop | Galope de Marty (cascos + whoosh) |
| ability_neck | Estirón del cuello de Melman (elástico) |
| ability_bellyflop | Panzazo de Gloria (golpe + splash grande) |
| ability_party | Fiesta Real: 4 s de loop de fiesta |
| ability_repair | Botiquín de Melman (parche + inflado) |
| voice_<pj>_effort / fall / laugh / cheer | Sin palabras, grabadas por el equipo: 3 / 2 / 2 / 2 clips |

**Voces: cuándo suena cada una** (decisión provisional, pendiente de playtest; 2026-11-22). Con la variación normal de `AudioDirector` (pitch del `SoundDef`, 0.9-1.15) y nunca el mismo clip dos veces seguidas (`SoundDef.NextClip`):
- **effort**: al lanzar un pedo (toque, cargado o Súper Pedo) o empujar (al empezar una ráfaga).
- **fall**: al caer al agua o cuando se hunde la balsa (los que siguen a bordo). Ignora el enfriamiento y corta la voz que estuviera sonando.
- **laugh**: cuando otro animal cae al agua o falla un pedo (tose sin gas), con 30 % de probabilidad por animal para que no se ría todo el equipo a coro.
- **cheer**: en checkpoint, en cada sincronía (x2 a x4) y en la meta.
- El esfuerzo es la voz más frecuente: la risa y el festejo lo cortan aunque no hayan pasado los 3 s (el pedo que completa una sincronía hace esfuerzo y enseguida festeja).
- Un animal en el agua solo emite fall; no se esfuerza, ríe ni festeja desde ahí.
- Antes (M2-13 a PV-12) effort sonaba solo con el pedo cargado, el Súper Pedo y al subir a la balsa; laugh con sync x3-x4; cheer también con sinergias y logros. Ya no.

### Balsa y agua
raft_hit_soft, raft_hit_hard, raft_chamber_pop, raft_chamber_repair, raft_sink, raft_land_water, raft_bounce, raft_creak_loop, water_splash_small, water_splash_big, water_flow_loop, water_rapids_loop, water_waterfall_loop, swim_stroke, climb_aboard.

### Obstáculos
gate_open, gate_close, barrel_fuse, barrel_explode, crate_break, wind_gust, whirlpool_loop, spikes_hit, sand_stuck, vine_burn, log_spin_loop, fossa_rustle, fossa_attack, croc_wake, croc_bite, beat_click, geyser_warn, geyser_burst, rock_warn, rock_impact, bats_screech, crab_snip, coconut_whistle, crane_warn, crane_slam, tentacle_warn, tentacle_slam, giant_croc_roar, net_tangle.

### Power-ups y eventos
pickup_beans, pickup_locoto, pickup_mango, pickup_coconut, pickup_soda, pickup_onion, pickup_golden_mango, sync_2, sync_3, sync_4, superfart_ready, superfart_launch, checkpoint, countdown_beep, countdown_go, finish_fanfare, star_earn (x3 tonos), ping_now, ping_wait, ping_turn, ping_nogas.

### UI
ui_move, ui_select, ui_back, ui_locked, ui_buy, ui_achievement, ui_join, ui_ready.

## 5. Música

| ID | Uso | Estilo |
|---|---|---|
| mus_title | Título y menú | Tema principal alegre, 100 BPM |
| mus_select | Selección de personajes | Variación ligera del tema |
| mus_map | Mapa de mundos | Tema en acústico |
| mus_tutorial | T-0 | Tranquila |
| mus_w1 / mus_w1_boss | Mundo 1 | Funk urbano |
| mus_w2 / mus_w2_boss | Mundo 2 | Aventura marina |
| mus_w3 / mus_w3_boss | Mundo 3 | Percusión tropical; el jefe es la pista rítmica de 110 → 128 BPM |
| mus_w4 / mus_w4_boss | Mundo 4 | Tensión con tambores |
| mus_w5 / mus_w5_boss | Mundo 5 | Épica ligera |
| mus_w6 / mus_w6_boss | Mundo 6 | Fiesta electrónica |
| mus_party | Fiesta | Rápida, caótica |
| mus_results | Resultados | Corta, en loop |
| stinger_victory / stinger_fail | Meta / hundimiento | 2,80 s / 2,60 s (intervalo de diseño de 2 a 4 s) |

Las duraciones y envolventes de los dos stingers son una decisión provisional, pendiente de playtest. `Tools/Audio/extend_stingers.py` genera ambas versiones a partir de los originales seleccionados de Kenney (CC0), conservando sus nombres y sus referencias en `MusicLibrary`.

Música adaptativa simple: cada pista de mundo tiene 2 capas (base + intensidad). La capa de intensidad sube cuando la velocidad de la balsa supera 8 m/s o en jefes; transición de 1 s.

Implementación (M5-40): `MusicLibrary` (`Data/Audio`, armada por `Gas Safari/Setup/Crear biblioteca de música (M5-40)` con `<id>_base.ogg`, `<id>_intensity.ogg` y `<id>_beats.json`), `MusicDirector` en `GameServices` (`Services.Music`) y `LevelManager.Begin` lo arranca con `LevelData.musicId`/`isBoss`. Las dos capas arrancan en el mismo instante del reloj de audio; sube la intensidad por encima de 8 m/s y baja por debajo de 7 m/s (histéresis); hoy solo W2, jefe de W3, jefe de W4 y jefe de W6 tienen capa de intensidad (las demás pistas pasan la prueba de sincronía solo con la base). Sonidos añadidos con clips provisionales: `LightsOut` (wind_gust), `LightsOn` (star_earn), `RockWarn` y `RockImpact`.

## 6. De dónde sale cada sonido (y licencias)

| Fuente | Uso | Licencia / condición |
|---|---|---|
| Grabación propia (celular) | Todos los pedos y voces | Propio. Pedos con la boca, globo desinflándose, botella de plástico apretada, mano en la axila. Grabar 20-30 de cada tipo en lugar silencioso y elegir los mejores |
| jsfxr (sfxr.me) | UI, pickups, sync, checkpoint | Los sonidos generados son tuyos |
| Freesound (filtro CC0) | Agua, madera, golpes, ambiente | CC0: sin atribución obligatoria (anotarlo igual) |
| ElevenLabs Sound Effects | Efectos difíciles (rugido caricaturesco, tentáculos, géiser) | Plan gratis: uso no comercial y atribución "elevenlabs.io" en créditos |
| OpenGameArt (CC0 o CC-BY) | Música | CC-BY exige crédito |

Toda fuente se registra en `Assets/_Project/CREDITS.md` (archivo, autor, licencia, URL).

## 7. Edición
Audacity: recortar silencios, normalizar a -1 dB, fade de 5 ms al inicio y al final, exportar WAV 44.1 kHz 16 bits. Ráfagas en loop: recortar en cruce por cero.
