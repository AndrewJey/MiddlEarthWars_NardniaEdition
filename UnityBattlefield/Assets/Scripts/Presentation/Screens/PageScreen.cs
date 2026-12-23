using System;
using UnityEngine;
using UnityEngine.UI;

namespace Middlearth.Presentation
{
    /// <summary>A sheet that scrolls: stats, saved battles, rules and credits.</summary>
    public sealed class PageScreen
    {
        private readonly Kit _kit;
        private readonly Text _title;
        private readonly ScrollRect _scroll;

        public PageScreen(Kit kit, Transform parent)
        {
            _kit = kit;
            Root = Kit.Group(parent, "Page");
            Kit.Shade(Root, .60f);
            _title = kit.Title(Root, 78, Kit.Top, new Vector2(0, -80), new Vector2(1700, 110));
            var sheet = Kit.Panel(Root, "Sheet", Kit.Wood, Kit.Center, new Vector2(0, 8), new Vector2(1500, 770));
            sheet.raycastTarget = true; // dragging anywhere on the sheet scrolls it

            var window = new GameObject("Window", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            Kit.Stretch(window, sheet.transform, 14);
            window.offsetMax = new Vector2(-46, -14);
            var bar = Bar(sheet.transform);

            _scroll = sheet.gameObject.AddComponent<ScrollRect>();
            _scroll.viewport = window;
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = 60;
            _scroll.verticalScrollbar = bar;
            _scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            kit.Button(Root, "PageBack", () => Texts.Back, Kit.Bottom, new Vector2(0, 74), new Vector2(460, 92), Kit.Blue, () => BackPressed?.Invoke());
        }

        public RectTransform Root { get; }

        public event Action BackPressed;

        /// <summary>Starts an empty sheet.</summary>
        public void Open(string title)
        {
            _kit.Write(_title, title);
            if (_scroll.content)
            {
                _scroll.content.gameObject.SetActive(false); // Destroy waits until the end of the frame
                UnityEngine.Object.Destroy(_scroll.content.gameObject);
            }

            var content = Column(_scroll.viewport, "Content", 26, 16);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = Vector2.one;
            content.pivot = Kit.Top;
            content.anchoredPosition = content.sizeDelta = Vector2.zero;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _scroll.content = content;
        }

        public void Heading(string words) => _kit.Paragraph(_scroll.content, 40, Kit.Gold, words, true);

        public void Paragraph(string words) => _kit.Paragraph(_scroll.content, 27, Kit.Cream, words);

        /// <summary>One entry of a list. With an action it is also a button.</summary>
        public void Row(string rowName, string title, string details, Action pressed = null)
        {
            var row = Kit.Panel(_scroll.content, rowName, pressed == null ? Kit.DarkWood : Kit.Blue, Kit.Center, Vector2.zero, Vector2.zero);
            Stack(row.gameObject, 18, 6);
            _kit.Paragraph(row.transform, 30, Kit.Gold, title);
            _kit.Paragraph(row.transform, 25, Kit.Cream, details);
            if (pressed != null)
            {
                Kit.Press(row, pressed);
            }
        }

        private static RectTransform Column(Transform parent, string columnName, int margin, float gap)
        {
            var column = new GameObject(columnName, typeof(RectTransform)).GetComponent<RectTransform>();
            column.SetParent(parent, false);
            Stack(column.gameObject, margin, gap);
            return column;
        }

        private static void Stack(GameObject target, int margin, float gap)
        {
            var layout = target.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(margin, margin, margin, margin);
            layout.spacing = gap;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
        }

        private static Scrollbar Bar(Transform sheet)
        {
            var track = Kit.Panel(sheet, "Scroll", Kit.Hollow, Kit.Center, Vector2.zero, Vector2.zero);
            track.raycastTarget = true;
            var place = track.rectTransform;
            place.anchorMin = new Vector2(1, 0);
            place.anchorMax = Vector2.one;
            place.offsetMin = new Vector2(-38, 16);
            place.offsetMax = new Vector2(-16, -16);
            var handle = Kit.Panel(track.transform, "Handle", Kit.Marked, Kit.Center, Vector2.zero, Vector2.zero);
            handle.raycastTarget = true;
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            return bar;
        }
    }
}
