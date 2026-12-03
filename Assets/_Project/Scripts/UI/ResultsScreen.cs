using System;
using GasSafari.Core;
using GasSafari.Level;
using GasSafari.Progression;
using GasSafari.VFX;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GasSafari.UI
{
    // Pantalla de resultados (docs/07 §2): tiempo, estrellas animadas, mangos, frijolitos, 3 premios, repetición
    // "¿Quién fue?" y los botones Siguiente / Repetir / Mapa.
    public class ResultsScreen : MonoBehaviour
    {
        private const float STAR_INTERVAL = 0.4f;
        private const float STAR_POP_TIME = 0.25f;

        [SerializeField] private ResultsController controller;
        [SerializeField] private LevelManager level;
        [SerializeField] private UIStrings strings;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private Image[] stars = new Image[3];
        [SerializeField] private TMP_Text mangoText;
        [SerializeField] private TMP_Text beansText;
        [SerializeField] private TMP_Text[] awardTexts = new TMP_Text[3];
        [SerializeField] private TMP_Text replayTitle;
        [SerializeField] private ReplayPlayer replay;
        [SerializeField] private Button next;
        [SerializeField] private Button retry;
        [SerializeField] private Button map;
        [SerializeField] private Color starOn = new Color(1f, 0.82f, 0.1f);
        [SerializeField] private Color starOff = new Color(0.3f, 0.3f, 0.3f);

        private LocalizedText note;
        private LocalizedText modeNote;
        public string ModeNoteText => modeNote != null && modeNote.gameObject.activeSelf ? modeNote.Label.text : string.Empty;
        public string NoteText => note != null && note.gameObject.activeSelf ? note.Label.text : string.Empty;
        private int starsToShow;
        private int starsShown;
        private float starTimer;
        private float popTimer;
        private int animatedStar = -1;
        private VfxLibrary feedback;
        private Image[] starGlows;

        public bool IsVisible => panel.activeSelf;
        public int StarsRevealed => starsShown;

        // Los conecta el cargador de escenas (M6-03).
        public event Action NextRequested;
        public event Action RetryRequested;
        public event Action MapRequested;

        private void Awake()
        {
            panel.SetActive(false);
            feedback = Services.Vfx?.Library;
            BuildStarGlows();
            LocalizedText.Bind(next.GetComponentInChildren<TMP_Text>(true), "results.next");
            LocalizedText.Bind(retry.GetComponentInChildren<TMP_Text>(true), "results.retry");
            LocalizedText.Bind(map.GetComponentInChildren<TMP_Text>(true), "results.map");
            next.onClick.AddListener(() => NextRequested?.Invoke());
            retry.onClick.AddListener(() => RetryRequested?.Invoke());
            map.onClick.AddListener(() => MapRequested?.Invoke());
        }

        private void BuildStarGlows()
        {
            if (feedback == null)
                return;
            starGlows = new Image[stars.Length];
            for (int i = 0; i < stars.Length; i++)
            {
                var star = stars[i];
                var source = star.rectTransform;
                var glow = UiFactory.Picture(star.transform.parent, "StarGlow" + (i + 1), star.sprite, feedback.StarGlow);
                var rect = glow.rectTransform;
                rect.SetSiblingIndex(source.GetSiblingIndex());
                rect.anchorMin = source.anchorMin;
                rect.anchorMax = source.anchorMax;
                rect.pivot = source.pivot;
                rect.sizeDelta = source.sizeDelta;
                rect.anchoredPosition = source.anchoredPosition;
                rect.localScale = Vector3.one * feedback.StarGlowScale;
                glow.enabled = false;
                starGlows[i] = glow;
            }
        }

        private void OnEnable()
        {
            controller.ResultsReady += OnResultsReady;
        }

        private void OnDisable()
        {
            controller.ResultsReady -= OnResultsReady;
        }

        private void OnResultsReady(LevelResults results)
        {
            if (!LevelFlow.InGameFlow)
            {
                Show(results);
                return;
            }
            StoryFlow.OnResults(level.Data, () => Show(results));
        }

        internal void ConfigureOnlineResults(bool host)
        {
            next.gameObject.SetActive(host);
            retry.gameObject.SetActive(false);
            LocalizedText.Bind(next.GetComponentInChildren<TMP_Text>(true), "online.return_room");
            LocalizedText.Bind(map.GetComponentInChildren<TMP_Text>(true), "online.leave");
        }

        public void Show(LevelResults results)
        {
            panel.SetActive(true);
            int total = (int)results.Time;
            timeText.SetText("{0:0}:{1:00}", total / 60, total % 60);
            mangoText.SetText(strings.Get("hud.mangos"), results.Mangos, results.MangoTotal);
            beansText.SetText(strings.Get("results.beans"), results.Beans);

            starsToShow = results.Stars;
            starsShown = 0;
            starTimer = 0f;
            animatedStar = -1;
            for (int i = 0; i < stars.Length; i++)
            {
                stars[i].color = starOff;
                stars[i].transform.localScale = Vector3.one;
                stars[i].gameObject.SetActive(results.ShowStars);
                if (starGlows != null)
                    starGlows[i].enabled = false;
            }
            ShowNote(results);
            ShowAwards(results);
            ShowReplay(results);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(next.gameObject.activeInHierarchy ? next.gameObject : map.gameObject);
        }

        // Avisos bajo el tiempo: balsa hundida (sin 3.ª estrella) o sección saltada con la Ayuda Real (máximo 1 estrella).
        private void ShowNote(LevelResults results)
        {
            if (note == null)
            {
                note = UiFactory.Label(timeText.transform.parent, "Note", null, 32f, TMPro.TextAlignmentOptions.Center, new Color(1f, 0.75f, 0.3f), TMPro.FontStyles.Bold);
                var rect = note.Label.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.sizeDelta = new Vector2(700f, 50f);
                rect.anchoredPosition = new Vector2(30f, -470f);
            }
            bool skipped = results.Skipped;
            bool sunk = results.RaftSunk && results.Stars < 3 && !skipped;
            note.gameObject.SetActive(skipped || sunk);
            if (skipped)
                note.SetKey("results.skipped_note");
            else if (sunk)
                note.SetKey("results.sunk_note");

            if (modeNote == null)
            {
                modeNote = UiFactory.Label(timeText.transform.parent, "ModeNote", null, 32f, TMPro.TextAlignmentOptions.Center, new Color(0.55f, 0.9f, 1f), TMPro.FontStyles.Bold);
                var rect = modeNote.Label.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.sizeDelta = new Vector2(700f, 50f);
                rect.anchoredPosition = new Vector2(30f, -520f);
            }
            var mode = ModeNote(results);
            modeNote.gameObject.SetActive(mode.key != null);
            if (mode.key != null)
                modeNote.SetKey(mode.key, mode.args);
        }

        // Línea del modo (docs/06 §1): diferencia con el fantasma, frijolitos del Espejo o aviso de los modificadores.
        public static (string key, object[] args) ModeNote(LevelResults results)
        {
            switch (results.RunMode)
            {
                case Progression.ProgressionRules.MODE_TIME_TRIAL:
                    if (float.IsNaN(results.GhostDelta))
                        return (results.NewRecord ? "trial.first_record" : null, new object[0]);
                    string delta = Modes.TimeTrialHud.FormatDelta(results.GhostDelta);
                    return (results.NewRecord ? "trial.result_record" : "trial.result_behind", new object[] { delta });
                case Progression.ProgressionRules.MODE_MIRROR:
                    return ("mirror.bonus", new object[0]);
                case Progression.ProgressionRules.MODE_MODIFIERS:
                    return ("mod.warning", new object[0]);
                case Progression.ProgressionRules.MODE_ENDLESS:
                    return (results.NewRecord ? "endless.result_record" : "endless.result",
                        new object[] { Mathf.FloorToInt(results.Distance), Mathf.FloorToInt(results.BestDistance) });
                case Progression.ProgressionRules.MODE_DAILY:
                    return (results.NewRecord ? "daily.result_record" : "daily.result",
                        new object[] { LevelSheetScreen.FormatTime(results.DailyBest), results.DailyStreak });
                default:
                    return (null, new object[0]);
            }
        }

        private void ShowAwards(LevelResults results)
        {
            for (int i = 0; i < awardTexts.Length; i++)
            {
                bool has = i < results.Awards.Count;
                awardTexts[i].gameObject.SetActive(has);
                if (!has)
                    continue;
                var award = results.Awards[i];
                var avatar = level.Avatars[award.Player];
                if (avatar == null)
                {
                    awardTexts[i].gameObject.SetActive(false);
                    continue;
                }
                awardTexts[i].SetText(strings.Get("award." + award.Id) + "  J" + (award.Player + 1));
                awardTexts[i].color = avatar.PlayerColor;
            }
        }

        private void ShowReplay(LevelResults results)
        {
            bool has = results.Replay != null;
            replayTitle.gameObject.SetActive(has);
            if (!has)
            {
                replay.Stop();
                return;
            }
            replayTitle.SetText(strings.Get("results.who"));
            int culprit = results.Replay.Culprit;
            var avatar = culprit >= 0 && culprit < level.Avatars.Count ? level.Avatars[culprit] : null;
            var color = avatar != null ? avatar.PlayerColor : Color.white;
            replay.Play(results.Replay, color, culprit >= 0 ? "J" + (culprit + 1) : string.Empty);
        }

        private void Update()
        {
            if (!panel.activeSelf || (starsShown >= starsToShow && animatedStar < 0))
                return;

            starTimer += Time.unscaledDeltaTime;
            if (starsShown < starsToShow && starTimer >= STAR_INTERVAL)
            {
                if (animatedStar >= 0)
                    SettleStar();
                starTimer = 0f;
                stars[starsShown].color = starOn;
                popTimer = 0f;
                animatedStar = starsShown++;
            }
            else
            {
                popTimer += Time.unscaledDeltaTime;
            }
            if (animatedStar < 0)
                return;

            bool popping = !GameSettings.ReduceMotion && popTimer < STAR_POP_TIME;
            bool glowing = starGlows != null && !GameSettings.ReduceFlashes && popTimer < feedback.StarGlowSeconds;
            if (!popping && !glowing)
            {
                SettleStar();
                return;
            }

            float t = Mathf.Clamp01(popTimer / STAR_POP_TIME);
            float scale = !popping ? 1f : t < 0.6f ? Mathf.Lerp(0f, 1.2f, t / 0.6f) : Mathf.Lerp(1.2f, 1f, (t - 0.6f) / 0.4f);
            stars[animatedStar].transform.localScale = Vector3.one * scale;
            if (starGlows == null)
                return;
            var glow = starGlows[animatedStar];
            glow.enabled = glowing;
            if (glowing)
            {
                var tint = feedback.StarGlow;
                tint.a *= 1f - popTimer / feedback.StarGlowSeconds;
                glow.color = tint;
            }
        }

        private void SettleStar()
        {
            stars[animatedStar].transform.localScale = Vector3.one;
            if (starGlows != null)
                starGlows[animatedStar].enabled = false;
            animatedStar = -1;
        }
    }
}
