using System.Collections.Generic;
using GasSafari.Core;
using GasSafari.Level;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GasSafari.UI
{
    internal sealed class HudCourseProgress : MonoBehaviour
    {
        private static readonly Color Back = new Color(0.07f, 0.10f, 0.16f, 0.93f);
        private static readonly Color Rail = new Color(0.21f, 0.25f, 0.32f);
        private static readonly Color Wood = new Color(0.37f, 0.20f, 0.10f);
        private static readonly Vector2 TrackEnds = new Vector2(0.07f, 0.88f);
        private readonly List<RectTransform> ticks = new List<RectTransform>();

        private FlowSpline flow;
        private CheckpointSystem checkpoints;
        private FinishGate finish;
        private Transform raft;
        private RectTransform track;
        private RectTransform fill;
        private RectTransform marker;
        private RectTransform crocodile;
        private RectTransform bossIcon;
        private Hazards.StoryBossEncounter boss;
        private LocalizedText percentage;
        private CourseProgress course;
        private int checkpointCount = -1;
        private int hint;
        private int lastPercent = -1;
        private bool completed;

        internal static HudCourseProgress Create(Transform parent, Vector2 anchor, Vector2 offset, Color color,
            LevelManager level, Transform boat, bool showPercent = false)
        {
            var flow = FindFirstObjectByType<FlowSpline>();
            if (flow == null || level.FinishGate == null || level.Checkpoints == null || boat == null)
                return null;

            var root = UiFactory.Rect("CourseProgress", parent);
            UiFactory.Place(root, anchor, new Vector2(340f, 38f), offset);
            var view = root.gameObject.AddComponent<HudCourseProgress>();
            view.flow = flow;
            view.checkpoints = level.Checkpoints;
            view.finish = level.FinishGate;
            view.raft = boat;
            view.Build(root, color, showPercent);
            if (level.Crocodiles != null)
                view.crocodile = CrocodileIcon.Create(view.track);
            if (level.StoryBoss != null)
            {
                view.boss = level.StoryBoss;
                view.bossIcon = BossIcon.Create(view.track, level.StoryBoss.State.Kind);
            }
            view.Refresh();
            return view;
        }

        private void Build(RectTransform root, Color color, bool showPercent)
        {
            var background = Picture(root, "Background", Back);
            UiFactory.Stretch(background);
            track = UiFactory.Rect("Track", background);
            float right = showPercent ? 0.75f : TrackEnds.y;
            UiFactory.Region(track, new Vector2(TrackEnds.x, 0.5f), new Vector2(right, 0.5f), new Vector4(0f, -3f, 0f, -3f));
            UiFactory.Stretch(Picture(track, "Rail", Rail));
            fill = Picture(track, "Distance", color);
            UiFactory.Region(fill, Vector2.zero, Vector2.up);

            marker = UiFactory.Rect("Raft", track);
            UiFactory.Place(marker, new Vector2(0f, 0.5f), new Vector2(24f, 16f), Vector2.zero);
            marker.pivot = new Vector2(0.5f, 0.5f);
            UiFactory.Stretch(Picture(marker, "Hull", Wood));
            for (int i = 0; i < 3; i++)
            {
                var plank = Picture(marker, "Plank", i == 1 ? UiFactory.Cream : color);
                UiFactory.Place(plank, new Vector2(0.5f, 0.5f), new Vector2(20f, 3f), new Vector2(0f, (i - 1) * 4f));
            }

            var flag = UiFactory.Rect("FinishFlag", track);
            UiFactory.Place(flag, new Vector2(1f, 0.5f), new Vector2(24f, 24f), new Vector2(11f, 0f));
            flag.pivot = new Vector2(0f, 0.5f);
            UiFactory.Place(Picture(flag, "Pole", UiFactory.Cream), new Vector2(0f, 0.5f),
                new Vector2(2f, 22f), Vector2.zero);
            var flagFace = Picture(flag, "Flag", UiFactory.Cream);
            UiFactory.Place(flagFace, new Vector2(0f, 0.5f), new Vector2(18f, 12f), new Vector2(2f, 5f));
            for (int i = 0; i < 3; i++)
            {
                var square = Picture(flagFace, "Check", Back);
                UiFactory.Place(square, Vector2.zero, new Vector2(6f, 6f), new Vector2(6f * i, 6f * (i % 2)));
            }

            if (showPercent)
            {
                percentage = UiFactory.Label(root, "Percent", null, 22f, TextAlignmentOptions.Right, UiFactory.Cream, FontStyles.Bold);
                UiFactory.Region(percentage.Label.rectTransform, new Vector2(0.86f, 0f), Vector2.one, new Vector4(0f, 0f, 7f, 0f));
                percentage.Label.enableWordWrapping = false;
            }
        }

        private static RectTransform Picture(Transform parent, string name, Color color) =>
            UiFactory.Picture(parent, name, (Sprite)null, color, false).rectTransform;

        internal void Complete()
        {
            completed = true;
            Show(1f);
        }

        private void LateUpdate() => Refresh();

        private void Refresh()
        {
            if (flow == null || checkpoints == null || raft == null)
                return;

            if (checkpointCount != checkpoints.Active.Count)
                BuildCourse();

            if (course == null || !course.HasRoute || completed)
                return;

            float progress = course.At(flow.GetDistance(raft.position, ref hint));
            Show(Mathf.Min(0.99f, progress));
        }

        private void BuildCourse()
        {
            // El invitado online desactiva CheckpointSystem antes de su Start: la lista se arma aquí con el mismo filtro.
            if (checkpoints.Active.Count == 0 && !checkpoints.enabled && Services.Session?.Difficulty != null)
                checkpoints.ApplyFilter(Services.Session.Difficulty.checkpointFilter);
            checkpointCount = checkpoints.Active.Count;
            if (checkpointCount == 0 || flow.SampleCount < 2)
            {
                track.parent.gameObject.SetActive(false);
                percentage?.gameObject.SetActive(false);
                return;
            }

            int projection = 0;
            float start = flow.GetDistance(checkpoints.Active[0].transform.position, ref projection);
            var distances = new float[checkpointCount - 1];
            for (int i = 1; i < checkpointCount; i++)
                distances[i - 1] = flow.GetDistance(checkpoints.Active[i].transform.position, ref projection);
            float end = flow.GetDistance(finish.transform.position, ref projection);
            course = new CourseProgress(start, end, distances);
            track.parent.gameObject.SetActive(course.HasRoute);
            percentage?.gameObject.SetActive(course.HasRoute);

            for (int i = 0; i < course.Markers.Count; i++)
            {
                if (i == ticks.Count)
                {
                    var tick = Picture(track, "Checkpoint", UiFactory.Cream);
                    tick.SetSiblingIndex(2 + i);
                    ticks.Add(tick);
                }
                var anchor = new Vector2(course.Markers[i], 0.5f);
                UiFactory.Place(ticks[i], anchor, new Vector2(3f, 14f), Vector2.zero);
                ticks[i].pivot = new Vector2(0.5f, 0.5f);
                ticks[i].gameObject.SetActive(true);
            }
            for (int i = course.Markers.Count; i < ticks.Count; i++)
                ticks[i].gameObject.SetActive(false);
            if (crocodile != null)
            {
                crocodile.gameObject.SetActive(course.Markers.Count > 0);
                if (course.Markers.Count > 0)
                {
                    UiFactory.Place(crocodile, new Vector2(course.Markers[0], 0.5f), new Vector2(45f, 24f), new Vector2(0f, 19f));
                    crocodile.pivot = new Vector2(0.5f, 0.5f);
                }
            }
            if (bossIcon != null)
            {
                // PV-86: la marca del jefe es la antepenúltima (checkpoint TriggerCheckpoint → marca TriggerCheckpoint-1).
                int mark = Mathf.Clamp(boss.TriggerCheckpoint - 1, 0, course.Markers.Count - 1);
                bossIcon.gameObject.SetActive(course.Markers.Count > 0);
                if (course.Markers.Count > 0)
                {
                    bool shared = crocodile != null && mark == 0;
                    UiFactory.Place(bossIcon, new Vector2(course.Markers[mark], 0.5f), new Vector2(34f, 30f),
                        new Vector2(0f, shared ? -21f : 21f));
                    bossIcon.pivot = new Vector2(0.5f, 0.5f);
                }
            }
        }

        private void Show(float progress)
        {
            fill.anchorMax = new Vector2(progress, 1f);
            marker.anchorMin = marker.anchorMax = new Vector2(progress, 0.5f);
            int value = Mathf.FloorToInt(progress * 100f);
            if (percentage != null && value != lastPercent)
            {
                lastPercent = value;
                percentage.SetKey("hud.course_percent", value);
            }
        }
    }
}
