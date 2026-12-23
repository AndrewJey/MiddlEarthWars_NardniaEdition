using System;
using System.Linq;
using Middlearth.Domain;
using NUnit.Framework;

namespace Middlearth.Domain.Tests
{
    public class SavedBattleTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 23, 15, 30, 0, DateTimeKind.Utc);

        private sealed class AlwaysHits : IRandomSource
        {
            public int Next(int minInclusive, int maxExclusive) => minInclusive;

            public double NextDouble() => 0;
        }

        private static Battle New(FighterClass first, FighterClass second, int distance = 0) => new Battle(
            new Fighter(first, "Ana"), new Fighter(second, "Luis"), new AlwaysHits(), new Arena(startDistance: distance));

        private static bool Restore(SavedBattle saved, out Battle battle) =>
            Battle.TryRestore(saved, new AlwaysHits(), Arena.DefaultCells, Arena.DefaultMaxDistance, out battle);

        [Test]
        public void ASavedBattleGoesOnWhereItWas()
        {
            var battle = New(FighterClass.OrcAxe, FighterClass.OrcHammer, 1);
            battle.Advance();
            battle.NextTurn();
            battle.Attack();
            battle.NextTurn();
            battle.Attack();
            battle.NextTurn();
            battle.Heal();
            battle.NextTurn();

            Assert.That(Restore(battle.Save("Domingo", Now), out var restored));
            Assert.That(restored.TurnNumber, Is.EqualTo(battle.TurnNumber));
            Assert.That(restored.ActiveSide, Is.EqualTo(battle.ActiveSide));
            Assert.That(restored.Arena.Distance, Is.EqualTo(battle.Arena.Distance));
            for (var side = 0; side < 2; side++)
            {
                var before = battle.FighterAt(side);
                var after = restored.FighterAt(side);
                Assert.That(after.Class, Is.EqualTo(before.Class));
                Assert.That(after.Name, Is.EqualTo(before.Name));
                Assert.That(after.Health, Is.EqualTo(before.Health));
                Assert.That(after.MaxHealth, Is.EqualTo(before.MaxHealth));
                Assert.That(after.BleedTurns, Is.EqualTo(before.BleedTurns));
                Assert.That(after.BleedDamage, Is.EqualTo(before.BleedDamage));
                Assert.That(after.PendingHealPercent, Is.EqualTo(before.PendingHealPercent));
                Assert.That(restored.Arena.CellOf(side), Is.EqualTo(battle.Arena.CellOf(side)));
            }

            Assert.That(restored.FighterAt(1).BleedTurns, Is.GreaterThan(0), "the bleeding goes on too");
            Assert.That(restored.FighterAt(1).PendingHealPercent, Is.GreaterThan(0), "and so does the potion");
        }

        [Test]
        public void ASavedBattleRemembersItsNameAndDate()
        {
            var saved = New(FighterClass.HumanSword, FighterClass.BeastSword).Save("Domingo", Now);
            Assert.That(saved.Name, Is.EqualTo("Domingo"));
            Assert.That(Records.When(saved.SavedAt), Is.EqualTo(Now));
        }

        [Test]
        public void FightersAreSavedByNameSoNewOnesDoNotMixThemUp() =>
            Assert.That(New(FighterClass.HumanSword, FighterClass.OrcHammer).Save("", Now).Fighters.Select(f => f.Class),
                Is.EqualTo(new[] { "HumanSword", "OrcHammer" }));

        [Test]
        public void ADamagedFileIsRefusedInsteadOfBreakingTheGame()
        {
            void Refused(string why, Action<SavedBattle> damage)
            {
                var saved = New(FighterClass.HumanSword, FighterClass.OrcHammer, 2).Save("x", Now);
                damage(saved);
                Assert.That(Restore(saved, out _), Is.False, why);
            }

            Assert.That(Restore(null, out _), Is.False);
            Refused("no fighters", s => s.Fighters = null);
            Refused("one fighter", s => s.Fighters = new[] { s.Fighters[0] });
            Refused("empty fighter", s => s.Fighters[1] = null);
            Refused("unknown class", s => s.Fighters[0].Class = "Dragon");
            Refused("class written as a number", s => s.Fighters[0].Class = "99");
            Refused("dead fighter", s => s.Fighters[0].Health = 0);
            Refused("too much health", s => s.Fighters[0].Health = 101);
            Refused("outside the field", s => s.Fighters[1].Cell = Arena.DefaultCells);
            Refused("same cell", s => s.Fighters[1].Cell = s.Fighters[0].Cell);
            Refused("too far apart", s => { s.Fighters[0].Cell = 0; s.Fighters[1].Cell = 7; });
            Refused("nobody's turn", s => s.ActiveSide = 2);
        }

        [Test]
        public void EveryBattleCountsForBothPlayers()
        {
            var records = new Records();
            var battle = New(FighterClass.HumanSword, FighterClass.ElfFire);
            battle.Opponent.TakeDamage(500);
            records.Register(battle, Now);

            var ana = records.Players.Single(p => p.Name == "Ana");
            var luis = records.Players.Single(p => p.Name == "Luis");
            Assert.That((ana.Wins, ana.Losses, ana.Draws), Is.EqualTo((1, 0, 0)));
            Assert.That((luis.Wins, luis.Losses, luis.Draws), Is.EqualTo((0, 1, 0)));
            Assert.That(luis.LastClass, Is.EqualTo("ElfFire"));

            var match = records.Matches.Single();
            Assert.That(match.Winner, Is.Zero);
            Assert.That(match.Names, Is.EqualTo(new[] { "Ana", "Luis" }));
            Assert.That(match.Health, Is.EqualTo(new[] { 100, 0 }));
            Assert.That(Records.When(match.PlayedAt), Is.EqualTo(Now));
        }

        [Test]
        public void ADrawIsADrawForBoth()
        {
            var records = new Records();
            var battle = New(FighterClass.HumanSword, FighterClass.ElfFire);
            battle.Active.TakeDamage(500);
            battle.Opponent.TakeDamage(500);
            records.Register(battle, Now);
            Assert.That(records.Players.Select(p => (p.Wins, p.Losses, p.Draws)), Is.All.EqualTo((0, 0, 1)));
            Assert.That(records.Matches.Single().Winner, Is.EqualTo(MatchRecord.Draw));
        }

        [Test]
        public void TheSamePlayerKeepsOneRecordWithTheLastFighter()
        {
            var records = new Records();
            foreach (var fighter in new[] { FighterClass.HumanSword, FighterClass.OrcAxe })
            {
                var battle = New(fighter, FighterClass.ElfFire);
                battle.Opponent.TakeDamage(500);
                records.Register(battle, Now);
            }

            Assert.That(records.Players, Has.Count.EqualTo(2));
            var ana = records.Ranking().First();
            Assert.That((ana.Name, ana.Wins, ana.LastClass), Is.EqualTo(("Ana", 2, "OrcAxe")), "most wins first");
            Assert.That(records.Matches, Has.Count.EqualTo(2));
        }

        [Test]
        public void ABattleInProgressIsNotRegistered()
        {
            var records = new Records();
            records.Register(New(FighterClass.HumanSword, FighterClass.ElfFire), Now);
            Assert.That(records.Players, Is.Empty);
            Assert.That(records.Matches, Is.Empty);
        }
    }
}
