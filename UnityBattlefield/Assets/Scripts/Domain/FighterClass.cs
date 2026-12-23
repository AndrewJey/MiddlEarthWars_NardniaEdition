namespace Middlearth.Domain
{
    /// <summary>Every playable race + weapon/element combination of the original game.</summary>
    public enum FighterClass
    {
        HumanSword,
        HumanSniper,
        ElfFire,
        ElfEarth,
        ElfAir,
        ElfWater,
        OrcAxe,
        OrcHammer,
        BeastFists,
        BeastSword
    }

    public static class FighterClassExtensions
    {
        public static bool IsHuman(this FighterClass c) => c == FighterClass.HumanSword || c == FighterClass.HumanSniper;

        public static bool IsElf(this FighterClass c) => c >= FighterClass.ElfFire && c <= FighterClass.ElfWater;

        public static bool IsOrc(this FighterClass c) => c == FighterClass.OrcAxe || c == FighterClass.OrcHammer;

        /// <summary>Only the sniper rifle and air magic reach an opponent across a gap.</summary>
        public static bool IsRanged(this FighterClass c) => c == FighterClass.HumanSniper || c == FighterClass.ElfAir;
    }
}
