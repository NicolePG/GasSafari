#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using GasSafari.Audio;
using GasSafari.Bots;
using GasSafari.Characters;
using GasSafari.Core;
using GasSafari.Hazards;
using GasSafari.Level;
using GasSafari.Progression;
using GasSafari.Raft;
using GasSafari.Team;
using GasSafari.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace GasSafari.Online
{
    // M8-03: efectos de habilidad durante una carrera online, observados en el anfitrión (editor) y el invitado (build).
    // Ronda 1, W3-4: Alex (anfitrión) ruge a un cocodrilo despierto; Melman (invitado) rescata a Marty.
    // Ronda 2, W2-4: Gloria (anfitrión) escapa del gran remolino con el Panzazo; Julien (invitado) carga el medidor.
    // Ronda 3, W2-1: Alex (anfitrión) rompe una caja con el Rugido. Ningún nivel tiene a la vez fauna y obstáculos frágiles.
    // En línea, la tripulación son los avatares de NetworkCrew, no los del LevelManager.
    // El anfitrión prepara cada paso y escribe <paso>.go; cada proceso escribe <paso>-host|guest.result.
    public static class OnlineAbilityProbe
    {
        public const string Argument = "-gasSafariAbilityTrial";
        public const float StepSeconds = 5f;
        private const float Cooldown = 19f;

        public static string Level(int round) => round == 1 ? "W3-4" : round == 2 ? "W2-4" : "W2-1";
        public static string HostCharacter(int round) => round == 2 ? "Gloria" : "Alex";
        public static string GuestCharacter(int round) => round == 2 ? "Julien" : "Melman";
        public static string[] Steps(int round) => round == 1 ? new[] { "rugido-fauna", "rescate" }
            : round == 2 ? new[] { "panzazo", "fiesta" } : new[] { "rugido-obstaculo" };

        public static byte CharacterIndex(string name)
        {
            var catalog = GameCatalog.Instance;
            return (byte)(Array.IndexOf(catalog.characters, catalog.FindCharacter(name)) + 1);
        }

        public static void SelectHost(NetSession session, int round) =>
            session.Match.SelectCharacter(CharacterIndex(HostCharacter(round)));

        public static int RoundFromArgs()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, Argument);
            return index >= 0 && index + 1 < args.Length && int.TryParse(args[index + 1], out int round) ? round : 0;
        }

        internal static IEnumerator WatchGuest(NetSession session, string folder, float deadline, int round)
        {
            string id = Level(round);
            bool Running() => LevelManager.Current?.Data.id == id && LevelManager.Current.State == LevelState.Running;
            yield return OnlineStoryProbe.WaitUntil(Running, deadline);
            if (!Running())
                yield break;
            File.WriteAllText(Path.Combine(folder, id + ".ready"), "ready");
            yield return Observe(LevelManager.Current, folder, false, round, deadline);
            yield return OnlineStoryProbe.WaitUntil(() => MenuApp.Current?.Top is OnlineRoomScreen, deadline);
            yield return session.LeaveAsync();
            Application.Quit();
        }

        public static IEnumerator Observe(LevelManager level, string folder, bool host, int round, float deadline)
        {
            var raft = level.Raft;
            var crew = raft.GetComponent<NetworkCrew>();
            var keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            var previousBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            int errors = 0;
            void CountError(string message, string stack, LogType type)
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                    errors++;
            }
            Application.logMessageReceived += CountError;
            try
            {
                if (host)
                    foreach (var bot in Object.FindObjectsByType<BotBrain>(FindObjectsSortMode.None))
                        bot.enabled = false;
                float lastRoar = -Cooldown;
                foreach (string step in Steps(round))
                {
                    string go = Path.Combine(folder, step + ".go");
                    Vector3 target = Vector3.zero;
                    if (host)
                    {
                        if (step == "rugido-obstaculo")
                            yield return WaitUntil(() => Time.realtimeSinceStartup >= lastRoar + Cooldown, deadline);
                        var prepared = new Prepared();
                        yield return Prepare(step, level, crew, prepared);
                        target = prepared.Target;
                        File.WriteAllText(go, FormattableString.Invariant($"{target.x};{target.y};{target.z};{prepared.Note}"));
                    }
                    else
                    {
                        yield return WaitUntil(() => File.Exists(go), deadline);
                        if (!File.Exists(go))
                            yield break;
                        var parts = ReadShared(go).Split(';');
                        target = new Vector3(Parse(parts[0]), Parse(parts[1]), Parse(parts[2]));
                    }

                    bool pressHere = host == (step != "rescate" && step != "fiesta");
                    if (step.StartsWith("rugido"))
                        lastRoar = Time.realtimeSinceStartup;
                    var report = new StepReport();
                    yield return Measure(step, level, crew, keyboard, target, pressHere, host, report);
                    File.WriteAllText(Path.Combine(folder, step + (host ? "-host" : "-guest") + ".result"),
                        report.Text + ";errors=" + errors);
                    if (host)
                        yield return WaitUntil(() => File.Exists(Path.Combine(folder, step + "-guest.result")), Time.realtimeSinceStartup + 8f);
                }
            }
            finally
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.settings.backgroundBehavior = previousBackground;
                Application.logMessageReceived -= CountError;
            }
        }

        private sealed class Prepared
        {
            public Vector3 Target;
            public string Note = "";
        }

        private sealed class StepReport
        {
            public string Text = "";
        }

        private static IEnumerator Prepare(string step, LevelManager level, NetworkCrew crew, Prepared prepared)
        {
            var raft = level.Raft;
            switch (step)
            {
                case "rugido-fauna":
                {
                    var croc = Nearest<Crocodile>(raft.Body.position, c => c.isActiveAndEnabled);
                    if (croc == null)
                        break;
                    Place(raft, croc.transform.position, 6f);
                    croc.Wake(raft);
                    yield return new WaitForSecondsRealtime(1.2f);
                    Face(raft, croc.transform.position);
                    prepared.Target = croc.transform.position;
                    prepared.Note = croc.Current.ToString();
                    break;
                }
                case "rugido-obstaculo":
                {
                    var tags = Nearest<HazardTags>(raft.Body.position, t => t.gameObject.activeInHierarchy && t.Has(HazardTag.Fragile));
                    if (tags == null)
                        break;
                    var bounds = tags.GetComponentInChildren<Collider>().bounds;
                    Place(raft, bounds.center, 3.5f + bounds.extents.magnitude);
                    yield return new WaitForSecondsRealtime(0.3f);
                    Face(raft, bounds.center);
                    prepared.Target = bounds.center;
                    prepared.Note = tags.name;
                    break;
                }
                case "rescate":
                {
                    var marty = Avatar(level, crew, "Marty");
                    var fall = marty.GetComponent<AvatarFall>();
                    var states = marty.GetComponent<AvatarStateMachine>();
                    raft.Body.velocity = Vector3.zero;
                    // Hacia afuera desde su asiento, como Knockoff. Hacia la derecha de la balsa, si estaba a la izquierda, cruzaba
                    // la cubierta y volvía a sentarse (AvatarSwim). A 7 m/s queda a unos 4 m del borde, en el agua.
                    var outward = Flat(marty.transform.position - raft.Body.position);
                    if (outward.sqrMagnitude < 0.01f)
                        outward = raft.transform.right;
                    fall.Fall(outward.normalized * 7f + Vector3.up * 2.5f);
                    yield return WaitUntil(() => !fall.IsOverboard || states.State == AvatarState.Swimming, Time.realtimeSinceStartup + 3f);
                    prepared.Target = marty.transform.position;
                    prepared.Note = "overboard=" + fall.IsOverboard + ",state=" + states.State;
                    break;
                }
                case "panzazo":
                {
                    Whirlpool biggest = null;
                    foreach (var pool in Object.FindObjectsByType<Whirlpool>(FindObjectsSortMode.None))
                        if (biggest == null || pool.Radius > biggest.Radius)
                            biggest = pool;
                    if (biggest == null)
                        break;
                    Place(raft, biggest.transform.position, biggest.Radius * 0.5f);
                    yield return new WaitForSecondsRealtime(1.5f);
                    prepared.Target = biggest.transform.position;
                    prepared.Note = FormattableString.Invariant($"radius={biggest.Radius:F1}");
                    break;
                }
                case "fiesta":
                    raft.GetComponent<TeamMeter>().Set(0f);
                    prepared.Target = raft.Body.position;
                    yield return new WaitForSecondsRealtime(0.5f);
                    break;
            }
        }

        private static IEnumerator Measure(string step, LevelManager level, NetworkCrew crew, Keyboard keyboard, Vector3 target,
            bool pressHere, bool host, StepReport report)
        {
            var raft = level.Raft;
            SoundId sound = step.StartsWith("rugido") ? SoundId.AbilityRoar
                : step == "rescate" ? SoundId.AbilityNeck : step == "panzazo" ? SoundId.AbilityBellyflop : SoundId.AbilityParty;
            var croc = step == "rugido-fauna" ? Nearest<Crocodile>(target, c => true) : null;
            var fragile = step == "rugido-obstaculo" ? Nearest<HazardTags>(target, t => t.Has(HazardTag.Fragile), true) : null;
            var marty = step == "rescate" ? Avatar(level, crew, "Marty") : null;
            var effects = raft.GetComponent<RaftEffects>();
            var meter = raft.GetComponent<TeamMeter>();
            float Distance(Vector3 point) => Vector3.Distance(Flat(raft.Body.position), Flat(point));
            float start = Distance(croc != null ? croc.transform.position : target);
            float startCharge = crew.TeamCharge;
            float best = start;
            float maxCharge = startCharge;
            float maxGain = 1f;
            bool heard = false;
            bool immune = false;
            bool scared = false;
            bool seatedAtStart = marty != null && marty.GetComponent<PlayerSeat>().IsSeated;
            bool rescued = false;
            float begin = Time.realtimeSinceStartup;
            float nextTap = begin + 0.3f;
            if (pressHere)
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
            float release = begin + 0.15f;
            while (Time.realtimeSinceStartup < begin + StepSeconds && level.State == LevelState.Running)
            {
                float now = Time.realtimeSinceStartup;
                if (now >= release)
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    release = float.PositiveInfinity;
                }
                if (step == "fiesta" && now >= nextTap && release == float.PositiveInfinity)
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                    release = now + 0.1f;
                    nextTap = now + 0.45f;
                }
                heard |= Services.Audio.IsPlayingSound(sound);
                if (croc != null)
                {
                    best = Mathf.Max(best, Distance(croc.transform.position));
                    scared |= host && croc.Current == Crocodile.State.Retreating;
                }
                if (step == "panzazo")
                {
                    best = Mathf.Max(best, Distance(target));
                    immune |= effects != null && effects.IsWhirlpoolImmune;
                }
                if (marty != null)
                    rescued |= marty.GetComponent<PlayerSeat>().IsSeated && !seatedAtStart;
                if (step == "fiesta")
                {
                    maxCharge = Mathf.Max(maxCharge, crew.TeamCharge);
                    if (host)
                        maxGain = Mathf.Max(maxGain, meter.GainMultiplier);
                }
                yield return null;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());

            bool broken = fragile != null && !fragile.gameObject.activeInHierarchy;
            bool ok;
            string detail;
            switch (step)
            {
                case "rugido-fauna":
                    ok = croc != null && heard && best - start > 0.5f && (!host || scared);
                    detail = FormattableString.Invariant($"start={start:F2};max={best:F2};scared={scared}");
                    break;
                case "rugido-obstaculo":
                    ok = fragile != null && heard && broken;
                    detail = "target=" + (fragile != null ? fragile.name : "none") + ";broken=" + broken;
                    break;
                case "rescate":
                    ok = !seatedAtStart && rescued && heard;
                    detail = "seatedAtStart=" + seatedAtStart + ";rescued=" + rescued;
                    break;
                case "panzazo":
                    ok = heard && best - start > 1f && (!host || immune);
                    detail = FormattableString.Invariant($"start={start:F2};max={best:F2};immune={immune}");
                    break;
                default:
                    ok = heard && maxCharge > startCharge && (!host || maxGain > 1.5f);
                    detail = FormattableString.Invariant($"charge={startCharge:F2}->{maxCharge:F2};gain={maxGain:F1}");
                    break;
            }
            report.Text = $"step={step};ok={ok};sound={heard};{detail}";
        }

        private static void Place(RaftController raft, Vector3 point, float distance)
        {
            var away = Flat(raft.Body.position - point);
            if (away.sqrMagnitude < 0.01f)
                away = Vector3.back;
            var at = point + away.normalized * distance;
            at.y = raft.Body.position.y;
            raft.Body.velocity = Vector3.zero;
            raft.Body.angularVelocity = Vector3.zero;
            raft.Body.position = at;
            raft.transform.position = at;
            Face(raft, point);
            Physics.SyncTransforms();
        }

        private static void Face(RaftController raft, Vector3 point)
        {
            var look = Flat(point - raft.Body.position);
            if (look.sqrMagnitude < 0.01f)
                return;
            var rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
            raft.Body.rotation = rotation;
            raft.transform.rotation = rotation;
            raft.Body.angularVelocity = Vector3.zero;
        }

        private static PlayerAvatar Avatar(LevelManager level, NetworkCrew crew, string character)
        {
            for (int seat = 0; crew != null && seat < GameSession.MAX_PLAYERS; seat++)
            {
                var avatar = crew.GetAvatar(seat);
                if (avatar != null && avatar.Character != null && avatar.Character.id == character)
                    return avatar;
            }
            foreach (var avatar in level.Avatars)
                if (avatar.Character != null && avatar.Character.id == character)
                    return avatar;
            foreach (var avatar in Object.FindObjectsByType<PlayerAvatar>(FindObjectsSortMode.None))
                if (avatar.Character != null && avatar.Character.id == character)
                    return avatar;
            return null;
        }

        private static T Nearest<T>(Vector3 point, Func<T, bool> filter, bool includeInactive = false) where T : Component
        {
            T best = null;
            float bestDistance = float.PositiveInfinity;
            var all = Object.FindObjectsByType<T>(includeInactive ? FindObjectsInactive.Include : FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);
            foreach (var item in all)
            {
                float distance = (item.transform.position - point).sqrMagnitude;
                if (distance < bestDistance && filter(item))
                {
                    best = item;
                    bestDistance = distance;
                }
            }
            return best;
        }

        private static Vector3 Flat(Vector3 value) => new Vector3(value.x, 0f, value.z);

        private static float Parse(string value) =>
            float.Parse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture);

        private static IEnumerator WaitUntil(Func<bool> condition, float deadline) => OnlineStoryProbe.WaitUntil(condition, deadline);

        public static string ReadShared(string path)
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(file);
            return reader.ReadToEnd();
        }
    }
}
#endif
