using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Middlearth.Domain;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Middlearth.Presentation.Tests
{
    public class SoundTests : GameTest
    {
        private readonly List<string> _heard = new List<string>();

        [SetUp]
        public void Listen()
        {
            _heard.Clear();
            Object.FindAnyObjectByType<Sounds>().Played += _heard.Add;
        }

        [Test]
        public void TheMusicOfTheOriginalGamePlaysAllTheTime()
        {
            var music = Object.FindObjectsByType<AudioSource>().Single(source => source.clip);
            Assert.That(music.clip.name, Is.EqualTo("theme"));
            Assert.That(music.isPlaying && music.loop);
        }

        [Test]
        public void EveryFileIsUsedAndEverySoundHasItsFile()
        {
            var used = ((FighterClass[])Enum.GetValues(typeof(FighterClass))).Select(FighterRig.For)
                .SelectMany(rig => new[] { rig.Launch, rig.Impact, rig.Healing })
                .Concat(new[] { Sounds.Miss, Sounds.Advance, Sounds.Retreat }).Distinct();
            Assert.That(Resources.LoadAll<AudioClip>("Sounds").Select(clip => clip.name), Is.EquivalentTo(used));
        }

        [UnityTest]
        public IEnumerator WalkingAndHealingAreHeard()
        {
            foreach (var (fighter, healing) in new[]
            {
                (FighterClass.HumanSword, "eat"), (FighterClass.ElfFire, "spell"), (FighterClass.OrcAxe, "potion"), (FighterClass.BeastFists, "sleep")
            })
            {
                _heard.Clear();
                Begin(fighter, new AlwaysHits());
                _director.Move(true);
                yield return Idle();
                _director.Move(false);
                yield return Idle();
                _director.Battle.Active.TakeDamage(30);
                _director.Heal();
                yield return Idle();
                Assert.That(_heard, Is.EqualTo(new[] { "advance", "retreat", healing }), fighter.ToString());
            }
        }

        [UnityTest]
        public IEnumerator EveryAttackSoundsLikeItsWeaponAndAMissDoesNot()
        {
            Time.timeScale = 2;
            foreach (FighterClass fighter in Enum.GetValues(typeof(FighterClass)))
            {
                foreach (var hits in new[] { true, false })
                {
                    Begin(fighter, hits ? new AlwaysHits() : (IRandomSource)new AlwaysMisses());
                    _director.Move(true);
                    yield return Idle();
                    _director.Move(true);
                    yield return Idle();
                    _heard.Clear();
                    _director.Attack();
                    yield return Idle();
                    var rig = FighterRig.For(fighter);
                    Assert.That(_heard, Is.EqualTo(new[] { rig.Launch, hits ? rig.Impact : Sounds.Miss }), fighter + (hits ? " hits" : " misses"));
                }
            }
        }

        private void Begin(FighterClass fighter, IRandomSource random)
        {
            _director.Pick(0, fighter);
            _director.Pick(1, FighterClass.OrcHammer);
            _director.StartBattle(random);
        }
    }
}
