using System.Collections.Generic;
using GasSafari.Core;
using GasSafari.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GasSafari.UI
{
    public sealed class GalleryScreen : MenuScreen
    {
        private sealed class GalleryControl : MonoBehaviour, ISelectHandler, ICancelHandler
        {
            public GalleryScreen Screen;
            public GalleryEntries.Entry Entry;
            public void OnSelect(BaseEventData _)
            {
                if (Entry != null)
                    Screen.Show(Entry);
            }

            public void OnCancel(BaseEventData eventData) => Screen.OnCancel(eventData);
        }

        private readonly Button[] tabs = new Button[GalleryEntries.TabKeys.Length];
        private readonly Image[] indicators = new Image[GalleryEntries.TabKeys.Length];
        private readonly List<Button> rows = new List<Button>();
        private RectTransform content;
        private ScrollRect list;
        private Button back;
        private LocalizedText empty, detailName, detailInfo, mangoCount;
        private RawImage modelImage;
        private Image detailImage;
        private ShopPreview preview;
        private int tab;
        private StoryPlayer vignette;
        private GalleryEntries.Entry displayed;

        public override Selectable FirstSelected => tabs[tab];

        protected override void Build()
        {
            var title = UiFactory.Label(Root, "Title", "menu.gallery", 70f, TextAlignmentOptions.Left, UiFactory.Cream, FontStyles.Bold).Outlined();
            UiFactory.Place(title.Label.rectTransform, new Vector2(0f, 1f), new Vector2(920f, 100f), new Vector2(60f, -18f));
            mangoCount = UiFactory.Label(Root, "Mangos", "map.golden_mangos", 36f, TextAlignmentOptions.Right, UiFactory.Gold).Outlined();
            UiFactory.Place(mangoCount.Label.rectTransform, new Vector2(1f, 1f), new Vector2(680f, 80f), new Vector2(-64f, -28f));
            var tabRow = UiFactory.HorizontalList(Root, "Tabs", 12f);
            UiFactory.Place((RectTransform)tabRow.transform, new Vector2(0.5f, 1f), new Vector2(1740f, 80f), new Vector2(0f, -126f));
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i] = UiFactory.MakeButton(tabRow.transform, "Tab" + i, GalleryEntries.TabKeys[i], ButtonStyle.Blue,
                    new Vector2(280f, 80f), () => SetTab(index), 30f);
                tabs[i].gameObject.AddComponent<GalleryControl>().Screen = this;
                indicators[i] = UiFactory.Picture(tabs[i].transform, "Active", (Sprite)null, UiFactory.Gold);
                UiFactory.Place(indicators[i].rectTransform, new Vector2(0.5f, 0f), new Vector2(200f, 5f), new Vector2(0f, 4f));
            }

            var shelf = UiFactory.Panel(Root, "Items", "Panel_Dark");
            UiFactory.Place(shelf.rectTransform, new Vector2(0f, 0f), new Vector2(1010f, 720f), new Vector2(60f, 140f));
            list = UiFactory.Scroll(shelf.transform, "Scroll", out content);
            UiFactory.Stretch((RectTransform)list.transform, 24f);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            layout.padding = new RectOffset(0, 0, 10, 10);
            layout.spacing = 12f;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            empty = UiFactory.Label(shelf.transform, "Empty", "gallery.empty", 36f);
            UiFactory.Stretch(empty.Label.rectTransform, 48f);

            var detail = UiFactory.Panel(Root, "Detail", "Panel_Light");
            UiFactory.Place(detail.rectTransform, new Vector2(1f, 0f), new Vector2(760f, 720f), new Vector2(-60f, 140f));
            var frame = UiFactory.Panel(detail.transform, "PreviewFrame", "Panel_Inset");
            UiFactory.Place(frame.rectTransform, new Vector2(0.5f, 1f), new Vector2(560f, 480f), new Vector2(0f, -24f));
            preview = ShopPreview.Create(transform);
            var model = new GameObject("Model", typeof(RectTransform), typeof(RawImage));
            model.transform.SetParent(frame.transform, false);
            modelImage = model.GetComponent<RawImage>();
            modelImage.texture = preview.Texture;
            modelImage.raycastTarget = false;
            UiFactory.Place(modelImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(440f, 440f), Vector2.zero);
            detailImage = UiFactory.Picture(frame.transform, "Image", (Sprite)null, Color.white);
            UiFactory.Stretch(detailImage.rectTransform, 30f);
            detailName = UiFactory.Label(detail.transform, "Name", null, 43f, TextAlignmentOptions.Center, UiFactory.Ink, FontStyles.Bold);
            UiFactory.Place(detailName.Label.rectTransform, new Vector2(0.5f, 0f), new Vector2(690f, 76f), new Vector2(0f, 118f));
            detailInfo = UiFactory.Label(detail.transform, "Description", null, 30f, TextAlignmentOptions.Center, UiFactory.Ink);
            UiFactory.Place(detailInfo.Label.rectTransform, new Vector2(0.5f, 0f), new Vector2(680f, 90f), new Vector2(0f, 23f));
            back = UiFactory.MakeButton(Root, "Back", "ui.back", ButtonStyle.Red, new Vector2(300f, 80f), App.Back, 38f);
            back.gameObject.AddComponent<GalleryControl>().Screen = this;
            UiFactory.Place((RectTransform)back.transform, new Vector2(0f, 0f), new Vector2(300f, 80f), new Vector2(60f, 36f));
        }

        public override void OnShow() => SetTab(tab);

        public override void OnHide()
        {
            if (vignette != null && vignette.IsPlaying)
                vignette.Skip();
        }

        private void SetTab(int index)
        {
            tab = index;
            foreach (var row in rows)
            {
                row.gameObject.SetActive(false);
                Destroy(row.gameObject);
            }
            rows.Clear();
            displayed = null;
            mangoCount.SetKey("map.golden_mangos", Services.Progression?.TotalMangos ?? 0, 93);
            GalleryEntries.Entry first = null;
            foreach (var entry in GalleryEntries.Read((GalleryEntries.Tab)tab))
            {
                first ??= entry;
                var row = UiFactory.MakeButton(content, "Entry_" + entry.Id, entry.NameKey, ButtonStyle.Blue,
                    new Vector2(810f, 84f), () => Open(entry), 36f);
                row.gameObject.AddComponent<ScrollFollow>().Scroll = list;
                var focus = row.gameObject.AddComponent<GalleryControl>();
                focus.Screen = this;
                focus.Entry = entry;
                rows.Add(row);
            }
            UiFactory.LinkVertical(rows.ToArray());
            for (int i = 0; i < tabs.Length; i++)
            {
                indicators[i].enabled = i == tab;
                tabs[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = i > 0 ? tabs[i - 1] : null,
                    selectOnRight = i + 1 < tabs.Length ? tabs[i + 1] : null,
                    selectOnDown = rows.Count > 0 ? rows[0] : back
                };
            }
            if (rows.Count > 0)
            {
                var firstNav = rows[0].navigation;
                firstNav.selectOnUp = tabs[tab];
                rows[0].navigation = firstNav;
                var last = rows[rows.Count - 1];
                var lastNav = last.navigation;
                lastNav.selectOnDown = back;
                last.navigation = lastNav;
            }
            back.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = rows.Count > 0 ? rows[rows.Count - 1] : tabs[tab] };
            Canvas.ForceUpdateCanvases();
            list.verticalNormalizedPosition = 1f;
            empty.gameObject.SetActive(first == null);
            Show(first);
            App.Select(tabs[tab]);
        }

        private void Show(GalleryEntries.Entry entry)
        {
            if (entry != null && displayed == entry)
                return;
            displayed = entry;
            var catalog = GameCatalog.Instance;
            bool model = entry?.Cosmetic != null;
            preview.gameObject.SetActive(model);
            modelImage.gameObject.SetActive(model);
            detailImage.sprite = entry?.Icon;
            detailImage.gameObject.SetActive(!model && detailImage.sprite != null);
            detailName.SetKey(entry?.NameKey);
            string description = entry?.DescriptionKey;
            if (model)
            {
                var wearer = catalog.FindCharacter("Alex");
                preview.Show(entry.Cosmetic, wearer, catalog.hatAnchors);
            }
            else if (entry?.Story != null)
                description = "gallery.replay";
            else if (!string.IsNullOrEmpty(entry?.MusicId))
                description = "gallery.listen";
            detailInfo.SetKey(description);
        }

        private void Open(GalleryEntries.Entry entry)
        {
            Show(entry);
            if (entry.Story != null && (vignette == null || !vignette.IsPlaying))
                vignette = StoryPlayer.Play(entry.Story, modal: true);
            else if (!string.IsNullOrEmpty(entry.MusicId))
                Services.Music?.Play(entry.MusicId);
        }
    }
}
