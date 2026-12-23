using System;

namespace Middlearth.Domain
{
    /// <summary>Damage, accuracy and healing numbers ported one to one from the MAUI GameService.</summary>
    public static class CombatRules
    {
        public const int BleedTurns = 2;
        public const int BleedDamage = 3;
        public const int FistsSelfDamage = 10;

        public static bool CanReach(FighterClass attacker, int distance) => distance <= 0 || attacker.IsRanged();

        public static double HitChance(FighterClass attacker, FighterClass defender)
        {
            var chance = attacker == FighterClass.ElfEarth ? 0.95 : 0.85;
            return defender == FighterClass.ElfAir ? chance - 0.15 : chance;
        }

        public static int RollDamage(FighterClass attacker, int distance, IRandomSource random)
        {
            switch (attacker)
            {
                case FighterClass.HumanSword:
                {
                    var roll = random.Next(1, 6);
                    return roll + (int)Math.Round(roll * 0.2);
                }
                case FighterClass.HumanSniper:
                    return distance > 0 ? random.Next(10, 21) : random.Next(1, 6);
                case FighterClass.ElfFire:
                    return (int)Math.Round(random.Next(1, 6) * 1.4);
                case FighterClass.ElfEarth:
                    return random.Next(1, 6) + 1;
                case FighterClass.ElfAir:
                {
                    var roll = random.Next(1, 6);
                    return distance > 0 ? (int)Math.Round(roll * 1.15) : roll;
                }
                case FighterClass.OrcHammer:
                    return random.Next(2, 8);
                case FighterClass.BeastFists:
                    return random.Next(20, 31);
                case FighterClass.BeastSword:
                    return random.Next(1, 11);
                default: // ElfWater, OrcAxe
                    return random.Next(1, 6);
            }
        }

        /// <summary>Share of the lost health recovered now, and at the start of the next own turn.</summary>
        public static void RollHeal(FighterClass healer, IRandomSource random, out double now, out double nextTurn)
        {
            nextTurn = 0;
            if (healer.IsHuman())
            {
                now = Range(random, 0.42, 0.48);
            }
            else if (healer == FighterClass.ElfWater)
            {
                now = Range(random, 0.75, 0.90);
            }
            else if (healer.IsElf())
            {
                now = 0.65;
            }
            else if (healer.IsOrc())
            {
                now = Range(random, 0.25, 0.45);
                nextTurn = Range(random, 0.05, 0.25);
            }
            else
            {
                now = 0.50;
            }
        }

        private static double Range(IRandomSource random, double min, double max) => min + random.NextDouble() * (max - min);
    }
}
