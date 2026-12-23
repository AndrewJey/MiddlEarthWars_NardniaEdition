using System;

namespace Middlearth.Domain
{
    public enum BattleOutcome
    {
        InProgress,
        Side0Wins,
        Side1Wins,
        Draw
    }

    public enum AttackOutcome
    {
        OutOfRange,
        Missed,
        Hit
    }

    public readonly struct AttackResult
    {
        public AttackResult(AttackOutcome outcome, int damage = 0, int selfDamage = 0, bool bleedApplied = false)
        {
            Outcome = outcome;
            Damage = damage;
            SelfDamage = selfDamage;
            BleedApplied = bleedApplied;
        }

        public AttackOutcome Outcome { get; }
        public int Damage { get; }
        public int SelfDamage { get; }
        public bool BleedApplied { get; }

        /// <summary>A miss costs the turn. Trying from out of range does not: no attack was made.</summary>
        public bool EndsTurn => Outcome != AttackOutcome.OutOfRange;
    }

    /// <summary>Turn-based duel. Knows the rules and nothing about how they are drawn.</summary>
    public sealed class Battle
    {
        private readonly Fighter[] _fighters;
        private readonly IRandomSource _random;

        public Battle(Fighter side0, Fighter side1, IRandomSource random, Arena arena = null)
        {
            _fighters = new[]
            {
                side0 ?? throw new ArgumentNullException(nameof(side0)),
                side1 ?? throw new ArgumentNullException(nameof(side1))
            };
            _random = random ?? throw new ArgumentNullException(nameof(random));
            Arena = arena ?? new Arena();
        }

        public SavedBattle Save(string name, DateTime now) => new SavedBattle
        {
            Name = name,
            SavedAt = Records.Stamp(now),
            ActiveSide = ActiveSide,
            TurnNumber = TurnNumber,
            Fighters = new[] { _fighters[0].Save(Arena.CellOf(0)), _fighters[1].Save(Arena.CellOf(1)) }
        };

        /// <summary>False when the file is damaged or does not fit this field.</summary>
        public static bool TryRestore(SavedBattle saved, IRandomSource random, int cells, int maxDistance, out Battle battle)
        {
            battle = null;
            if (saved?.Fighters == null || saved.Fighters.Length != 2 || saved.ActiveSide < 0 || saved.ActiveSide > 1 ||
                !Fighter.TryRestore(saved.Fighters[0], out var side0) || !Fighter.TryRestore(saved.Fighters[1], out var side1) ||
                !Arena.TryPlace(cells, maxDistance, saved.Fighters[0].Cell, saved.Fighters[1].Cell, out var arena))
            {
                return false;
            }

            battle = new Battle(side0, side1, random, arena) { ActiveSide = saved.ActiveSide, TurnNumber = Math.Max(1, saved.TurnNumber) };
            return true;
        }

        public Arena Arena { get; }
        public int ActiveSide { get; private set; }
        public int TurnNumber { get; private set; } = 1;
        public Fighter Active => _fighters[ActiveSide];
        public Fighter Opponent => _fighters[1 - ActiveSide];

        public Fighter FighterAt(int side) => _fighters[side];

        public BattleOutcome Outcome
        {
            get
            {
                var dead0 = _fighters[0].IsDead;
                var dead1 = _fighters[1].IsDead;
                if (dead0 && dead1)
                {
                    return BattleOutcome.Draw;
                }

                if (dead0)
                {
                    return BattleOutcome.Side1Wins;
                }

                return dead1 ? BattleOutcome.Side0Wins : BattleOutcome.InProgress;
            }
        }

        public bool CanAttack => CombatRules.CanReach(Active.Class, Arena.Distance);

        public AttackResult Attack()
        {
            if (!CanAttack)
            {
                return new AttackResult(AttackOutcome.OutOfRange);
            }

            if (_random.NextDouble() > CombatRules.HitChance(Active.Class, Opponent.Class))
            {
                return new AttackResult(AttackOutcome.Missed);
            }

            var damage = CombatRules.RollDamage(Active.Class, Arena.Distance, _random);
            Opponent.TakeDamage(damage);

            var bleeds = Active.Class == FighterClass.OrcAxe;
            if (bleeds)
            {
                Opponent.ApplyBleed(CombatRules.BleedTurns, CombatRules.BleedDamage);
            }

            var selfDamage = Active.Class == FighterClass.BeastFists ? CombatRules.FistsSelfDamage : 0;
            Active.TakeDamage(selfDamage);
            return new AttackResult(AttackOutcome.Hit, damage, selfDamage, bleeds);
        }

        /// <summary>Returns the health recovered immediately (0 when already at full health).</summary>
        public int Heal()
        {
            if (Active.LostHealth <= 0)
            {
                return 0;
            }

            CombatRules.RollHeal(Active.Class, _random, out var now, out var nextTurn);
            var healed = Active.Recover((int)Math.Round(Active.LostHealth * now));
            if (nextTurn > 0)
            {
                Active.ScheduleHeal(nextTurn);
            }

            return healed;
        }

        public MoveLimit Advance() => Arena.Advance(ActiveSide);

        public MoveLimit Retreat() => Arena.Retreat(ActiveSide);

        public TurnStartEffects NextTurn()
        {
            ActiveSide = 1 - ActiveSide;
            TurnNumber++;
            return Active.StartTurn();
        }
    }
}
