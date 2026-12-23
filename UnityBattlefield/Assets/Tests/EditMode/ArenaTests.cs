using Middlearth.Domain;
using NUnit.Framework;

namespace Middlearth.Domain.Tests
{
    public class ArenaTests
    {
        [Test]
        public void StartsAtDistanceTwoWithBothFightersInsideTheField()
        {
            var arena = new Arena();
            Assert.That(arena.Distance, Is.EqualTo(2));
            Assert.That(arena.CellOf(0), Is.EqualTo(2));
            Assert.That(arena.CellOf(1), Is.EqualTo(5));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void AdvanceStopsFaceToFace(int side)
        {
            var arena = new Arena();
            Assert.That(arena.Advance(side), Is.EqualTo(MoveLimit.None));
            Assert.That(arena.Advance(side), Is.EqualTo(MoveLimit.None));
            var cell = arena.CellOf(side);

            Assert.That(arena.Advance(side), Is.EqualTo(MoveLimit.FaceToFace));
            Assert.That(arena.Distance, Is.Zero);
            Assert.That(arena.CellOf(side), Is.EqualTo(cell));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void RetreatStopsAtMaximumDistance(int side)
        {
            var arena = new Arena();
            Assert.That(arena.Retreat(side), Is.EqualTo(MoveLimit.None));
            var cell = arena.CellOf(side);

            Assert.That(arena.Retreat(side), Is.EqualTo(MoveLimit.MaxDistance));
            Assert.That(arena.Distance, Is.EqualTo(3));
            Assert.That(arena.CellOf(side), Is.EqualTo(cell));
        }

        [TestCase(0, 0)]
        [TestCase(1, 7)]
        public void RetreatStopsAtTheEdgeOfTheField(int side, int edge)
        {
            var arena = new Arena();
            for (var i = 0; i < 20 && arena.CellOf(side) != edge; i++)
            {
                arena.Advance(1 - side);
                arena.Retreat(side);
            }

            Assert.That(arena.CellOf(side), Is.EqualTo(edge));
            Assert.That(arena.Retreat(side), Is.EqualTo(MoveLimit.FieldEdge));
            Assert.That(arena.CellOf(side), Is.EqualTo(edge));
        }

        [Test]
        public void RandomWalkNeverLeavesTheFieldNorCrossesTheFighters()
        {
            var random = new SystemRandomSource(1234);
            var arena = new Arena();
            for (var i = 0; i < 5000; i++)
            {
                var side = random.Next(0, 2);
                if (random.Next(0, 2) == 0)
                {
                    arena.Advance(side);
                }
                else
                {
                    arena.Retreat(side);
                }

                Assert.That(arena.CellOf(0), Is.GreaterThanOrEqualTo(0));
                Assert.That(arena.CellOf(1), Is.LessThan(arena.Cells));
                Assert.That(arena.Distance, Is.InRange(0, arena.MaxDistance));
            }
        }
    }
}
