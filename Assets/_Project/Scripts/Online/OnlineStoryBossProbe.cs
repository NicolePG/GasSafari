#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using GasSafari.Hazards;
using GasSafari.Level;
using GasSafari.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace GasSafari.Online
{
    // PV-86: invitado de prueba (build de desarrollo) que mira al pulpo o al dragón del anfitrión, le lanza mangos (F) o
    // pedos (Espacio) con su propio teclado y deja en guest.outcome lo que vio: barra, avisos, disparos, vida y final.
    public static class OnlineStoryBossProbe
    {
        public const string Argument = "-gasSafariStoryBoss";

        public static bool Requested => Array.IndexOf(Environment.GetCommandLineArgs(), Argument) >= 0;

        internal static IEnumerator WatchGuest(NetSession session, string folder, string outcome, float deadline)
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            string stage = Path.Combine(folder, "guest.stage");
            yield return OnlineStoryProbe.WaitUntil(() => LevelManager.Current != null &&
                (LevelManager.Current.State == LevelState.Running || UnityEngine.Object.FindFirstObjectByType<StoryPlayer>() != null), deadline);
            var intro = UnityEngine.Object.FindFirstObjectByType<StoryPlayer>();
            if (intro != null && intro.IsPlaying)
                intro.Skip();
            yield return OnlineStoryProbe.WaitUntil(() => LevelManager.Current != null && LevelManager.Current.State == LevelState.Running, deadline);
            var level = LevelManager.Current;
            var boss = level != null ? level.StoryBoss : null;
            if (boss == null)
            {
                Finish(outcome, "no boss: level=" + level?.Data?.id + " state=" + level?.State);
                yield break;
            }
            File.WriteAllText(stage, "boss bound: " + boss.State.Kind);
            yield return OnlineStoryProbe.WaitUntil(() => boss.State.IsVisible, deadline);
            File.WriteAllText(stage, "boss visible");

            bool octopus = boss.State.Kind == StoryBossKind.Octopus;
            bool bar = false, telegraph = false, shots = false, pickups = false, captured = false;
            float minHealth = float.MaxValue, maxHealth = 0f, nextPress = 0f, fightSince = -1f;
            int presses = 0, stages = 0, lastStage = -1, pressFrames = 0;
            var lastBody = boss.State.BodyPosition;
            float moved = 0f;
            while (boss.State.Phase < BossPhase.Defeated && Time.realtimeSinceStartup < deadline)
            {
                var state = boss.State;
                var group = GameObject.Find("StoryBossBar")?.GetComponent<CanvasGroup>();
                bar |= group != null && group.alpha > 0.5f;
                maxHealth = Mathf.Max(maxHealth, state.MaxHealth);
                if (state.IsFighting)
                {
                    minHealth = Mathf.Min(minHealth, state.Health);
                    if (fightSince < 0f)
                        fightSince = Time.realtimeSinceStartup;
                }
                for (int i = 0; i < StoryBossState.Telegraphs; i++)
                    telegraph |= state.TelegraphOn[i];
                for (int i = 0; i < StoryBossState.Shots; i++)
                    shots |= state.ShotKind[i] != BossShot.None;
                for (int i = 0; i < StoryBossState.Pickups; i++)
                    pickups |= state.PickupOn[i];
                if (state.AttackStage != lastStage)
                {
                    lastStage = state.AttackStage;
                    stages++;
                }
                moved += Vector3.Distance(lastBody, state.BodyPosition);
                lastBody = state.BodyPosition;
                if (!captured && bar && fightSince > 0f && Time.realtimeSinceStartup > fightSince + 1.5f)
                {
                    captured = true;
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "guest-" + state.Kind + ".png"));
                }
                if (state.IsFighting)
                {
                    if (pressFrames == 0 && Time.realtimeSinceStartup >= nextPress && (!octopus || state.Ammo > 0))
                    {
                        nextPress = Time.realtimeSinceStartup + 0.9f;
                        presses++;
                        pressFrames = 3;
                    }
                    // Con el pulpo, el invitado mantiene W/↑ para llegar a los mangos y pulsa F para lanzarlos;
                    // con el dragón, toques de Espacio.
                    bool press = pressFrames > 0;
                    var keys = octopus
                        ? (press ? new KeyboardState(Key.W, Key.F) : new KeyboardState(Key.W))
                        : (press ? new KeyboardState(Key.Space) : new KeyboardState());
                    InputSystem.QueueStateEvent(keyboard, keys);
                    if (pressFrames > 0)
                        pressFrames--;
                }
                yield return null;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            var phase = boss.State.Phase;
            yield return new WaitForSecondsRealtime(0.6f);
            var hud = UnityEngine.Object.FindFirstObjectByType<LevelHud>();
            string eventText = hud != null && hud.EventText != null ? hud.EventText.Current : "";
            File.WriteAllText(stage, "boss ended: " + phase);
            yield return OnlineStoryProbe.WaitUntil(() => level.State == LevelState.Finished || level.State == LevelState.Results, deadline);
            string summary = $"kind={boss.State.Kind};phase={phase};bar={bar};telegraph={telegraph};shots={shots};pickups={pickups};" +
                $"attackStages={stages};moved={moved:F0};max={maxHealth:F0};min={(minHealth == float.MaxValue ? -1f : minHealth):F0};" +
                $"presses={presses};event={eventText};finished={level.State}";
            File.WriteAllText(outcome, summary);
            bool ok = bar && maxHealth > 0f && phase >= BossPhase.Defeated && (level.State == LevelState.Finished || level.State == LevelState.Results);
            yield return session.LeaveAsync();
            Application.Quit(ok ? 0 : 1);
        }

        // PV-86 TAREA 4: el anfitrión deja a toda la tripulación al agua sin reaparición; el invitado debe ver el cartel
        // «¡Perdiste!» (decide el anfitrión) y volver al menú sin aviso de error cuando la sala se cierra.
        public const string DefeatArgument = "-gasSafariDefeat";

        public static bool DefeatRequested => Array.IndexOf(Environment.GetCommandLineArgs(), DefeatArgument) >= 0;

        internal static IEnumerator WatchDefeat(NetSession session, string folder, string outcome, float deadline)
        {
            string stage = Path.Combine(folder, "guest.stage");
            yield return OnlineStoryProbe.WaitUntil(() => LevelManager.Current != null &&
                (LevelManager.Current.State == LevelState.Running || UnityEngine.Object.FindFirstObjectByType<StoryPlayer>() != null), deadline);
            var intro = UnityEngine.Object.FindFirstObjectByType<StoryPlayer>();
            if (intro != null && intro.IsPlaying)
                intro.Skip();
            yield return OnlineStoryProbe.WaitUntil(() => LevelManager.Current != null && LevelManager.Current.State == LevelState.Running, deadline);
            var level = LevelManager.Current;
            File.WriteAllText(stage, "running " + level?.Data?.id);
            yield return OnlineStoryProbe.WaitUntil(() => DefeatWatch.Showing || LevelManager.Current == null, deadline);
            bool showing = DefeatWatch.Showing;
            bool defeated = level != null && level.Defeat != null && level.Defeat.IsDefeated;
            float shownAt = Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(1f);
            var screen = UnityEngine.Object.FindFirstObjectByType<DefeatScreen>();
            bool visible = screen != null && screen.IsVisible;
            var texts = screen != null ? screen.GetComponentsInChildren<TMPro.TMP_Text>() : new TMPro.TMP_Text[0];
            bool title = false, button = false;
            foreach (var text in texts)
            {
                title |= text.text.Contains("¡Perdiste!") || text.text.Contains("You lost!");
                button |= text.text.Contains("Volver al menú") || text.text.Contains("Back to menu");
            }
            if (visible)
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "guest-defeat.png"));
            File.WriteAllText(stage, "defeat seen=" + showing);
            yield return OnlineStoryProbe.WaitUntil(() => LevelManager.Current == null && MenuApp.Current?.Top != null, deadline);
            float back = Time.realtimeSinceStartup - shownAt;
            yield return OnlineStoryProbe.WaitUntil(() => !session.IsBusy, Mathf.Min(deadline, Time.realtimeSinceStartup + 10f));
            bool menu = LevelManager.Current == null && MenuApp.Current?.Top != null;
            string summary = $"showing={showing};defeated={defeated};visible={visible};title={title};button={button};" +
                $"menu={menu};back={back:F1};status={session.StatusKey ?? "none"};toast={MenuRequest.InitialToastKey ?? "none"}";
            File.WriteAllText(outcome, summary);
            bool ok = showing && visible && title && button && menu;
            if (session.RoomCode != null)
                yield return session.LeaveAsync();
            Application.Quit(ok ? 0 : 1);
        }

        private static void Finish(string path, string error)
        {
            File.WriteAllText(path, error);
            Application.Quit(1);
        }
    }
}
#endif
