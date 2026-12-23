using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Middlearth.Presentation
{
    /// <summary>First screen: new match, saved battle, stats, rules, credits, language and night.</summary>
    public sealed class MenuScreen
    {
        // Each language is written in its own words, so players find theirs whatever is on screen.
        private static readonly (Language Language, string Name)[] Languages =
        {
            (Language.Spanish, "Español"), (Language.English, "English"), (Language.Portuguese, "Português"), (Language.Japanese, "日本語")
        };

        private readonly Dictionary<Language, Image> _languages = new Dictionary<Language, Image>();
        private readonly List<RectTransform> _options = new List<RectTransform>();
        private readonly GameObject _continue;
        private readonly Image _night;

        public MenuScreen(Kit kit, Transform parent)
        {
            Root = Kit.Group(parent, "Menu");
            Kit.Shade(Root, .45f);
            Hero("human_sword", -650);
            Hero("orc_hammer", 650);
            kit.Title(Root, 128, Kit.Top, new Vector2(0, -118), new Vector2(1500, 170)).text = Texts.Title;
            kit.Title(Root, 52, Kit.Top, new Vector2(0, -212), new Vector2(1000, 70)).text = Texts.Edition;
            kit.Caption(kit.Body(Root, 30, Kit.Cream, TextAnchor.MiddleCenter, Kit.Top, new Vector2(0, -268), new Vector2(1000, 44)), () => Texts.Subtitle);

            Option(kit, "NewGame", () => Texts.NewGame, Kit.Red, () => NewGamePressed?.Invoke());
            _continue = Option(kit, "Continue", () => Texts.Continue, Kit.Green, () => ContinuePressed?.Invoke()).gameObject;
            Option(kit, "Stats", () => Texts.Stats, Kit.Blue, () => StatsPressed?.Invoke());
            Option(kit, "Rules", () => Texts.Rules, Kit.Blue, () => RulesPressed?.Invoke());
            Option(kit, "Credits", () => Texts.Credits, Kit.Blue, () => CreditsPressed?.Invoke());

            for (var i = 0; i < Languages.Length; i++)
            {
                var (language, languageName) = Languages[i];
                _languages[language] = Choice(kit, language.ToString(), -470 + i * 188, 178, () => LanguagePicked?.Invoke(language), () => languageName);
            }

            _night = Choice(kit, "Night", 378, 330, () => NightPressed?.Invoke(), () => Texts.NightMode);
        }

        public RectTransform Root { get; }

        public event Action NewGamePressed;
        public event Action ContinuePressed;
        public event Action StatsPressed;
        public event Action RulesPressed;
        public event Action CreditsPressed;
        public event Action NightPressed;
        public event Action<Language> LanguagePicked;

        /// <summary>Like the original, the option to continue only exists when there is a saved battle.</summary>
        public void AllowContinue(bool allowed)
        {
            _continue.SetActive(allowed);
            var y = allowed ? 172f : 140f;
            foreach (var option in _options)
            {
                if (option.gameObject.activeSelf)
                {
                    option.anchoredPosition = new Vector2(0, y);
                    y -= 112;
                }
            }
        }

        public void MarkLanguage(Language chosen)
        {
            foreach (var language in _languages)
            {
                language.Value.color = language.Key == chosen ? Kit.Marked : Kit.Unmarked;
            }
        }

        public void MarkNight(bool on) => _night.color = on ? Kit.Marked : Kit.Unmarked;

        private Button Option(Kit kit, string optionName, Func<string> words, Color color, Action pressed)
        {
            var button = kit.Button(Root, optionName, words, Kit.Center, Vector2.zero, new Vector2(640, 98), color, pressed, 34);
            _options.Add((RectTransform)button.transform);
            return button;
        }

        private Image Choice(Kit kit, string choiceName, float x, float width, Action pressed, Func<string> words)
        {
            var button = kit.Button(Root, choiceName, null, Kit.Bottom, new Vector2(x, 62), new Vector2(width, 76), Color.white, pressed);
            kit.Caption(kit.Body(button.transform, 28, Color.white, TextAnchor.MiddleCenter, Kit.Center, Vector2.zero, new Vector2(width - 14, 64)), words);
            return button.GetComponent<Image>();
        }

        private void Hero(string sprite, float x)
        {
            var hero = Kit.Picture(Root, sprite, Kit.Bottom, new Vector2(x, 480), new Vector2(560, 840));
            hero.sprite = Resources.Load<Sprite>("Fighters/" + sprite);
        }
    }
}
