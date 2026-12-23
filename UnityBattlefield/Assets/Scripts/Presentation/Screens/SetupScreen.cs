using System;
using System.Collections.Generic;
using Middlearth.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace Middlearth.Presentation
{
    /// <summary>Each player writes a name and picks a fighter (race and weapon, or element).</summary>
    public sealed class SetupScreen
    {
        public const int NameLimit = 20;

        private readonly Image[] _portraits = new Image[2];
        private readonly Text[] _fighterNames = new Text[2];
        private readonly Text[] _details = new Text[2];
        private readonly InputField[] _names = new InputField[2];
        private readonly FighterClass[] _picked = new FighterClass[2];
        private readonly Dictionary<FighterClass, Image>[] _picks = { new Dictionary<FighterClass, Image>(), new Dictionary<FighterClass, Image>() };

        public SetupScreen(Kit kit, Transform parent)
        {
            Root = Kit.Group(parent, "Setup");
            Kit.Shade(Root, .60f);
            kit.Caption(kit.Title(Root, 84, Kit.Top, new Vector2(0, -84), new Vector2(1500, 120)), () => Texts.SetUp);

            var classes = (FighterClass[])Enum.GetValues(typeof(FighterClass));
            for (var side = 0; side < 2; side++)
            {
                var player = side;
                var left = side == 0;
                var card = Kit.Panel(Root, "Player " + side, Kit.Wood, Kit.Center, new Vector2(left ? -480 : 480, 6), new Vector2(900, 730));
                kit.Caption(kit.Title(card.transform, 44, Kit.Top, new Vector2(-300, -56), new Vector2(260, 60)), () => Texts.Player(player));
                _names[side] = kit.Field(card.transform, "Name " + side, () => Texts.NameHint(player), Kit.Top, new Vector2(138, -56), new Vector2(570, 68), NameLimit);

                var portraitX = left ? -262 : 262;
                _portraits[side] = Kit.Picture(card.transform, "Portrait", Kit.Center, new Vector2(portraitX, -14), new Vector2(350, 510));
                _fighterNames[side] = kit.Body(card.transform, 30, Kit.Cream, TextAnchor.MiddleCenter, Kit.Bottom, new Vector2(portraitX, 66), new Vector2(370, 40));
                _details[side] = kit.Body(card.transform, 23, Kit.Gold, TextAnchor.MiddleCenter, Kit.Bottom, new Vector2(portraitX, 32), new Vector2(370, 32));
                kit.Caption(_fighterNames[side], () => Texts.Fighter(_picked[player]));
                kit.Caption(_details[side], () => Texts.RaceAndWeapon(_picked[player]));

                for (var i = 0; i < classes.Length; i++)
                {
                    var picked = classes[i];
                    var place = new Vector2((left ? 60 : -340) + i % 3 * 142, 178 - i / 3 * 150);
                    var button = kit.Button(card.transform, picked.ToString(), null, Kit.Center, place, new Vector2(132, 140), Color.white, () => FighterPicked?.Invoke(player, picked));
                    _picks[side][picked] = button.GetComponent<Image>();
                    var window = new GameObject("Window", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
                    Kit.Stretch(window, button.transform, 8);
                    var face = Kit.Picture(window, "Face", Kit.Top, FaceOffset(picked), new Vector2(300, 450));
                    face.sprite = Resources.Load<Sprite>("Fighters/" + FighterRig.For(picked).Sprite);
                }
            }

            kit.Button(Root, "Back", () => Texts.Back, Kit.Bottom, new Vector2(-560, 84), new Vector2(420, 92), Kit.Blue, () => BackPressed?.Invoke(), 30);
            kit.Button(Root, "Fight", () => Texts.Fight, Kit.Bottom, new Vector2(0, 84), new Vector2(460, 108), Kit.Red, () => FightPressed?.Invoke(), 42);
            kit.Button(Root, "Load", () => Texts.LoadBattle, Kit.Bottom, new Vector2(560, 84), new Vector2(420, 92), Kit.Blue, () => LoadPressed?.Invoke(), 30);
        }

        public RectTransform Root { get; }

        public event Action FightPressed;
        public event Action BackPressed;
        public event Action LoadPressed;
        public event Action<int, FighterClass> FighterPicked;

        public string NameOf(int side) => _names[side].text;

        public void WriteName(int side, string name) => _names[side].text = name;

        /// <summary>Ends the writing of a name and keeps it. Says whether one was being written.</summary>
        public bool StopWriting()
        {
            var written = Array.Find(_names, name => name.isFocused);
            if (written == null)
            {
                return false;
            }

            written.DeactivateInputField(); // on a phone this also puts the keyboard away
            return true;
        }

        public void MarkPick(int side, FighterClass picked)
        {
            foreach (var pick in _picks[side])
            {
                pick.Value.color = pick.Key == picked ? Kit.Gold : Kit.Unmarked;
            }

            var rig = FighterRig.For(picked);
            _portraits[side].sprite = Resources.Load<Sprite>("Fighters/" + rig.Sprite);
            _portraits[side].rectTransform.localScale = new Vector3(rig.WeaponSide * (side == 0 ? 1 : -1), 1, 1);
            _picked[side] = picked;
            _fighterNames[side].text = Texts.Fighter(picked);
            _details[side].text = Texts.RaceAndWeapon(picked);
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
    }
}
