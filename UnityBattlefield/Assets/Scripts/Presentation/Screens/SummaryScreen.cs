using System;
using Middlearth.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace Middlearth.Presentation
{
    /// <summary>Who won and how both players ended.</summary>
    public sealed class SummaryScreen
    {
        private readonly Kit _kit;
        private readonly Text _message;
        private readonly Text[] _players = new Text[2];

        public SummaryScreen(Kit kit, Transform parent)
        {
            _kit = kit;
            Root = Kit.Group(parent, "Summary");
            var panel = Kit.Panel(Root, "Message", Kit.DarkWood, Kit.Top, new Vector2(0, -232), new Vector2(1240, 196)).transform;
            _message = kit.Title(panel, 62, Kit.Top, new Vector2(0, -52), new Vector2(1180, 86));
            for (var side = 0; side < 2; side++)
            {
                _players[side] = kit.Body(panel, 27, Kit.Cream, TextAnchor.MiddleCenter, Kit.Top, new Vector2(0, -116 - 40 * side), new Vector2(1180, 38));
            }

            // At the bottom, where the actions were, so the winner is in full view.
            Option(kit, "Rematch", () => Texts.Rematch, -693, Kit.Red, () => RematchPressed?.Invoke());
            Option(kit, "Choose", () => Texts.Choose, -231, Kit.Blue, () => ChoosePressed?.Invoke());
            Option(kit, "ViewStats", () => Texts.ViewStats, 231, Kit.Blue, () => StatsPressed?.Invoke());
            Option(kit, "ToMenu", () => Texts.BackToMenu, 693, Kit.Blue, () => MenuPressed?.Invoke());
        }

        public RectTransform Root { get; }

        public event Action RematchPressed;
        public event Action ChoosePressed;
        public event Action StatsPressed;
        public event Action MenuPressed;

        public void Fill(Battle battle)
        {
            _kit.Write(_message, Message(battle));
            for (var side = 0; side < 2; side++)
            {
                _players[side].text = Texts.Remaining(battle.FighterAt(side));
            }
        }

        private void Option(Kit kit, string optionName, Func<string> words, float x, Color color, Action pressed) =>
            kit.Button(Root, optionName, words, Kit.Bottom, new Vector2(x, 72), new Vector2(446, 104), color, pressed, 30);

        private static string Message(Battle battle)
        {
            switch (battle.Outcome)
            {
                case BattleOutcome.Side0Wins: return Texts.Winner(battle.FighterAt(0));
                case BattleOutcome.Side1Wins: return Texts.Winner(battle.FighterAt(1));
                default: return Texts.Draw;
            }
        }
    }
}
