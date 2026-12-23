using System;
using System.Collections.Generic;
using Middlearth.Domain;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Middlearth.Presentation
{
    /// <summary>Interface built from code: character selection, health bars, action buttons and result.</summary>
    public sealed class Hud : MonoBehaviour
    {
        private static readonly Color Wood = new Color(.20f, .14f, .085f, .94f);
        private static readonly Color Gold = new Color(1, .86f, .52f);
        private static readonly Color Cream = new Color(.96f, .92f, .82f);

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

        private Font _title;
        private Font _body;
        private RectTransform _selection;
        private RectTransform _battle;
        private RectTransform _result;
        private Text _turn;
        private Text _distance;
        private Text _resultText;
        private readonly HealthBar[] _bars = new HealthBar[2];
        private readonly Image[] _portraits = new Image[2];
        private readonly Text[] _portraitNames = new Text[2];
        private readonly Dictionary<FighterClass, Image>[] _picks = { new Dictionary<FighterClass, Image>(), new Dictionary<FighterClass, Image>() };
        private ActionButton _attack;
        private ActionButton _heal;
        private ActionButton _advance;
        private ActionButton _retreat;

        public event Action AttackPressed;
        public event Action HealPressed;
        public event Action AdvancePressed;
        public event Action RetreatPressed;
        public event Action FightPressed;
        public event Action RematchPressed;
        public event Action ChoosePressed;
        public event Action<int, FighterClass> FighterPicked;

        public void Build(Camera uiCamera, Font title, Font body)
        {
            _title = title;
            _body = body;
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = uiCamera;
            canvas.planeDistance = 5;
            canvas.sortingOrder = 100;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // never less than 1920x1080 units, so nothing is cut
            gameObject.AddComponent<GraphicRaycaster>();
            if (!FindAnyObjectByType<EventSystem>())
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            }

            BuildBattle();
            BuildResult();
            BuildSelection();
        }

        public void ShowSelection()
        {
            _selection.gameObject.SetActive(true);
            _battle.gameObject.SetActive(false);
            _result.gameObject.SetActive(false);
        }

        public void ShowBattle(Battle battle)
        {
            _selection.gameObject.SetActive(false);
            _battle.gameObject.SetActive(true);
            _result.gameObject.SetActive(false);
            ShowActions(true);
            for (var side = 0; side < 2; side++)
            {
                _bars[side].Name.text = $"{Texts.Player(side)}  ·  {battle.FighterAt(side).Name}";
                _bars[side].Shown = 1;
            }

            Refresh(battle, false);
        }

        public void ShowResult(string message)
        {
            ShowActions(false);
            _resultText.text = message;
            _result.gameObject.SetActive(true);
        }

        public void MarkPick(int side, FighterClass picked)
        {
            foreach (var pick in _picks[side])
            {
                pick.Value.color = pick.Key == picked ? Gold : new Color(.32f, .24f, .15f, .95f);
            }

            var rig = FighterRig.For(picked);
            _portraits[side].sprite = Resources.Load<Sprite>("Fighters/" + rig.Sprite);
            _portraits[side].rectTransform.localScale = new Vector3(rig.WeaponSide * (side == 0 ? 1 : -1), 1, 1);
            _portraitNames[side].text = rig.Name;
        }

        /// <summary>Buttons are only enabled for moves the rules allow; the hint explains which limit was met.</summary>
        public void Refresh(Battle battle, bool waitingForPlayer)
        {
            for (var side = 0; side < 2; side++)
            {
                var fighter = battle.FighterAt(side);
                _bars[side].Target = fighter.Health / (float)fighter.MaxHealth;
                _bars[side].Value.text = $"{fighter.Health} / {fighter.MaxHealth}" + (fighter.BleedTurns > 0 ? "  ·  Sangrando" : string.Empty);
                _bars[side].Frame.color = side == battle.ActiveSide ? new Color(.52f, .36f, .13f, .97f) : Wood;
            }

            var arena = battle.Arena;
            _turn.text = Texts.Turn(battle.TurnNumber, battle.ActiveSide, battle.Active.Name);
            _distance.text = Texts.Distance(arena.Distance, arena.MaxDistance);
            Set(_attack, waitingForPlayer && battle.CanAttack, Texts.AttackHint(battle.CanAttack, battle.Active.Class.IsRanged()));
            Set(_heal, waitingForPlayer && battle.Active.LostHealth > 0, battle.Active.LostHealth > 0 ? "Recupera vida" : Texts.FullHealth);
            Set(_advance, waitingForPlayer && arena.AdvanceLimit() == MoveLimit.None, Texts.MoveHint(arena.AdvanceLimit()));
            Set(_retreat, waitingForPlayer && arena.RetreatLimit(battle.ActiveSide) == MoveLimit.None, Texts.MoveHint(arena.RetreatLimit(battle.ActiveSide)));
        }

        private void Update()
        {
            foreach (var bar in _bars)
            {
                if (bar == null)
                {
                    continue;
                }

                bar.Shown = Mathf.MoveTowards(bar.Shown, bar.Target, Time.deltaTime * .7f);
                bar.Fill.anchorMax = new Vector2(Mathf.Max(.001f, bar.Shown), 1);
                bar.FillImage.color = Color.Lerp(new Color(.85f, .16f, .10f), new Color(.36f, .74f, .22f), Mathf.InverseLerp(.15f, .7f, bar.Shown));
            }
        }

        private void ShowActions(bool visible)
        {
            foreach (var action in new[] { _attack, _heal, _advance, _retreat })
            {
                action.Button.gameObject.SetActive(visible);
            }
        }

        private static void Set(ActionButton action, bool enabled, string hint)
        {
            action.Button.interactable = enabled;
            action.Hint.text = hint;
        }

        private void BuildBattle()
        {
            _battle = Group("Battle");
            for (var side = 0; side < 2; side++)
            {
                var left = side == 0;
                var frame = Panel(_battle, "Health " + side, Wood, new Vector2(left ? 0 : 1, 1), new Vector2(left ? 330 : -330, -72), new Vector2(600, 104));
                var bar = new HealthBar { Frame = frame };
                bar.Name = Label(frame.transform, _body, 27, Cream, left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, new Vector2(.5f, .5f), new Vector2(0, 25), new Vector2(552, 36));
                var track = Panel(frame.transform, "Track", new Color(.06f, .045f, .03f, 1), new Vector2(.5f, .5f), new Vector2(0, -20), new Vector2(556, 38));
                var area = new GameObject("Area", typeof(RectTransform)).GetComponent<RectTransform>();
                Stretch(area, track.transform, 5);
                area.localScale = new Vector3(left ? 1 : -1, 1, 1);
                var fill = new GameObject("Fill", typeof(RectTransform)).AddComponent<Image>();
                fill.sprite = Textures.Square;
                Stretch(fill.rectTransform, area, 0);
                bar.Fill = fill.rectTransform;
                bar.FillImage = fill;
                bar.Value = Label(track.transform, _body, 23, Color.white, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), Vector2.zero, new Vector2(500, 34));
                _bars[side] = bar;
            }

            var center = Panel(_battle, "Turn", Wood, new Vector2(.5f, 1), new Vector2(0, -72), new Vector2(600, 104));
            _turn = Label(center.transform, _body, 26, Gold, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(0, 21), new Vector2(580, 38));
            _distance = Label(center.transform, _body, 25, Cream, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(0, -22), new Vector2(580, 36));

            _retreat = Action("Retreat", Texts.Retreat, -555, new Color(.25f, .33f, .42f, .97f), () => RetreatPressed?.Invoke());
            _attack = Action("Attack", Texts.Attack, -185, new Color(.56f, .17f, .10f, .97f), () => AttackPressed?.Invoke());
            _heal = Action("Heal", Texts.Heal, 185, new Color(.20f, .42f, .16f, .97f), () => HealPressed?.Invoke());
            _advance = Action("Advance", Texts.Advance, 555, new Color(.25f, .33f, .42f, .97f), () => AdvancePressed?.Invoke());
        }

        private void BuildResult()
        {
            _result = Group("Result");
            var panel = Panel(_result, "Message", new Color(.14f, .09f, .05f, .96f), new Vector2(.5f, .5f), new Vector2(0, 268), new Vector2(1180, 250));
            _resultText = Label(panel.transform, _title, 66, Gold, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(0, 54), new Vector2(1120, 100));
            Button(panel.transform, "Rematch", Texts.Rematch, new Vector2(-215, -62), new Vector2(390, 88), new Color(.56f, .17f, .10f, 1), () => RematchPressed?.Invoke());
            Button(panel.transform, "Choose", Texts.Choose, new Vector2(215, -62), new Vector2(390, 88), new Color(.25f, .33f, .42f, 1), () => ChoosePressed?.Invoke());
        }

        private void BuildSelection()
        {
            _selection = Group("Selection");
            var shade = new GameObject("Shade", typeof(RectTransform)).AddComponent<Image>();
            shade.color = new Color(.02f, .035f, .015f, .60f);
            Stretch(shade.rectTransform, _selection, -20);
            Label(_selection, _title, 96, Gold, TextAnchor.MiddleCenter, new Vector2(.5f, 1), new Vector2(0, -84), new Vector2(1300, 130)).text = Texts.Title;
            Label(_selection, _body, 32, Cream, TextAnchor.MiddleCenter, new Vector2(.5f, 1), new Vector2(0, -164), new Vector2(1000, 46)).text = Texts.Subtitle;

            var classes = (FighterClass[])Enum.GetValues(typeof(FighterClass));
            for (var side = 0; side < 2; side++)
            {
                var player = side;
                var x = side == 0 ? -480 : 480;
                var card = Panel(_selection, "Player " + side, Wood, new Vector2(.5f, .5f), new Vector2(x, -18), new Vector2(900, 690));
                Label(card.transform, _body, 34, Gold, TextAnchor.MiddleCenter, new Vector2(.5f, 1), new Vector2(0, -38), new Vector2(800, 48)).text = Texts.Player(side);

                var portraitX = side == 0 ? -262 : 262;
                var portrait = new GameObject("Portrait", typeof(RectTransform)).AddComponent<Image>();
                portrait.preserveAspect = true;
                portrait.raycastTarget = false;
                Place(portrait.rectTransform, card.transform, new Vector2(.5f, .5f), new Vector2(portraitX, 4), new Vector2(360, 535));
                _portraits[side] = portrait;
                _portraitNames[side] = Label(card.transform, _body, 30, Cream, TextAnchor.MiddleCenter, new Vector2(.5f, 0), new Vector2(portraitX, 44), new Vector2(370, 44));

                for (var i = 0; i < classes.Length; i++)
                {
                    var picked = classes[i];
                    var gridX = (side == 0 ? 60 : -340) + i % 3 * 142;
                    var gridY = 186 - i / 3 * 150;
                    var button = Button(card.transform, picked.ToString(), string.Empty, new Vector2(gridX, gridY), new Vector2(132, 140), Color.white, () => FighterPicked?.Invoke(player, picked));
                    _picks[side][picked] = button.GetComponent<Image>();
                    var window = new GameObject("Window", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
                    Stretch(window, button.transform, 8);
                    var face = new GameObject("Face", typeof(RectTransform)).AddComponent<Image>();
                    face.sprite = Resources.Load<Sprite>("Fighters/" + FighterRig.For(picked).Sprite);
                    face.preserveAspect = true;
                    face.raycastTarget = false;
                    var focus = FaceOffset(picked);
                    Place(face.rectTransform, window, new Vector2(.5f, 1), focus, new Vector2(300, 450));
                }
            }

            Button(_selection, "Fight", Texts.Fight, new Vector2(0, -455), new Vector2(440, 104), new Color(.56f, .17f, .10f, 1), () => FightPressed?.Invoke(), 42);
        }

        /// <summary>Centres each thumbnail on the face: the paintings do not share the same head position.</summary>
        private static Vector2 FaceOffset(FighterClass fighter)
        {
            Vector2 face;
            switch (fighter)
            {
                case FighterClass.HumanSword: face = new Vector2(540, 215); break;
                case FighterClass.HumanSniper: face = new Vector2(505, 175); break;
                case FighterClass.ElfFire: face = new Vector2(545, 200); break;
                case FighterClass.ElfEarth: face = new Vector2(520, 180); break;
                case FighterClass.ElfAir: face = new Vector2(530, 190); break;
                case FighterClass.ElfWater: face = new Vector2(520, 220); break;
                case FighterClass.OrcAxe: face = new Vector2(510, 190); break;
                case FighterClass.OrcHammer: face = new Vector2(570, 250); break;
                case FighterClass.BeastFists: face = new Vector2(495, 200); break;
                default: face = new Vector2(480, 215); break;
            }

            const float scale = 450f / 1536f;
            return new Vector2((512 - face.x) * scale - 5, (face.y - 768) * scale - 54);
        }

        private ActionButton Action(string buttonName, string text, float x, Color color, Action pressed)
        {
            var button = Button(_battle, buttonName, text, Vector2.zero, new Vector2(350, 112), color, pressed, 38);
            var place = (RectTransform)button.transform;
            place.anchorMin = place.anchorMax = new Vector2(.5f, 0);
            place.anchoredPosition = new Vector2(x, 72);
            button.GetComponentInChildren<Text>().rectTransform.anchoredPosition = new Vector2(0, 17);
            var hint = Label(button.transform, _body, 21, new Color(1, 1, 1, .85f), TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(0, -31), new Vector2(330, 32));
            return new ActionButton { Button = button, Hint = hint };
        }

        private RectTransform Group(string groupName)
        {
            var group = new GameObject(groupName, typeof(RectTransform)).GetComponent<RectTransform>();
            Stretch(group, transform, 0);
            return group;
        }

        private Button Button(Transform parent, string buttonName, string text, Vector2 position, Vector2 size, Color color, Action pressed, int fontSize = 34)
        {
            var image = Panel(parent, buttonName, color, new Vector2(.5f, .5f), position, size);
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
            if (text.Length > 0)
            {
                Label(image.transform, _body, fontSize, Color.white, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), Vector2.zero, size - new Vector2(20, 10)).text = text;
            }

            return button;
        }

        private static Image Panel(Transform parent, string panelName, Color color, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var image = new GameObject(panelName, typeof(RectTransform)).AddComponent<Image>();
            image.sprite = Textures.Panel;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
            Place(image.rectTransform, parent, anchor, position, size);
            return image;
        }

        private static Text Label(Transform parent, Font font, int size, Color color, TextAnchor alignment, Vector2 anchor, Vector2 position, Vector2 area)
        {
            var text = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 12;
            text.resizeTextMaxSize = size;
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .7f);
            shadow.effectDistance = new Vector2(2, -2);
            Place(text.rectTransform, parent, anchor, position, area);
            return text;
        }

        private static void Place(RectTransform rect, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect, Transform parent, float margin)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * margin;
            rect.offsetMax = Vector2.one * -margin;
        }
    }
}
