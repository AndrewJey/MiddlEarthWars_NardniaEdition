using System;
using System.Collections;
using System.IO;
using Middlearth.Domain;
using Middlearth.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Middlearth.Presentation.Tests
{
    /// <summary>
    /// Plays the real scene. Set MIDDLEARTH_SHOTS to a folder to also save pictures of each moment.
    /// </summary>
    public class ForestBattleTests
    {
        private sealed class AlwaysHits : IRandomSource
        {
            public int Next(int minInclusive, int maxExclusive) => maxExclusive - 1;

            public double NextDouble() => 0;
        }

        private BattleDirector _director;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("ForestBattle");
            _director = UnityEngine.Object.FindAnyObjectByType<BattleDirector>();
            Camera.main.aspect = 16f / 9f; // batch mode has no window to give the real shape
            yield return null;
        }

        [UnityTest]
        public IEnumerator SpritesStopAtEveryLimitOfTheField()
        {
            yield return Shot("01_selection");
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

        [TearDown]
        public void RestoreTime() => Time.timeScale = 1;

        private void Begin(FighterClass a, FighterClass b, int advances = -1)
        {
            _director.Pick(0, a);
            _director.Pick(1, b);
            _director.StartBattle(new AlwaysHits());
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

        private IEnumerator Idle()
        {
            for (var i = 0; i < 3000 && _director.Busy; i++)
            {
                yield return null;
            }

            Assert.That(_director.Busy, Is.False, "the action never finished");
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

        internal static IEnumerator Shot(string shotName, Camera camera, int width, int height)
        {
            var folder = Environment.GetEnvironmentVariable("MIDDLEARTH_SHOTS");
            if (string.IsNullOrEmpty(folder))
            {
                yield break;
            }

            yield return null;
            var target = new RenderTexture(width, height, 24);
            var previous = camera.targetTexture;
            camera.targetTexture = target;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            RenderTexture.active = null;
            camera.targetTexture = previous;
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, shotName + ".png"), picture.EncodeToPNG());
            UnityEngine.Object.Destroy(target);
            UnityEngine.Object.Destroy(picture);
        }
    }
}
