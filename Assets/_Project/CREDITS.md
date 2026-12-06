# Créditos y licencias

Registrar TODO asset externo antes de usarlo en el juego. Pasado desde `Tools/Export/CREDITS_pendiente.md` (M2-02, M2-12, M2-13).
Los efectos y pistas descartados en la selección (`Tools/Export/Audio/ELEGIR.md`) ya no están en el proyecto, aunque sus packs sigan listados. CC0 no exige atribución, pero se anota igual (docs/08 §6).

## Equipo

| Nombre | Rol |
|---|---|
| Fernando | — |
| Nicole | Desarrollo y diseño |

## Herramientas de producción

| Herramienta | Uso |
|---|---|
| Unity 2022.3 LTS, URP y TextMesh Pro | Motor, renderizado e interfaz |
| Blender 4.5 y Pillow | Modelos, animaciones, fondos, viñetas e interfaz (`Tools/Blender/`) |

## Modelos 3D

| Archivos | Autor | Licencia |
|---|---|---|
| `Art/Characters/`, `Art/Props/`, `Art/{Bosses,Cosmetics,Environment,Fauna,Hazards}/` | Modelos y animaciones producidos para Gas Safari con `Tools/Blender/` | Propio del proyecto |
| `Art/{Menu,Story,Tutorial,UI}/`, excepto iconos externos indicados abajo | Escenas, viñetas y arte de interfaz producidos para Gas Safari con `Tools/Blender/` | Propio del proyecto |

## Sonidos propios

| Archivos | Origen | Licencia |
|---|---|---|
| `Audio/SFX/Farts/**` | Síntesis propia (`Tools/Audio/fart_synth.py`) | Propio |
| Efectos marcados "síntesis propia" en `sources.json` | `Tools/Audio/build_sfx.py` | Propio |
| Capas `_intensity` que pasaron la prueba de sincronía y `mus_w3_boss_*` | `Tools/Audio/build_music.py` | Propio |
| `Audio/Voices/**` (menos `voice_julien_{cheer,fall,laugh}_05`, de Monkey Sounds) | Voz de Windows (System.Speech: Microsoft David / Zira) con tono y velocidad modificados (`Tools/Audio/voices.py`) | Aceptadas para esta entrega no comercial (decisión del 2026-12-05). Advertencia: son voces del sistema Windows y no se confirmaron las condiciones de redistribución de Microsoft; reemplazarlas antes de cualquier uso comercial |

## Packs externos (CC0)

Las variantes importadas y los nombres de los originales se cruzan en [`sources.json`](../../Tools/Export/Audio/sources.json).

| Recurso | Autor | Licencia | URL | Usado en |
|---|---|---|---|---|
| Input Prompts (v1.5, 25 iconos de Xbox Series, PlayStation Series y teclado; la licencia del pack está en `Art/UI/InputIcons/KENNEY_LICENSE.txt`) | Kenney (kenney.nl) | CC0 1.0 | https://kenney.nl/assets/input-prompts | `Art/UI/InputIcons/{Xbox,PlayStation,Keyboard}/*.png`, `Resources/InputIconSet.asset`: botones del cartel del tutorial (`TutorialCard`, `InputGlyphs.Icons`) |
| Impact Sounds | Kenney (kenney.nl) | CC0 1.0 | https://kenney.nl/assets/impact-sounds | ability_bellyflop.wav, ability_gallop.wav, climb_aboard.wav, crane_slam.wav, croc_bite.wav, raft_bounce.wav, raft_hit_hard.wav, raft_hit_soft.wav, raft_land_water.wav, sand_stuck.wav, spikes_hit.wav |
| Interface Sounds | Kenney (kenney.nl) | CC0 1.0 | https://kenney.nl/assets/interface-sounds (copia en https://opengameart.org/content/interface-sounds) | checkpoint.wav, ui_back.wav, ui_buy.wav, ui_join.wav, ui_locked.wav, ui_move.wav, ui_ready.wav, ui_select.wav |
| Music Jingles | Kenney (kenney.nl) | CC0 1.0 | https://kenney.nl/assets/music-jingles (copia en https://opengameart.org/content/85-short-music-jingles) | finish_fanfare.wav, ui_achievement.wav, `Audio/Music/stinger_victory_02.ogg` (2,800 s, original `jingles_HIT11.ogg`) y `Audio/Music/stinger_fail_03.ogg` (2,600 s, original `jingles_STEEL05.ogg`). Gas Safari adaptó los dos stingers con sustain y reverberación (`Tools/Audio/extend_stingers.py`). |
| 100 CC0 SFX | rubberduck (OpenGameArt) | CC0 | https://opengameart.org/content/100-cc0-sfx | ability_neck.wav, ability_repair.wav, barrel_explode.wav, crane_slam.wav, gate_close.wav, gate_open.wav |
| 100 CC0 SFX #2 | rubberduck (OpenGameArt) | CC0 | https://opengameart.org/content/100-cc0-sfx-2 | climb_aboard.wav, gate_open.wav |
| 30 CC0 SFX loops | rubberduck (OpenGameArt) | CC0 | https://opengameart.org/content/30-cc0-sfx-loops | crane_warn.wav, log_spin_loop.wav, water_flow_loop.wav |
| 40 CC0 water / splash / slime SFX | rubberduck (OpenGameArt) | CC0 | https://opengameart.org/content/40-cc0-water-splash-slime-sfx | ability_bellyflop.wav, croc_wake.wav, geyser_burst.wav, raft_land_water.wav, swim_stroke.wav, tentacle_slam.wav, tentacle_warn.wav, water_flow_loop.wav, water_rapids_loop.wav, water_splash_big.wav, water_splash_small.wav |
| 75 CC0 breaking / falling / hit sfx | rubberduck (OpenGameArt) | CC0 | https://opengameart.org/content/75-cc0-breaking-falling-hit-sfx | crate_break.wav, rock_impact.wav, rock_warn.wav, spikes_hit.wav |
| 8-bit - Unknown Planet | hydrogene (OpenGameArt) | CC0 | https://opengameart.org/content/8-bit-unknown-planet | mus_w4_base.ogg |
| 80 CC0 creature SFX | rubberduck (OpenGameArt) | CC0 | https://opengameart.org/content/80-cc0-creature-sfx | ability_roar.wav, croc_bite.wav, croc_wake.wav, fossa_attack.wav, giant_croc_roar.wav |
| 8bit Action Final Boss Battle | mintodog (OpenGameArt) | CC0 | https://opengameart.org/content/8bit-action-final-boss-battle | mus_w6_boss_base.ogg |
| Action Track | lushogames (OpenGameArt) | CC0 | https://opengameart.org/content/action-track | mus_w1_boss_base.ogg |
| Apple Cider | zane-little-music (OpenGameArt) | CC0 | https://opengameart.org/content/apple-cider | mus_results.ogg |
| Balance | loyalty-freak-music (OpenGameArt) | CC0 | https://opengameart.org/content/balance-0 | mus_tutorial.ogg |
| Battle Theme A | cynicmusic (OpenGameArt) | CC0 | https://opengameart.org/content/battle-theme-a | mus_w2_boss_base.ogg |
| Beach Stage | mintodog (OpenGameArt) | CC0 | https://opengameart.org/content/beach-stage | mus_w2_base.ogg |
| Boss Battle Music | subspaceaudio (OpenGameArt) | CC0 | https://opengameart.org/content/boss-battle-music | mus_w5_boss_base.ogg |
| Bossa Nova | joth (OpenGameArt) | CC0 | https://opengameart.org/content/bossa-nova | mus_map.ogg |
| Castle Stage | mintodog (OpenGameArt) | CC0 | https://opengameart.org/content/castle-stage | mus_w4_boss_base.ogg |
| Danza D' Bots II | lushogames (OpenGameArt) | CC0 | https://opengameart.org/content/danza-d-bots-ii | mus_party.ogg |
| Enchanted Tiki 86 | cynicmusic (OpenGameArt) | CC0 | https://opengameart.org/content/enchanted-tiki-86 | mus_title.ogg |
| Flowerbed Fields [Loop] | zane-little-music (OpenGameArt) | CC0 | https://opengameart.org/content/flowerbed-fields-loop | mus_select.ogg |
| Funked Up | joth (OpenGameArt) | CC0 | https://opengameart.org/content/funked-up | mus_w1_base.ogg |
| Green Hills | igor-gundarev (OpenGameArt) | CC0 | https://opengameart.org/content/green-hills | mus_w5_base.ogg |
| Let the Games Begin | section31 (OpenGameArt) | CC0 | https://opengameart.org/content/let-the-games-begin-0 | mus_w6_base.ogg |
| Monkey Sounds | antumdeluge (OpenGameArt) | CC0 | https://opengameart.org/content/monkey-sounds | `voice_julien_cheer_05.wav`, `voice_julien_fall_05.wav`, `voice_julien_laugh_05.wav` |
| Park ambiences | thimras (OpenGameArt) | CC0 | https://opengameart.org/content/park-ambiences | water_rapids_loop.wav |
| Swishes Sound Pack | artisticdude (OpenGameArt) | CC0 | https://opengameart.org/content/swishes-sound-pack | ability_gallop.wav, fossa_attack.wav |
| Tropical Fantasy | spring-spring (OpenGameArt) | CC0 | https://opengameart.org/content/tropical-fantasy | mus_w3_base.ogg |

No se usó nada de Mixkit, Freesound, ElevenLabs ni Meshy.

## Fuentes externas

| Recurso | Autor | Licencia | Usado en |
|---|---|---|---|
| Liberation Sans | Google Corporation y Red Hat, Inc. | SIL Open Font License 1.1 (`Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt`) | Fuente de TextMesh Pro |
