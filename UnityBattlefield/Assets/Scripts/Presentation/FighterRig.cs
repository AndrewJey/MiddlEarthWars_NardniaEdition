using System.Collections.Generic;
using Middlearth.Domain;
using UnityEngine;

namespace Middlearth.Presentation
{
    public enum AttackStyle
    {
        Slash,
        Smash,
        Punch,
        Shot,
        Cast
    }

    /// <summary>
    /// How a painted character bends. Coordinates are pixels of the original 1024x1536 portrait,
    /// so they can be read directly from the artwork.
    /// </summary>
    public sealed class FighterRig
    {
        public string Sprite;
        public AttackStyle Style;
        public Color Accent;

        /// <summary>Side the weapon points to in the painting: 1 = right, -1 = left.</summary>
        public int WeaponSide;

        public float GroundY;
        public float HipY;

        /// <summary>Column between both legs.</summary>
        public float LegSplitX;

        /// <summary>Long robes hide the legs, so they sway instead of striding.</summary>
        public bool Robe;

        /// <summary>Arm and weapon from one end to the other: x, y and thickness (radius) at each point.</summary>
        public Vector3[] WeaponLine;

        public Vector2 ArmPivot;
        public Vector2 WeaponTip;

        /// <summary>Width of the blend between the weapon and the body: small keeps the body still.</summary>
        public float ArmSoftness = 40;

        /// <summary>Weapon rotation in degrees: positive raises it, negative brings it down.</summary>
        public float Windup;
        public float Strike;

        /// <summary>Sound of the swing, the shot or the spell, and the one of its blow. Healing depends on the race.</summary>
        public string Launch;
        public string Impact;
        public string Healing;

        private static readonly Dictionary<FighterClass, FighterRig> Catalog = new Dictionary<FighterClass, FighterRig>
        {
            [FighterClass.HumanSword] = new FighterRig
            {
                Sprite = "human_sword", Style = AttackStyle.Slash, Accent = new Color(.86f, .87f, .92f), WeaponSide = 1,
                GroundY = 1470, HipY = 960, LegSplitX = 512, WeaponLine = new[] { new Vector3(240, 752, 30), new Vector3(975, 398, 30) },
                ArmPivot = new Vector2(400, 670), WeaponTip = new Vector2(970, 398), ArmSoftness = 180, Windup = 16, Strike = -20,
                Launch = "swing", Impact = "blade_hit", Healing = "eat"
            },
            [FighterClass.HumanSniper] = new FighterRig
            {
                Sprite = "human_sniper", Style = AttackStyle.Shot, Accent = new Color(1f, .82f, .45f), WeaponSide = 1,
                GroundY = 1480, HipY = 850, LegSplitX = 465, WeaponLine = new[] { new Vector3(200, 880, 40), new Vector3(960, 105, 40) },
                ArmPivot = new Vector2(430, 640), WeaponTip = new Vector2(962, 105), ArmSoftness = 190, Windup = -13, Strike = -5,
                Launch = "shot", Impact = "bullet_hit", Healing = "eat"
            },
            [FighterClass.ElfFire] = new FighterRig
            {
                Sprite = "elf_fire", Style = AttackStyle.Cast, Accent = new Color(1f, .48f, .12f), WeaponSide = -1,
                GroundY = 1500, HipY = 860, LegSplitX = 560, Robe = true, WeaponLine = new[] { new Vector3(235, 40, 60), new Vector3(235, 200, 115), new Vector3(240, 370, 30), new Vector3(242, 1490, 22) },
                ArmPivot = new Vector2(240, 560), WeaponTip = new Vector2(232, 210), ArmSoftness = 45, Windup = 9, Strike = -15,
                Launch = "fire", Impact = "fire_hit", Healing = "spell"
            },
            [FighterClass.ElfEarth] = new FighterRig
            {
                Sprite = "elf_earth", Style = AttackStyle.Cast, Accent = new Color(.62f, .86f, .25f), WeaponSide = -1,
                GroundY = 1510, HipY = 860, LegSplitX = 548, WeaponLine = new[] { new Vector3(350, 520, 50), new Vector3(285, 880, 42), new Vector3(120, 1270, 95) },
                ArmPivot = new Vector2(365, 450), WeaponTip = new Vector2(120, 1270), ArmSoftness = 36, Windup = -8, Strike = 20,
                Launch = "earth", Impact = "earth_hit", Healing = "spell"
            },
            [FighterClass.ElfAir] = new FighterRig
            {
                Sprite = "elf_air", Style = AttackStyle.Cast, Accent = new Color(.70f, .92f, 1f), WeaponSide = -1,
                GroundY = 1475, HipY = 850, LegSplitX = 535, WeaponLine = new[] { new Vector3(255, 40, 100), new Vector3(250, 160, 145), new Vector3(258, 330, 35), new Vector3(262, 1440, 22) },
                ArmPivot = new Vector2(258, 560), WeaponTip = new Vector2(250, 165), ArmSoftness = 45, Windup = 9, Strike = -15,
                Launch = "air", Impact = "air_hit", Healing = "spell"
            },
            [FighterClass.ElfWater] = new FighterRig
            {
                Sprite = "elf_water", Style = AttackStyle.Cast, Accent = new Color(.25f, .74f, 1f), WeaponSide = -1,
                GroundY = 1490, HipY = 760, LegSplitX = 540, Robe = true, WeaponLine = new[] { new Vector3(178, 60, 50), new Vector3(178, 210, 85), new Vector3(188, 380, 25), new Vector3(195, 1440, 20) },
                ArmPivot = new Vector2(188, 640), WeaponTip = new Vector2(178, 150), ArmSoftness = 40, Windup = 9, Strike = -15,
                Launch = "water", Impact = "water_hit", Healing = "spell"
            },
            [FighterClass.OrcAxe] = new FighterRig
            {
                Sprite = "orc_axe", Style = AttackStyle.Slash, Accent = new Color(.95f, .35f, .28f), WeaponSide = -1,
                GroundY = 1470, HipY = 900, LegSplitX = 545, WeaponLine = new[] { new Vector3(890, 710, 45), new Vector3(260, 1110, 45) },
                ArmPivot = new Vector2(740, 810), WeaponTip = new Vector2(240, 1130), ArmSoftness = 145, Windup = -5, Strike = 15,
                Launch = "swing_heavy", Impact = "axe_hit", Healing = "potion"
            },
            [FighterClass.OrcHammer] = new FighterRig
            {
                Sprite = "orc_hammer", Style = AttackStyle.Smash, Accent = new Color(.98f, .72f, .30f), WeaponSide = -1,
                GroundY = 1385, HipY = 850, LegSplitX = 610, WeaponLine = new[] { new Vector3(425, 520, 60), new Vector3(345, 800, 55), new Vector3(215, 890, 60), new Vector3(145, 950, 165) },
                ArmPivot = new Vector2(445, 470), WeaponTip = new Vector2(120, 960), ArmSoftness = 45, Windup = -10, Strike = 27,
                Launch = "swing_heavy", Impact = "hammer_hit", Healing = "potion"
            },
            [FighterClass.BeastFists] = new FighterRig
            {
                Sprite = "beast_fists", Style = AttackStyle.Punch, Accent = new Color(1f, .93f, .80f), WeaponSide = 1,
                GroundY = 1440, HipY = 880, LegSplitX = 545, WeaponLine = new[] { new Vector3(770, 500, 85), new Vector3(815, 700, 85), new Vector3(775, 930, 95) },
                ArmPivot = new Vector2(740, 430), WeaponTip = new Vector2(790, 930), ArmSoftness = 40, Windup = -9, Strike = 25,
                Launch = "swing_heavy", Impact = "fist_hit", Healing = "sleep"
            },
            [FighterClass.BeastSword] = new FighterRig
            {
                Sprite = "beast_sword", Style = AttackStyle.Slash, Accent = new Color(.35f, .80f, 1f), WeaponSide = -1,
                GroundY = 1485, HipY = 840, LegSplitX = 575, WeaponLine = new[] { new Vector3(385, 540, 50), new Vector3(330, 800, 48), new Vector3(45, 1320, 48) },
                ArmPivot = new Vector2(400, 480), WeaponTip = new Vector2(45, 1320), ArmSoftness = 34, Windup = -10, Strike = 30,
                Launch = "swing", Impact = "blade_hit", Healing = "sleep"
            }
        };

        public static FighterRig For(FighterClass fighterClass) => Catalog[fighterClass];
    }
}
