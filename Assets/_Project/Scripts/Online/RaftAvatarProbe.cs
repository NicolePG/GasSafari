using System;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Progression;
using GasSafari.Raft;
using GasSafari.Team;
using UnityEngine;

namespace GasSafari.Online
{
    // Interfaz de TEST_Online_Raft, con el mismo InputHub que usa el juego.
    internal sealed class RaftAvatarProbe : MonoBehaviour
    {
        private CharacterData[] characters;
        private NetworkRaft raft;
        private NetworkCrew crew;
        private TeamMeter meter;
        private Transform view;
        private RaftAvatarTrial trial;
        private bool host;
        private readonly int[] farts = new int[GameSession.MAX_PLAYERS];
        private readonly int[] abilities = new int[GameSession.MAX_PLAYERS];
        private int superCount;
        private float lastPower;

        public void Configure(bool isHost, bool automatic, string characterId, string captureDirectory)
        {
            host = isHost;
            if (!Services.IsReady)
                Instantiate(Resources.Load<GameServices>("GameServices"));
            characters = GameCatalog.Instance.characters;
            var camera = Camera.main;
            if (camera != null)
            {
                camera.orthographicSize = 4.5f;
                view = camera.transform;
                if (camera.GetComponent<AudioListener>() == null)
                    camera.gameObject.AddComponent<AudioListener>();
            }

            // El banco tiene su propio límite y no cuenta para el guardado de Historia.
            Services.Stats.enabled = false;
            Services.Achievements.enabled = false;
            if (automatic)
                trial = new RaftAvatarTrial(host, characters, characterId, captureDirectory);
        }

        public void Attach(NetworkRaft networkRaft)
        {
            Detach();
            raft = networkRaft;
            if (raft == null)
                return;
            crew = raft.GetComponent<NetworkCrew>();
            meter = raft.GetComponent<TeamMeter>();
            crew.CuePlayed += OnCue;
            crew.SuperFartPlayed += OnSuper;
            trial?.Attach(crew, meter);
        }

        private void OnDisable()
        {
            Detach();
            trial?.Dispose();
        }

        private void Detach()
        {
            if (crew == null)
                return;
            crew.CuePlayed -= OnCue;
            crew.SuperFartPlayed -= OnSuper;
            crew = null;
        }

        private void LateUpdate()
        {
            if (raft == null)
                return;
            if (view != null)
                view.position = raft.transform.position + new Vector3(0f, 6f, -5.7f);
            trial?.Step(raft);
        }

        public void DrawPanel()
        {
            if (crew == null)
            {
                GUILayout.Label("Esperando la balsa…");
                return;
            }

            if (crew.LocalSeat < 0 && trial == null)
            {
                GUILayout.Label("Elige tu personaje");
                foreach (var character in characters)
                {
                    if (!crew.IsCharacterTaken(character) && GUILayout.Button(character.displayName))
                    {
                        var slot = Services.InputHub.JoinOnlinePlayer();
                        if (slot != null)
                            crew.RequestSeat(character, slot.CommandSource);
                    }
                }
            }
            for (int i = 0; i < GameSession.MAX_PLAYERS; i++)
            {
                var avatar = crew.GetAvatar(i);
                if (avatar != null)
                {
                    string owner = i == crew.LocalSeat ? " (tú)" : string.Empty;
                    GUILayout.Label($"{avatar.Character.displayName}{owner} · gas {avatar.Gas.Normalized:P0} · pedos {farts[i]} · habilidades {abilities[i]}");
                }
            }

            GUILayout.Label($"Equipo {crew.TeamCharge:P0} · Súper Pedos {superCount} · última potencia {lastPower:P0}");
            if (host && GUILayout.Button("Llenar medidor de equipo (prueba)"))
                meter.Set(meter.Max);
        }

        private void OnCue(int slot, AvatarCue cue)
        {
            if (cue == AvatarCue.Ability)
                abilities[slot]++;
            else if (cue != AvatarCue.Cough)
                farts[slot]++;
            trial?.RecordCue(slot, cue);
        }

        private void OnSuper(float power)
        {
            superCount++;
            lastPower = power;
            trial?.RecordSuper(power);
        }
    }
}
