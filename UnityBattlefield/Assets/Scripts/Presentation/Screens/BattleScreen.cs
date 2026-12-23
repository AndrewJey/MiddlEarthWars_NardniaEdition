using System;
using Middlearth.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace Middlearth.Presentation
{
    /// <summary>Health bars, turn, what just happened and the actions.</summary>
    public sealed class BattleScreen
    {
        private sealed class ActionButton
        {
            public Button Button;
            public Text Hint;
        }

        private sealed class HealthBar
        {
            public Text Name;
            public Text Value;
            public RectTransform Fill;
            public Image FillImage;
            public Image Frame;
            public float Shown = 1;
            public float Target = 1;
        }

        private static readonly Color ActiveFrame = new Color(.52f, .36f, .13f, .97f);

        private readonly Kit _kit;
        private readonly HealthBar[] _bars = new HealthBar[2];
        private readonly Text _turn;
        private readonly Text _distance;
        private readonly Text _news;
        private readonly GameObject _newsPanel;
        private readonly ActionButton _attack;
        private readonly ActionButton _heal;
        private readonly ActionButton _advance;
        private readonly ActionButton _retreat;
        private readonly Button _save;
        private readonly Button _leave;

        public BattleScreen(Kit kit, Transform parent)
        {
            _kit = kit;
            Root = Kit.Group(parent, "Battle");
            for (var side = 0; side < 2; side++)
            {
                _bars[side] = Bar(side);
            }

            var center = Kit.Panel(Root, "Turn", Kit.Wood, Kit.Top, new Vector2(0, -72), new Vector2(600, 104));
            _turn = kit.Body(center.transform, 26, Kit.Gold, TextAnchor.MiddleCenter, Kit.Center, new Vector2(0, 21), new Vector2(580, 38));
            _distance = kit.Body(center.transform, 25, Kit.Cream, TextAnchor.MiddleCenter, Kit.Center, new Vector2(0, -22), new Vector2(580, 36));

            var news = Kit.Panel(Root, "News", new Color(.10f, .07f, .04f, .80f), Kit.Top, new Vector2(0, -168), new Vector2(1240, 76));
            _newsPanel = news.gameObject;
            _news = kit.Body(news.transform, 24, Kit.Cream, TextAnchor.MiddleCenter, Kit.Center, Vector2.zero, new Vector2(1200, 66));

            _leave = kit.Button(Root, "Leave", () => Texts.Menu, new Vector2(0, 1), new Vector2(145, -168), new Vector2(230, 68), Kit.Blue, () => LeavePressed?.Invoke(), 25);
            _save = kit.Button(Root, "Save", () => Texts.Save, new Vector2(1, 1), new Vector2(-145, -168), new Vector2(230, 68), Kit.Blue, () => SavePressed?.Invoke(), 25);

            _retreat = Action("Retreat", () => Texts.Retreat, -555, Kit.Blue, () => RetreatPressed?.Invoke());
            _attack = Action("Attack", () => Texts.Attack, -185, Kit.Red, () => AttackPressed?.Invoke());
            _heal = Action("Heal", () => Texts.Heal, 185, Kit.Green, () => HealPressed?.Invoke());
            _advance = Action("Advance", () => Texts.Advance, 555, Kit.Blue, () => AdvancePressed?.Invoke());
        }

        public RectTransform Root { get; }

        public event Action AttackPressed;
        public event Action HealPressed;
        public event Action AdvancePressed;
        public event Action RetreatPressed;
        public event Action SavePressed;
        public event Action LeavePressed;

        public void Open(Battle battle)
        {
            Tell(string.Empty);
            ShowActions(true);
            for (var side = 0; side < 2; side++)
            {
                var fighter = battle.FighterAt(side);
                _bars[side].Name.text = $"{fighter.Name}  ·  {Texts.Fighter(fighter.Class)}";
                _bars[side].Shown = fighter.Health / (float)fighter.MaxHealth;
            }

            Refresh(battle, false);
        }

        /// <summary>Says in words what just happened.</summary>
        public void Tell(string news)
        {
            _newsPanel.SetActive(news.Length > 0);
            _kit.Write(_news, news);
        }

        public void ShowActions(bool visible)
        {
            foreach (var button in new[] { _attack.Button, _heal.Button, _advance.Button, _retreat.Button, _save, _leave })
            {
                button.gameObject.SetActive(visible);
            }
        }

        /// <summary>Buttons are only enabled for moves the rules allow; the hint explains which limit was met.</summary>
        public void Refresh(Battle battle, bool waitingForPlayer)
        {
            for (var side = 0; side < 2; side++)
            {
                var fighter = battle.FighterAt(side);
                _bars[side].Target = fighter.Health / (float)fighter.MaxHealth;
                _bars[side].Value.text = $"{fighter.Health} / {fighter.MaxHealth}" + (fighter.BleedTurns > 0 ? "  ·  " + Texts.Bleeding : string.Empty);
                _bars[side].Frame.color = side == battle.ActiveSide ? ActiveFrame : Kit.Wood;
            }

            var arena = battle.Arena;
            _turn.text = Texts.Turn(battle.TurnNumber, battle.Active.Name);
            _distance.text = Texts.Distance(arena.Distance, arena.MaxDistance);
            Set(_attack, waitingForPlayer && battle.CanAttack, Texts.AttackHint(battle.CanAttack, battle.Active.Class.IsRanged()));
            Set(_heal, waitingForPlayer && battle.Active.LostHealth > 0, Texts.HealHint(battle.Active.LostHealth > 0));
            Set(_advance, waitingForPlayer && arena.AdvanceLimit() == MoveLimit.None, Texts.MoveHint(arena.AdvanceLimit()));
            Set(_retreat, waitingForPlayer && arena.RetreatLimit(battle.ActiveSide) == MoveLimit.None, Texts.MoveHint(arena.RetreatLimit(battle.ActiveSide)));
            _save.interactable = _leave.interactable = waitingForPlayer; // in the middle of an attack the turn is half done
        }

        public void Animate(float elapsed)
        {
            foreach (var bar in _bars)
            {
                bar.Shown = Mathf.MoveTowards(bar.Shown, bar.Target, elapsed * .7f);
                bar.Fill.anchorMax = new Vector2(Mathf.Max(.001f, bar.Shown), 1);
                bar.FillImage.color = Color.Lerp(new Color(.85f, .16f, .10f), new Color(.36f, .74f, .22f), Mathf.InverseLerp(.15f, .7f, bar.Shown));
            }
        }

        private static void Set(ActionButton action, bool enabled, string hint)
        {
            action.Button.interactable = enabled;
            action.Hint.text = hint;
        }

        private HealthBar Bar(int side)
        {
            var left = side == 0;
            var frame = Kit.Panel(Root, "Health " + side, Kit.Wood, new Vector2(left ? 0 : 1, 1), new Vector2(left ? 330 : -330, -72), new Vector2(600, 104));
            var bar = new HealthBar { Frame = frame };
            bar.Name = _kit.Body(frame.transform, 27, Kit.Cream, left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, Kit.Center, new Vector2(0, 25), new Vector2(552, 36));
            var track = Kit.Panel(frame.transform, "Track", Kit.Hollow, Kit.Center, new Vector2(0, -20), new Vector2(556, 38));
            var area = new GameObject("Area", typeof(RectTransform)).GetComponent<RectTransform>();
            Kit.Stretch(area, track.transform, 5);
            area.localScale = new Vector3(left ? 1 : -1, 1, 1);
            var fill = new GameObject("Fill", typeof(RectTransform)).AddComponent<Image>();
            fill.sprite = Textures.Square;
            Kit.Stretch(fill.rectTransform, area, 0);
            bar.Fill = fill.rectTransform;
            bar.FillImage = fill;
            bar.Value = _kit.Body(track.transform, 23, Color.white, TextAnchor.MiddleCenter, Kit.Center, Vector2.zero, new Vector2(500, 34));
            return bar;
        }

        private ActionButton Action(string buttonName, Func<string> words, float x, Color color, Action pressed)
        {
            var button = _kit.Button(Root, buttonName, words, Kit.Bottom, new Vector2(x, 72), new Vector2(350, 112), color, pressed);
            button.GetComponentInChildren<Text>().rectTransform.anchoredPosition = new Vector2(0, 17);
            var hint = _kit.Body(button.transform, 21, new Color(1, 1, 1, .85f), TextAnchor.MiddleCenter, Kit.Center, new Vector2(0, -31), new Vector2(330, 32));
            return new ActionButton { Button = button, Hint = hint };
        }
    }
}
