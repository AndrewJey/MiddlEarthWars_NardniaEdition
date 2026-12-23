using System;
using UnityEngine;
using UnityEngine.UI;

namespace Middlearth.Presentation
{
    /// <summary>A question or a notice over any screen. While it is open nothing behind it answers.</summary>
    public sealed class Dialog
    {
        private static readonly Vector2 Size = new Vector2(1000, 460);

        private readonly Kit _kit;
        private readonly RectTransform _panel;
        private readonly Text _title;
        private readonly Text _message;
        private readonly InputField _field;
        private readonly RectTransform _accept;
        private readonly RectTransform _cancel;
        private readonly Text _acceptWords;
        private Action<string> _accepted;

        public Dialog(Kit kit, Transform parent)
        {
            _kit = kit;
            Root = Kit.Group(parent, "Dialog");
            Kit.Shade(Root, .72f);
            _panel = Kit.Panel(Root, "Question", Kit.DarkWood, Kit.Center, Vector2.zero, Size).rectTransform;
            _title = kit.Title(_panel, 54, Kit.Top, new Vector2(0, -62), new Vector2(940, 80));
            _message = kit.Body(_panel, 29, Kit.Cream, TextAnchor.MiddleCenter, Kit.Top, new Vector2(0, -158), new Vector2(920, 100));
            _field = kit.Field(_panel, "Answer", null, Kit.Top, new Vector2(0, -256), new Vector2(880, 72), 0);
            _field.onSubmit.AddListener(_ => Accept());
            _accept = (RectTransform)kit.Button(_panel, "Accept", () => Texts.Accept, Kit.Bottom, Vector2.zero, new Vector2(400, 88), Kit.Red, Accept, 30).transform;
            _cancel = (RectTransform)kit.Button(_panel, "Cancel", () => Texts.Cancel, Kit.Bottom, new Vector2(-225, 72), new Vector2(400, 88), Kit.Blue, Close, 30).transform;
            _acceptWords = _accept.GetComponentInChildren<Text>();
            Close();
        }

        public RectTransform Root { get; }
        public bool Open => Root.gameObject.activeSelf;

        /// <summary>A notice with a single button.</summary>
        public void Tell(string title, string message) => Show(title, message, Texts.Accept, false, null, 0, null);

        public void Ask(string title, string message, string accept, Action accepted) =>
            Show(title, message, accept, true, null, 0, _ => accepted());

        /// <summary>Asks for one line of text and starts with <paramref name="initial"/> written.</summary>
        public void AskText(string title, string message, string accept, string initial, int limit, Action<string> accepted) =>
            Show(title, message, accept, true, initial, limit, accepted);

        public void Close()
        {
            _accepted = null;
            Root.gameObject.SetActive(false);
        }

        private void Accept()
        {
            if (!Open)
            {
                return;
            }

            var accepted = _accepted;
            var answer = _field.text;
            Close(); // first, because the answer may open another one
            accepted?.Invoke(answer);
        }

        private void Show(string title, string message, string accept, bool canCancel, string initial, int limit, Action<string> accepted)
        {
            _accepted = accepted;
            _kit.Write(_title, title);
            _kit.Write(_message, message);
            _kit.Write(_acceptWords, accept);
            _cancel.gameObject.SetActive(canCancel);
            _accept.anchoredPosition = new Vector2(canCancel ? 225 : 0, 72);
            var writes = initial != null;
            // A question that is answered by writing goes to the top, because the keyboard of a phone covers the rest.
            _panel.anchorMin = _panel.anchorMax = writes ? Kit.Top : Kit.Center;
            _panel.anchoredPosition = new Vector2(0, writes ? -Size.y / 2 - 10 : 60);
            _field.gameObject.SetActive(writes);
            _field.characterLimit = limit;
            _field.text = initial ?? string.Empty;
            Root.gameObject.SetActive(true);
            if (writes)
            {
                _field.ActivateInputField();
            }
        }
    }
}
