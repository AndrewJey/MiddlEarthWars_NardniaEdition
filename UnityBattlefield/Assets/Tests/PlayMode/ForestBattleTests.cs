using System;
using System.Collections;
using Middlearth.Domain;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Middlearth.Presentation.Tests
{
    /// <summary>
    /// Plays the real scene. Set MIDDLEARTH_SHOTS to a folder to also save pictures of each moment.
    /// </summary>
    public class ForestBattleTests : GameTest
    {
        [SetUp]
        public void Shape() => _camera.aspect = 16f / 9f; // batch mode has no window to give the real shape

        [UnityTest]
        public IEnumerator SpritesStopAtEveryLimitOfTheField()
        {
            Begin(FighterClass.HumanSword, FighterClass.OrcHammer);
            var arena = _director.Battle.Arena;
            yield return new WaitForSeconds(.6f);
            yield return Shot("02_start");

            // Maximum advance.
            _director.Move(true);
            yield return new WaitForSeconds(.3f);
            yield return Shot("03_walking");
            yield return Idle();
            _director.Move(true);
            yield return Idle();
            Assert.That(arena.Distance, Is.Zero);
            yield return AssertBlocked(true);
            yield return Shot("04_face_to_face");

            // Player 1 is pushed back until the field ends.
            for (var i = 0; i < 12 && arena.CellOf(0) > 0; i++)
            {
                _director.Move(_director.Battle.ActiveSide == 1);
                yield return Idle();
            }

            Assert.That(arena.CellOf(0), Is.Zero);
            if (_director.Battle.ActiveSide == 1)
            {
                _director.Move(false);
                yield return Idle();
            }

            Assert.That(arena.RetreatLimit(0), Is.EqualTo(MoveLimit.FieldEdge));
            yield return AssertBlocked(false);
            yield return Shot("05_field_edge");

            var camera = Camera.main;
            foreach (var side in new[] { 0, 1 })
            {
                var x = camera.WorldToViewportPoint(_director.ViewAt(side).transform.position).x;
                Assert.That(x, Is.InRange(.05f, .95f), "fighter " + side + " must stay on screen");
            }
        }

        [UnityTest]
        public IEnumerator RetreatStopsAtMaximumDistance()
        {
            Begin(FighterClass.ElfAir, FighterClass.BeastSword);
            _director.Move(false);
            yield return Idle();
            Assert.That(_director.Battle.Arena.Distance, Is.EqualTo(3));
            yield return new WaitForSeconds(.5f);
            yield return AssertBlocked(false);
            yield return Shot("06_max_distance");
        }

        [UnityTest]
        public IEnumerator SwordFightsUntilOneFalls()
        {
            Begin(FighterClass.HumanSword, FighterClass.BeastFists, 0);
            _director.Attack();
            yield return new WaitForSeconds(.40f);
            yield return Shot("07_sword_attack");
            yield return Idle();
            Assert.That(_director.Battle.FighterAt(1).Health, Is.EqualTo(94));

            for (var i = 0; i < 20 && _director.Playing; i++)
            {
                _director.Attack();
                yield return Idle();
            }

            Assert.That(_director.Battle.Outcome, Is.EqualTo(BattleOutcome.Side1Wins));
            yield return new WaitForSeconds(.2f);
            Assert.That(_camera.WorldToViewportPoint(_director.ViewAt(1).Head).y, Is.LessThan(OnScreen("Message").yMin), "the winner must be in full view");
            yield return Shot("08_result");
        }

        [UnityTest]
        public IEnumerator SniperShootsFromAfar()
        {
            Begin(FighterClass.HumanSniper, FighterClass.OrcAxe);
            _director.Attack();
            yield return new WaitForSeconds(.58f);
            yield return Shot("09_sniper");
            yield return Idle();
            Assert.That(_director.Battle.FighterAt(1).Health, Is.EqualTo(80));
            Assert.That(_director.Battle.CanAttack, Is.False, "the axe cannot reach across the gap");
        }

        [UnityTest]
        public IEnumerator AMissedAttackPassesTheTurn()
        {
            Begin(FighterClass.HumanSniper, FighterClass.OrcAxe, random: new AlwaysMisses());
            _director.Attack();
            yield return Idle();
            Assert.That(_director.Battle.FighterAt(1).Health, Is.EqualTo(100));
            Assert.That(_director.Battle.ActiveSide, Is.EqualTo(1));
            Assert.That(_director.Battle.TurnNumber, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator EveryFighterCanWalkAttackAndHeal()
        {
            var classes = (FighterClass[])Enum.GetValues(typeof(FighterClass));
            Time.timeScale = 3;
            for (var i = 0; i < classes.Length; i += 2)
            {
                Begin(classes[i], classes[i + 1], 0);
                yield return null;
                _director.Move(false);
                yield return Idle();
                _director.Move(true);
                yield return Idle();
                _director.Attack();
                yield return new WaitForSeconds(.36f);
                yield return Shot("10_" + classes[i]);
                yield return Idle();
                _director.Attack();
                yield return new WaitForSeconds(.36f);
                yield return Shot("10_" + classes[i + 1]);
                yield return Idle();
                _director.Heal();
                yield return Idle();
                Assert.That(_director.Battle.TurnNumber, Is.EqualTo(6), classes[i] + " vs " + classes[i + 1]);
            }
        }

        private void Begin(FighterClass a, FighterClass b, int advances = -1, IRandomSource random = null)
        {
            _director.Pick(0, a);
            _director.Pick(1, b);
            _director.StartBattle(random ?? new AlwaysHits());
            if (advances == 0)
            {
                // Start face to face so melee fighters can hit at once.
                _director.Battle.Arena.Advance(0);
                _director.Battle.Arena.Advance(1);
                for (var side = 0; side < 2; side++)
                {
                    var view = _director.ViewAt(side).transform;
                    view.position += Vector3.right * (side == 0 ? 1 : -1) * BattlefieldView.CellSize;
                }
            }
        }

        private IEnumerator AssertBlocked(bool forward)
        {
            var battle = _director.Battle;
            var side = battle.ActiveSide;
            var turn = battle.TurnNumber;
            var x = _director.ViewAt(side).transform.position.x;
            _director.Move(forward);
            yield return new WaitForSeconds(.3f);
            Assert.That(_director.ViewAt(side).transform.position.x, Is.EqualTo(x).Within(.001f));
            Assert.That(battle.TurnNumber, Is.EqualTo(turn), "a blocked move keeps the turn");
        }

        private static IEnumerator Shot(string shotName) => Shot(shotName, Camera.main, 1600, 900);
    }
}
