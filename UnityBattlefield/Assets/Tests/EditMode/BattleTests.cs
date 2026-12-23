using System.Collections.Generic;
using Middlearth.Domain;
using NUnit.Framework;

namespace Middlearth.Domain.Tests
{
    public class BattleTests
    {
        /// <summary>Always hits unless told otherwise and rolls the lowest or highest value.</summary>
        private sealed class FixedRandom : IRandomSource
        {
            private readonly bool _max;
            private readonly double _real;

            public FixedRandom(bool max = false, double real = 0)
            {
                _max = max;
                _real = real;
            }

            public int Next(int minInclusive, int maxExclusive) => _max ? maxExclusive - 1 : minInclusive;

            public double NextDouble() => _real;
        }

        private static Battle Duel(FighterClass a, FighterClass b, IRandomSource random, int distance = 0) =>
            new Battle(new Fighter(a, "A"), new Fighter(b, "B"), random, new Arena(8, distance));

        // Ranges documented in the original game; the sword must keep the numbers of the shotgun it replaces.
        private static IEnumerable<TestCaseData> DamageRanges()
        {
            yield return new TestCaseData(FighterClass.HumanSword, 0, 1, 6);
            yield return new TestCaseData(FighterClass.HumanSniper, 0, 1, 5);
            yield return new TestCaseData(FighterClass.HumanSniper, 2, 10, 20);
            yield return new TestCaseData(FighterClass.ElfFire, 0, 1, 7);
            yield return new TestCaseData(FighterClass.ElfEarth, 0, 2, 6);
            yield return new TestCaseData(FighterClass.ElfAir, 0, 1, 5);
            yield return new TestCaseData(FighterClass.ElfAir, 1, 1, 6);
            yield return new TestCaseData(FighterClass.ElfWater, 0, 1, 5);
            yield return new TestCaseData(FighterClass.OrcAxe, 0, 1, 5);
            yield return new TestCaseData(FighterClass.OrcHammer, 0, 2, 7);
            yield return new TestCaseData(FighterClass.BeastFists, 0, 20, 30);
            yield return new TestCaseData(FighterClass.BeastSword, 0, 1, 10);
        }

        [TestCaseSource(nameof(DamageRanges))]
        public void DamageMatchesTheOriginalRanges(FighterClass attacker, int distance, int min, int max)
        {
            Assert.That(Duel(attacker, FighterClass.HumanSword, new FixedRandom(), distance).Attack().Damage, Is.EqualTo(min));
            Assert.That(Duel(attacker, FighterClass.HumanSword, new FixedRandom(true), distance).Attack().Damage, Is.EqualTo(max));
        }

        [TestCase(FighterClass.HumanSniper, true)]
        [TestCase(FighterClass.ElfAir, true)]
        [TestCase(FighterClass.HumanSword, false)]
        [TestCase(FighterClass.ElfFire, false)]
        [TestCase(FighterClass.OrcHammer, false)]
        [TestCase(FighterClass.BeastFists, false)]
        public void OnlySniperAndAirMagicReachAcrossAGap(FighterClass attacker, bool reaches)
        {
            var battle = Duel(attacker, FighterClass.OrcAxe, new FixedRandom(), 1);
            Assert.That(battle.CanAttack, Is.EqualTo(reaches));
            Assert.That(battle.Attack().Outcome, Is.EqualTo(reaches ? AttackOutcome.Hit : AttackOutcome.OutOfRange));
        }

        [TestCase(FighterClass.HumanSword, FighterClass.OrcAxe, .85)]
        [TestCase(FighterClass.ElfEarth, FighterClass.OrcAxe, .95)]
        [TestCase(FighterClass.HumanSword, FighterClass.ElfAir, .70)]
        [TestCase(FighterClass.ElfEarth, FighterClass.ElfAir, .80)]
        public void AccuracyAndDodgeMatchTheOriginal(FighterClass attacker, FighterClass defender, double chance)
        {
            Assert.That(CombatRules.HitChance(attacker, defender), Is.EqualTo(chance).Within(1e-9));
            Assert.That(Duel(attacker, defender, new FixedRandom(real: chance - .001)).Attack().Outcome, Is.EqualTo(AttackOutcome.Hit));
            Assert.That(Duel(attacker, defender, new FixedRandom(real: chance + .001)).Attack().Outcome, Is.EqualTo(AttackOutcome.Missed));
        }

        [TestCase(FighterClass.HumanSword, 24)]
        [TestCase(FighterClass.ElfWater, 45)]
        public void HealRecoversUpToTheMaximumShareOfFiftyLostPoints(FighterClass healer, int expected)
        {
            var battle = Duel(healer, FighterClass.HumanSword, new FixedRandom(real: .9999));
            battle.Active.TakeDamage(50);
            Assert.That(battle.Heal(), Is.EqualTo(expected));
        }

        [Test]
        public void MissDealsNoDamageAndCostsTheTurn()
        {
            var battle = Duel(FighterClass.OrcHammer, FighterClass.HumanSword, new FixedRandom(real: 0.99));
            var result = battle.Attack();
            Assert.That(result.Outcome, Is.EqualTo(AttackOutcome.Missed));
            Assert.That(result.EndsTurn, Is.True);
            Assert.That(battle.Opponent.Health, Is.EqualTo(100));
        }

        [Test]
        public void AnAttackOutOfRangeIsNotAMissAndKeepsTheTurn()
        {
            var result = Duel(FighterClass.OrcHammer, FighterClass.HumanSword, new FixedRandom(), 1).Attack();
            Assert.That(result.Outcome, Is.EqualTo(AttackOutcome.OutOfRange));
            Assert.That(result.EndsTurn, Is.False);
        }

        [Test]
        public void AxeBleedsForTwoTurns()
        {
            var battle = Duel(FighterClass.OrcAxe, FighterClass.HumanSword, new FixedRandom());
            Assert.That(battle.Attack().BleedApplied, Is.True);
            Assert.That(battle.NextTurn().BleedDamage, Is.EqualTo(3));
            battle.NextTurn();
            Assert.That(battle.NextTurn().BleedDamage, Is.EqualTo(3));
            battle.NextTurn();
            Assert.That(battle.NextTurn().BleedDamage, Is.Zero);
            Assert.That(battle.FighterAt(1).Health, Is.EqualTo(100 - 1 - 6));
        }

        [Test]
        public void FistsHurtTheAttacker()
        {
            var battle = Duel(FighterClass.BeastFists, FighterClass.HumanSword, new FixedRandom());
            Assert.That(battle.Attack().SelfDamage, Is.EqualTo(10));
            Assert.That(battle.Active.Health, Is.EqualTo(90));
        }

        [TestCase(FighterClass.HumanSword, 21)]
        [TestCase(FighterClass.ElfFire, 32)]
        [TestCase(FighterClass.ElfWater, 38)]
        [TestCase(FighterClass.OrcAxe, 12)]
        [TestCase(FighterClass.BeastSword, 25)]
        public void HealRecoversTheMinimumShareOfFiftyLostPoints(FighterClass healer, int expected)
        {
            var battle = Duel(healer, FighterClass.HumanSword, new FixedRandom());
            battle.Active.TakeDamage(50);
            Assert.That(battle.Heal(), Is.EqualTo(expected));
        }

        [Test]
        public void OrcPotionKeepsHealingOnTheNextOwnTurn()
        {
            var battle = Duel(FighterClass.OrcAxe, FighterClass.HumanSword, new FixedRandom(real: 0.5));
            battle.Active.TakeDamage(50);
            Assert.That(battle.Heal(), Is.EqualTo(18));
            battle.NextTurn();
            Assert.That(battle.NextTurn().Healed, Is.EqualTo(5));
        }

        [Test]
        public void WaterElfStartsWithMoreHealth()
        {
            Assert.That(new Fighter(FighterClass.ElfWater, "W").MaxHealth, Is.EqualTo(115));
            Assert.That(new Fighter(FighterClass.HumanSword, "H").MaxHealth, Is.EqualTo(100));
        }

        [Test]
        public void ReportsWinnerAndDraw()
        {
            var battle = Duel(FighterClass.BeastFists, FighterClass.BeastFists, new FixedRandom());
            Assert.That(battle.Outcome, Is.EqualTo(BattleOutcome.InProgress));
            battle.FighterAt(1).TakeDamage(200);
            Assert.That(battle.Outcome, Is.EqualTo(BattleOutcome.Side0Wins));
            battle.FighterAt(0).TakeDamage(200);
            Assert.That(battle.Outcome, Is.EqualTo(BattleOutcome.Draw));
        }
    }
}
