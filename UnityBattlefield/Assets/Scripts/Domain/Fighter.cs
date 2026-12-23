using System;

namespace Middlearth.Domain
{
    public sealed class Fighter
    {
        public const int BaseHealth = 100;
        public const int WaterElfHealth = 115;

        public Fighter(FighterClass fighterClass, string name)
        {
            Class = fighterClass;
            Name = name ?? string.Empty;
            MaxHealth = fighterClass == FighterClass.ElfWater ? WaterElfHealth : BaseHealth;
            Health = MaxHealth;
        }

        public FighterClass Class { get; }
        public string Name { get; }
        public int MaxHealth { get; }
        public int Health { get; private set; }
        public int BleedTurns { get; private set; }
        public int BleedDamage { get; private set; }
        public double PendingHealPercent { get; private set; }

        public bool IsDead => Health <= 0;
        public int LostHealth => MaxHealth - Health;

        public void TakeDamage(int amount) => Health = Math.Max(0, Health - Math.Max(0, amount));

        /// <summary>Returns the health actually recovered.</summary>
        public int Recover(int amount)
        {
            var before = Health;
            Health = Math.Min(MaxHealth, Health + Math.Max(0, amount));
            return Health - before;
        }

        public void ApplyBleed(int turns, int damagePerTurn)
        {
            BleedTurns = turns;
            BleedDamage = damagePerTurn;
        }

        public void ScheduleHeal(double percentOfLostHealth) => PendingHealPercent = percentOfLostHealth;

        public SavedFighter Save(int cell) => new SavedFighter
        {
            Class = Class.ToString(),
            Name = Name,
            Health = Health,
            BleedTurns = BleedTurns,
            BleedDamage = BleedDamage,
            PendingHealPercent = PendingHealPercent,
            Cell = cell
        };

        public static bool TryRestore(SavedFighter saved, out Fighter fighter)
        {
            fighter = null;
            if (saved == null || !FighterClassExtensions.TryRead(saved.Class, out var fighterClass))
            {
                return false;
            }

            var restored = new Fighter(fighterClass, saved.Name);
            if (saved.Health <= 0 || saved.Health > restored.MaxHealth)
            {
                return false;
            }

            restored.Health = saved.Health;
            restored.ApplyBleed(saved.BleedTurns, saved.BleedDamage);
            restored.ScheduleHeal(saved.PendingHealPercent);
            fighter = restored;
            return true;
        }

        /// <summary>Runs the lingering effects that trigger when this fighter's turn starts.</summary>
        public TurnStartEffects StartTurn()
        {
            var bleed = 0;
            if (BleedTurns > 0 && BleedDamage > 0)
            {
                bleed = BleedDamage;
                BleedTurns--;
                TakeDamage(bleed);
            }

            var healed = 0;
            if (PendingHealPercent > 0 && !IsDead)
            {
                healed = Recover((int)Math.Round(LostHealth * PendingHealPercent));
            }

            PendingHealPercent = 0;
            return new TurnStartEffects(bleed, healed);
        }
    }

    public readonly struct TurnStartEffects
    {
        public TurnStartEffects(int bleedDamage, int healed)
        {
            BleedDamage = bleedDamage;
            Healed = healed;
        }

        public int BleedDamage { get; }
        public int Healed { get; }
    }
}
