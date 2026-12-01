#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GasSafari.Level;
using GasSafari.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace GasSafari.Online
{
    public sealed class ExecutionLevel
    {
        private readonly string path;
        private readonly NetworkRaft raft;
        private readonly NetworkCrew crew;
        private readonly ResultsController results;
        private readonly ResultsScreen screen;
        private readonly HudProgress progress;
        private int remoteCues;

        public LevelManager Manager { get; }
        public bool ReceivedGuestCue => remoteCues > 0;
        public LevelResults Results => results != null && screen != null && screen.IsVisible ? results.Results : null;
        public string ResultSignature => string.Format(CultureInfo.InvariantCulture, "{0:R}|{1}|{2}|{3}",
            Results.Time, Results.Stars, Results.Mangos, Results.Beans);

        public ExecutionLevel(LevelManager manager, string folder, string label)
        {
            Manager = manager;
            path = Path.Combine(folder, label + ".csv");
            raft = manager.Raft.GetComponent<NetworkRaft>();
            crew = raft.GetComponent<NetworkCrew>();
            results = UnityEngine.Object.FindFirstObjectByType<ResultsController>();
            screen = UnityEngine.Object.FindFirstObjectByType<ResultsScreen>();
            progress = UnityEngine.Object.FindFirstObjectByType<LevelHud>()?.Progress;
            crew.CuePlayed += OnCue;
        }

        private void OnCue(int seat, AvatarCue cue)
        {
            if (seat == 1 && cue == AvatarCue.Puff)
                remoteCues++;
        }

        public IEnumerator ObserveWithGuestInput(float deadline, bool measureRaft = false)
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            try
            {
                using var observations = Observe(deadline, measureRaft);
                for (int attempt = 0; attempt < 4 && Results == null; attempt++)
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                    for (int frame = 0; frame < 3 && observations.MoveNext(); frame++)
                        yield return observations.Current;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    float release = Time.realtimeSinceStartup + 1f;
                    while (Time.realtimeSinceStartup < release && observations.MoveNext())
                        yield return observations.Current;
                }
                while (observations.MoveNext())
                    yield return observations.Current;
            }
            finally
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            }
        }

        public IEnumerator<object> Observe(float deadline, bool measureRaft = false)
        {
            using var writer = new StreamWriter(path) { AutoFlush = true };
            writer.WriteLine("utcTicks,x,y,z,kinematic,avatarCount,guestKinematic,guestGas,guestPuffs,checkpoint,time");
            try
            {
                float next = 0f;
                while (Manager != null && Time.realtimeSinceStartup < deadline && Results == null)
                {
                    if (Time.realtimeSinceStartup >= next)
                    {
                        next = Time.realtimeSinceStartup + (measureRaft ? 0f : 0.10f);
                        var position = raft.transform.position;
                        var guest = crew.GetAvatar(1);
                        int count = 0;
                        for (int seat = 0; seat < Core.GameSession.MAX_PLAYERS; seat++)
                            if (crew.GetAvatar(seat) != null)
                                count++;
                        writer.WriteLine(string.Format(CultureInfo.InvariantCulture,
                            "{0},{1:R},{2:R},{3:R},{4},{5},{6},{7:R},{8},{9},{10:R}",
                            DateTime.UtcNow.Ticks, position.x, position.y, position.z, raft.Raft.Body.isKinematic,
                            count, guest != null && guest.GetComponent<Rigidbody>().isKinematic,
                            guest != null ? guest.Gas.Normalized : -1f, remoteCues,
                            progress != null ? progress.CheckpointIndex : 0, Manager.Timer.Total));
                    }
                    yield return null;
                }
            }
            finally
            {
                if (crew != null)
                    crew.CuePlayed -= OnCue;
            }
        }
    }
}
#endif
