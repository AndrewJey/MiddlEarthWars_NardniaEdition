using System;

namespace Middlearth.Domain
{
    /// <summary>A battle as it is written to disk. Public fields, because that is what Unity's JSON reads and writes.</summary>
    [Serializable]
    public sealed class SavedBattle
    {
        public string Name;
        public string SavedAt;
        public int ActiveSide;
        public int TurnNumber;
        public SavedFighter[] Fighters;
    }

    [Serializable]
    public sealed class SavedFighter
    {
        /// <summary>The name of the <see cref="FighterClass"/>, so adding classes does not change old files.</summary>
        public string Class;

        public string Name;
        public int Health;
        public int BleedTurns;
        public int BleedDamage;
        public double PendingHealPercent;
        public int Cell;
    }
}
