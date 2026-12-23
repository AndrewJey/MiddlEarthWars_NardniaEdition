using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Middlearth.Presentation
{
    /// <summary>The pieces every screen is made of. Remembers which texts change with the language.</summary>
    public sealed class Kit
    {
        public static readonly Color Wood = new Color(.20f, .14f, .085f, .94f);
        public static readonly Color DarkWood = new Color(.14f, .09f, .05f, .96f);
        public static readonly Color Hollow = new Color(.06f, .045f, .03f, 1);
        public static readonly Color Gold = new Color(1, .86f, .52f);
        public static readonly Color Cream = new Color(.96f, .92f, .82f);
        public static readonly Color Red = new Color(.56f, .17f, .10f, 1);
        public static readonly Color Blue = new Color(.25f, .33f, .42f, 1);
        public static readonly Color Green = new Color(.20f, .42f, .16f, 1);
        public static readonly Color Unmarked = new Color(.32f, .24f, .15f, .95f);
        public static readonly Color Marked = new Color(.62f, .42f, .12f, 1);

        public static readonly Vector2 Center = new Vector2(.5f, .5f);
        public static readonly Vector2 Top = new Vector2(.5f, 1);
        public static readonly Vector2 Bottom = new Vector2(.5f, 0);

        private readonly Font _title;
        private readonly Font _button;
        private readonly Font _body;
        private readonly Font _accents;
        private readonly List<(Text Label, Func<string> Words)> _captions = new List<(Text, Func<string>)>();
        private readonly Dictionary<Text, Font> _fonts = new Dictionary<Text, Font>();

        public Kit(Font title, Font button, Font body, Font accents)
        {
            _title = title;
            _button = button;
            _body = body;
            _accents = accents;
        }

        /// <summary>Writes every caption again in the current language.</summary>
        public void Translate()
        {
            foreach (var (label, words) in _captions)
            {
                Write(label, words());
            }
        }

        /// <summary>Keeps the label in the language of the game.</summary>
        public Text Caption(Text label, Func<string> words)
        {
            _captions.Add((label, words));
            return label;
        }

        /// <summary>The title and button fonts only have the letters of English, so words with accents change to a font that has them all.</summary>
        public void Write(Text label, string words)
        {
            var font = _fonts[label];
            label.font = font != _body && words.Any(letter => letter >= 'À' && letter <= 'ÿ') ? _accents : font;
            label.text = words;
        }

        public Text Title(Transform parent, int size, Vector2 anchor, Vector2 position, Vector2 area) =>
            Label(parent, _title, size, Gold, TextAnchor.MiddleCenter, anchor, position, area);

        public Text Body(Transform parent, int size, Color color, TextAnchor alignment, Vector2 anchor, Vector2 position, Vector2 area) =>
            Label(parent, _body, size, color, alignment, anchor, position, area);

        /// <summary>Text of any length: it keeps its size and grows downwards. For lists and pages.</summary>
        public Text Paragraph(Transform parent, int size, Color color, string words, bool heading = false)
        {
            var text = Label(parent, heading ? _title : _body, size, color, TextAnchor.UpperLeft, Center, Vector2.zero, Vector2.zero);
            text.resizeTextForBestFit = false;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            Write(text, words);
            return text;
        }

        public Button Button(Transform parent, string buttonName, Func<string> words, Vector2 anchor, Vector2 position, Vector2 size, Color color, Action pressed, int fontSize = 32)
        {
            var image = Panel(parent, buttonName, color, anchor, position, size);
            var button = Press(image, pressed);
            if (words != null)
            {
                Caption(Label(image.transform, _button, fontSize, Color.white, TextAnchor.MiddleCenter, Center, Vector2.zero, size - new Vector2(20, 10)), words);
            }

            return button;
        }

        /// <summary>Makes a panel react to clicks and touches.</summary>
        public static Button Press(Image image, Action pressed)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f);
            colors.pressedColor = new Color(.75f, .75f, .75f);
            colors.disabledColor = new Color(.42f, .42f, .42f, .80f);
            colors.colorMultiplier = 1;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => pressed());
            return button;
        }

        /// <summary>A place to type one line.</summary>
        public InputField Field(Transform parent, string fieldName, Func<string> hint, Vector2 anchor, Vector2 position, Vector2 size, int limit)
        {
            var image = Panel(parent, fieldName, Hollow, anchor, position, size);
            image.raycastTarget = true;
            var area = size - new Vector2(36, 12);
            var placeholder = Body(image.transform, 28, new Color(Cream.r, Cream.g, Cream.b, .45f), TextAnchor.MiddleLeft, Center, Vector2.zero, area);
            if (hint != null)
            {
                Caption(placeholder, hint);
            }

            var text = Body(image.transform, 30, Cream, TextAnchor.MiddleLeft, Center, Vector2.zero, area);
            text.resizeTextForBestFit = false; // the caret needs letters that keep their size
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var field = image.gameObject.AddComponent<InputField>();
            field.textComponent = text;
            field.placeholder = placeholder;
            field.characterLimit = limit;
            field.customCaretColor = true;
            field.caretColor = Gold;
            field.caretWidth = 3;
            field.selectionColor = new Color(.62f, .42f, .12f, .7f);
            field.navigation = new Navigation { mode = Navigation.Mode.None };
            return field;
        }

        public static Image Panel(Transform parent, string panelName, Color color, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var image = new GameObject(panelName, typeof(RectTransform)).AddComponent<Image>();
            image.sprite = Textures.Panel;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
            Place(image.rectTransform, parent, anchor, position, size);
            return image;
        }

        /// <summary>Covers everything behind it, for the eyes and for the clicks.</summary>
        public static void Shade(Transform parent, float darkness)
        {
            var shade = new GameObject("Shade", typeof(RectTransform)).AddComponent<Image>();
            shade.color = new Color(.02f, .035f, .015f, darkness);
            Stretch(shade.rectTransform, parent, -20);
        }

        public static Image Picture(Transform parent, string pictureName, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var image = new GameObject(pictureName, typeof(RectTransform)).AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            Place(image.rectTransform, parent, anchor, position, size);
            return image;
        }

        public static RectTransform Group(Transform parent, string groupName)
        {
            var group = new GameObject(groupName, typeof(RectTransform)).GetComponent<RectTransform>();
            Stretch(group, parent, 0);
            return group;
        }

        public static void Place(RectTransform rect, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = Center;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        public static void Stretch(RectTransform rect, Transform parent, float margin)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * margin;
            rect.offsetMax = Vector2.one * -margin;
        }

        private Text Label(Transform parent, Font font, int size, Color color, TextAnchor alignment, Vector2 anchor, Vector2 position, Vector2 area)
        {
            var text = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = font == _body ? FontStyle.Bold : FontStyle.Normal; // the others are heavy already
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.supportRichText = false; // players write their names: "<size=300>" must be just a strange name
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 12;
            text.resizeTextMaxSize = size;
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .7f);
            shadow.effectDistance = new Vector2(2, -2);
            Place(text.rectTransform, parent, anchor, position, area);
            _fonts[text] = font;
            return text;
        }
    }
}
