using System.Collections;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Middlearth.Domain;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Middlearth.Presentation.Tests
{
    /// <summary>Menu, registration, saved battles and records, as the original game has them.</summary>
    public class MenusAndRecordsTests : GameTest
    {
        [SetUp]
        public void SpeakEnglish() => _director.Speak(Language.English);

        [UnityTest]
        public IEnumerator BothPlayersMustWriteTheirNames()
        {
            yield return Window(1600, 900);
            var mouse = Add<Mouse>();
            yield return Click(mouse, "NewGame");
            Type("Name 0", "Ana");
            Type("Name 1", "   ");
            yield return Click(mouse, "Fight");
            Assert.That(Words("Question"), Does.Contain("Incomplete data"));
            yield return Click(mouse, "Back");
            Assert.That(OnView("Name 0"), "the notice is over everything, so what is behind does not answer");
            yield return Click(mouse, "Accept");
            Assert.That(_director.Playing, Is.False);

            Type("Name 1", "  Luis ");
            yield return Click(mouse, "Fight");
            Assert.That(_director.Playing);
            Assert.That(_director.Battle.FighterAt(0).Name, Is.EqualTo("Ana"));
            Assert.That(_director.Battle.FighterAt(1).Name, Is.EqualTo("Luis"), "without the spaces around it");
            Assert.That(Words("Health 0"), Does.StartWith("Ana"));
            Assert.That(Words("Turn"), Does.Contain("Ana's move"));
        }

        [UnityTest]
        public IEnumerator AFinishedBattleGoesToTheStatsOfBothPlayers()
        {
            Fight("Ana", "Luis");
            yield return Win();
            Assert.That(Words("Message"), Does.Contain("Ana wins!").And.Contain("Luis  ·  " + Texts.RaceAndWeapon(_director.Battle.FighterAt(1).Class)).And.Contain("0/100"));
            Push("ViewStats");
            var players = Rows("PlayerRecord");
            Assert.That(players[0], Does.StartWith("Ana").And.Contain("Wins: 1   Losses: 0"));
            Assert.That(players[1], Does.StartWith("Luis").And.Contain("Wins: 0   Losses: 1"));
            Assert.That(Rows("MatchRecord").Single(), Does.StartWith("Winner: Ana").And.Contain("Player 2: Luis"));
            Push("PageBack");
            Assert.That(OnView("Rematch"), "back to where the stats were opened");

            Push("Rematch");
            yield return null;
            Assert.That(_director.Battle.FighterAt(1).Name, Is.EqualTo("Luis"));
            yield return Win();
            yield return Load();
            Push("Stats");
            Assert.That(Rows("PlayerRecord")[0], Does.Contain("Wins: 2"), "the records survive closing the game");
        }

        [UnityTest]
        public IEnumerator ASavedBattleIsContinuedLater()
        {
            Assert.That(OnView("Continue"), Is.False, "nothing to continue yet");
            Fight("Ana", "Luis");
            _director.Move(true);
            yield return Idle();
            var cell = _director.Battle.Arena.CellOf(0);
            Push("Save");
            Assert.That(Find("Answer").GetComponent<InputField>().text, Is.EqualTo("Ana vs Luis - Turn 2"));
            Type("Answer", "Sunday");
            Push("Accept");
            Assert.That(Words("Question"), Does.Contain("Battle saved successfully."));
            Push("Accept");

            yield return Load();
            Push("Continue");
            yield return null;
            Assert.That(_director.Battle.TurnNumber, Is.EqualTo(2));
            Assert.That(_director.Battle.ActiveSide, Is.EqualTo(1));
            Assert.That(_director.Battle.Arena.CellOf(0), Is.EqualTo(cell));
            Assert.That(_director.Battle.FighterAt(0).Name, Is.EqualTo("Ana"));

            Push("Leave");
            Push("Accept");
            Push("NewGame");
            Push("Load");
            Assert.That(Rows("Saved").Single(), Does.StartWith("Sunday").And.Contain("Ana vs Luis"));
            Push("Saved");
            Push("Accept");
            Assert.That(_director.Playing);
        }

        [UnityTest]
        public IEnumerator ADamagedFileIsKeptApartAndTheGameStillOpens()
        {
            Directory.CreateDirectory(Storage.Folder);
            var file = Path.Combine(Storage.Folder, "records.json");
            File.WriteAllText(file, "{ \"Players\": [ {");
            LogAssert.Expect(LogType.Warning, new Regex("could not be read"));
            yield return Load();
            Assert.That(OnView("NewGame"));
            Fight("Ana", "Luis");
            yield return Win();
            Assert.That(File.ReadAllText(file + ".damaged"), Is.EqualTo("{ \"Players\": [ {"), "nothing of the old file is lost");
            Assert.That(File.ReadAllText(file), Does.Contain("Ana"));
        }

        [UnityTest]
        public IEnumerator KeysDoNotFightWhileAQuestionIsOpenAndEscapeGoesBack()
        {
            var keyboard = Add<Keyboard>();
            Fight("Ana", "Luis");
            yield return null;
            Push("Save");
            var cell = _director.Battle.Arena.CellOf(0);
            yield return Press(keyboard, Key.D);
            Assert.That(_director.Battle.Arena.CellOf(0), Is.EqualTo(cell), "the letter belongs to the name, not to the battle");
            yield return Press(keyboard, Key.Escape);
            Assert.That(OnView("Question"), Is.False);
            Assert.That(_director.Playing, "closing the question does not leave the battle");
            yield return Press(keyboard, Key.Escape);
            Assert.That(Words("Question"), Does.Contain("Back to the menu?"));
            Push("Accept");
            Assert.That(OnView("NewGame"));
            Push("Credits");
            yield return Press(keyboard, Key.Escape);
            Assert.That(OnView("NewGame"));
        }

        [UnityTest]
        public IEnumerator TheNightIsRemembered()
        {
            var forest = GameObject.Find("Forest").GetComponent<SpriteRenderer>();
            Assert.That(forest.color, Is.EqualTo(Color.white));
            yield return Shot("40_day", _camera, 1600, 900);
            Push("Night");
            Assert.That(forest.color.b, Is.GreaterThan(forest.color.r), "moonlight");
            yield return Load();
            Assert.That(GameObject.Find("Forest").GetComponent<SpriteRenderer>().color, Is.Not.EqualTo(Color.white));
            Fight("Ana", "Luis");
            yield return new WaitForSeconds(1);
            yield return Shot("40_night", _camera, 1600, 900);
        }

        [UnityTest]
        public IEnumerator ANameIsNeverReadAsMarkup()
        {
            Fight("<size=90>Ana", "Luis");
            yield return null;
            Assert.That(Object.FindAnyObjectByType<Hud>().GetComponentsInChildren<Text>(true).Any(label => label.supportRichText), Is.False);
        }

        private void Fight(string first, string second)
        {
            Push("NewGame");
            Type("Name 0", first);
            Type("Name 1", second);
            Push("Fight");
        }

        /// <summary>The same players again, but with luck decided: the first one wins.</summary>
        private IEnumerator Win()
        {
            _director.StartBattle(new AlwaysHits());
            _director.Move(true);
            yield return Idle();
            _director.Move(true);
            yield return Idle();
            _director.Battle.Opponent.TakeDamage(99);
            _director.Attack();
            yield return Idle();
            Assert.That(OnView("Message"));
        }

        private static string[] Rows(string row) => Object.FindAnyObjectByType<Hud>().GetComponentsInChildren<Image>()
            .Where(image => image.name == row)
            .Select(image => string.Join("\n", image.GetComponentsInChildren<Text>().Select(label => label.text)))
            .ToArray();
    }
}
