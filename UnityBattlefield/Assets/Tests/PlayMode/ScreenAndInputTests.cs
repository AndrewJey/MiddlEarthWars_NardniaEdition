using System;
using System.Collections;
using System.Linq;
using System.Runtime.InteropServices;
using Middlearth.Domain;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Middlearth.Presentation.Tests
{
    /// <summary>Enters the game the way a player does: keys, clicks and windows of different shapes.</summary>
    public class ScreenAndInputTests : GameTest
    {
        [Test]
        public void TheProjectEnablesTheInputSystemTheGameUses()
        {
#if !ENABLE_INPUT_SYSTEM
            Assert.Fail("Player Settings > Active Input Handling must include the Input System package");
#endif
        }

        /// <summary>Only a built player proves that the hardware is connected to the game.</summary>
        [Test, UnityPlatform(RuntimePlatform.WindowsPlayer)]
        public void ABuiltGameSeesTheRealMouseAndKeyboard()
        {
            Assert.That(InputSystem.devices.Any(device => device is Keyboard && device.native), "no real keyboard");
            Assert.That(InputSystem.devices.Any(device => device is Mouse && device.native), "no real mouse");
        }

#if UNITY_STANDALONE_WIN
        /// <summary>Text does not travel like the other keys, so only a real message of Windows proves that names can be typed.</summary>
        [UnityTest, UnityPlatform(RuntimePlatform.WindowsPlayer)]
        public IEnumerator ABuiltGameWritesWhatThePlayerTypes()
        {
            const uint KeyDown = 0x100;
            Push("NewGame");
            yield return null;
            var field = Find("Name 0").GetComponent<InputField>();
            field.ActivateInputField();
            yield return null;
            yield return null;
            foreach (var (letter, scanCode) in new[] { ('A', 0x1E), ('N', 0x31), ('A', 0x1E) })
            {
                Assert.That(PostMessage(GameWindow(), KeyDown, (IntPtr)letter, (IntPtr)(scanCode << 16 | 1)), "Windows did not take the key");
                yield return null;
                yield return null;
            }

            Assert.That(field.text, Is.EqualTo("ana").IgnoreCase);
        }

        private static IntPtr GameWindow()
        {
            for (var window = IntPtr.Zero; ;)
            {
                window = FindWindowEx(IntPtr.Zero, window, "UnityWndClass", null);
                Assert.That(window, Is.Not.EqualTo(IntPtr.Zero), "the game has no window");
                if (GetWindowThreadProcessId(window, IntPtr.Zero) == GetCurrentThreadId())
                {
                    return window;
                }
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string windowClass, string title);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool PostMessage(IntPtr window, uint message, IntPtr key, IntPtr details);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, IntPtr process);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();
#endif

        [UnityTest]
        public IEnumerator KeysMoveTheActiveFighterInTheDirectionOfTheScreen()
        {
            var keyboard = Add<Keyboard>();
            _director.StartBattle(new AlwaysHits());
            yield return null;
            var arena = _director.Battle.Arena;
            var first = arena.CellOf(0);
            var second = arena.CellOf(1);

            yield return Press(keyboard, Key.D);
            Assert.That(arena.CellOf(0), Is.EqualTo(first + 1), "D moves player 1 to the right");
            yield return Press(keyboard, Key.RightArrow);
            Assert.That(arena.CellOf(1), Is.EqualTo(second + 1), "right moves player 2 to the right");
            yield return Press(keyboard, Key.LeftArrow);
            Assert.That(arena.CellOf(0), Is.EqualTo(first), "left moves player 1 to the left");
            yield return Press(keyboard, Key.A);
            Assert.That(arena.CellOf(1), Is.EqualTo(second), "A moves player 2 to the left");
        }

        /// <summary>Android creates its keyboard with the first gesture to go back, which presses and releases at once.</summary>
        [UnityTest]
        public IEnumerator TheFirstGestureToGoBackOnAPhoneIsNotLost()
        {
            Push("NewGame");
            yield return null;
            var keyboard = Add<Keyboard>();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
            Assert.That(OnView("Fight"), Is.False, "the game stays in the same screen");
            Assert.That(OnView("NewGame"), "back leads to the menu");
        }

        /// <summary>On a phone, back is also how the keyboard is put away.</summary>
        [UnityTest]
        public IEnumerator GoingBackWhileWritingANameOnlyEndsTheWriting()
        {
            var keyboard = Add<Keyboard>();
            Push("NewGame");
            yield return null;
            var field = Find("Name 0").GetComponent<InputField>();
            field.ActivateInputField();
            yield return null;
            yield return null;
            Assert.That(field.isFocused, "the name can be written");
            field.text = "Ana";

            yield return Press(keyboard, Key.Escape);
            Assert.That(OnView("Fight"), "the players are still being chosen");
            Assert.That(field.isFocused, Is.False);
            Assert.That(field.text, Is.EqualTo("Ana"), "what was written stays");

            yield return Press(keyboard, Key.Escape);
            Assert.That(OnView("NewGame"), "the next one leads to the menu");
        }

        /// <summary>The keyboard of a phone on its side covers the lower two thirds of the screen.</summary>
        [UnityTest]
        public IEnumerator TheKeyboardOfAPhoneDoesNotCoverWhatIsWritten([Values("2400x1080", "1920x1080")] string size)
        {
            const float Covered = .66f;
            var parts = size.Split('x').Select(int.Parse).ToArray();
            yield return Window(parts[0], parts[1]);
            Push("NewGame");
            yield return null;
            Assert.That(OnScreen("Name 0").yMin, Is.GreaterThan(Covered), "name of player 1");
            Assert.That(OnScreen("Name 1").yMin, Is.GreaterThan(Covered), "name of player 2");

            _director.StartBattle(new AlwaysHits());
            yield return null;
            Push("Save");
            yield return null;
            AssertInside(size, "Question", "Answer", "Accept", "Cancel");
            Assert.That(OnScreen("Answer").yMin, Is.GreaterThan(Covered), "name of the saved battle");
            yield return Shot("21_" + size + "_save", _camera, parts[0], parts[1]);

            Push("Accept");
            yield return null;
            Assert.That(OnScreen("Question").center.y, Is.InRange(.45f, .65f), "a notice without writing stays in the middle");
        }

        [UnityTest]
        public IEnumerator ClicksPickAFighterStartTheBattleAndMove()
        {
            yield return Window(1600, 900);
            var mouse = Add<Mouse>();
            yield return Click(mouse, "NewGame");
            yield return Click(mouse, "ElfFire");
            Type("Name 0", "Ana");
            Type("Name 1", "Luis");
            yield return Click(mouse, "Fight");
            Assert.That(_director.Playing, "the Fight button starts the battle");
            Assert.That(_director.Battle.FighterAt(0).Class, Is.EqualTo(FighterClass.ElfFire));

            var cell = _director.Battle.Arena.CellOf(0);
            yield return Click(mouse, "Advance");
            Assert.That(_director.Battle.Arena.CellOf(0), Is.EqualTo(cell + 1));
        }

        [TestCase(SystemLanguage.Spanish, Language.Spanish)]
        [TestCase(SystemLanguage.English, Language.English)]
        [TestCase(SystemLanguage.Portuguese, Language.Portuguese)]
        [TestCase(SystemLanguage.Japanese, Language.Japanese)]
        [TestCase(SystemLanguage.French, Language.English)]
        public void TheFirstTimeTheGameFollowsTheLanguageOfTheDevice(SystemLanguage device, Language expected) =>
            Assert.That(LanguagePreference.For(device), Is.EqualTo(expected));

        [UnityTest]
        public IEnumerator PickingALanguageTranslatesTheGameAndIsRemembered()
        {
            yield return Window(1600, 900);
            var mouse = Add<Mouse>();
            yield return Click(mouse, "Spanish");
            Assert.That(Words("NewGame"), Is.EqualTo("Nueva partida"));
            yield return Click(mouse, "Japanese");
            Assert.That(Words("NewGame"), Is.EqualTo("新しい対戦"));
            yield return Click(mouse, "English");
            Assert.That(Words("NewGame"), Is.EqualTo("New match"));

            yield return Load();
            Assert.That(Words("NewGame"), Is.EqualTo("New match"), "the choice survives closing the game");
            _director.StartBattle(new AlwaysHits());
            yield return null;
            Assert.That(Words("Attack"), Does.StartWith("Attack"));
            Assert.That(Words("Turn"), Does.StartWith("Turn 1").And.Contains("Player 1"));
            Assert.That(Words("Health 0"), Does.Contain("Knight"));
        }

        [UnityTest]
        public IEnumerator WordsWithAccentsUseAFontThatHasThem()
        {
            _hud.Show(_hud.Setup.Root);
            _director.Speak(Language.Portuguese);
            yield return null;
            var fight = Find("Fight").GetComponentInChildren<Text>();
            Assert.That(fight.text, Is.EqualTo("À luta!"));
            Assert.That(fight.font.name, Is.EqualTo("Exocet Heavy"));
            _director.Speak(Language.English);
            Assert.That(fight.font.name, Is.EqualTo("Starcraft Normal"));
        }

        [UnityTest]
        public IEnumerator EveryLanguageIsReadableOnEveryScreen(
            [Values(Language.Spanish, Language.English, Language.Portuguese, Language.Japanese)] Language language)
        {
            yield return Window(1600, 900);
            _director.Speak(language);
            yield return Look(language, "menu");
            foreach (var page in new[] { "Stats", "Rules", "Credits" })
            {
                Push(page);
                yield return Look(language, "empty " + page);
                Push("PageBack");
            }

            // The longest names, face to face, so the hints about limits show too.
            _director.Pick(0, FighterClass.HumanSniper);
            _director.Pick(1, FighterClass.OrcAxe);
            Push("NewGame");
            yield return Look(language, "setup");
            Push("Fight");
            yield return Look(language, "missing names");
            Push("Accept");
            Type("Name 0", new string('W', SetupScreen.NameLimit));
            Type("Name 1", "Maximiliano Gonzalez");
            Push("Fight");
            yield return Look(language, "battle");
            _director.Move(true);
            yield return Idle();
            _director.Move(true);
            yield return Idle();
            _director.Move(false);
            yield return Idle();
            _director.Move(true);
            yield return Idle();
            _director.Attack();
            yield return Idle();
            yield return Look(language, "after an attack");
            Push("Save");
            yield return Look(language, "save");
            Push("Accept");
            Push("Accept");
            Push("Leave");
            yield return Look(language, "leave");
            Push("Accept");
            yield return Look(language, "menu with a saved battle");
            Push("NewGame");
            Push("Load");
            yield return Look(language, "saved battles");
            Push("Saved");
            yield return Look(language, "load");
            Push("Accept");
            for (var side = 0; side < 2; side++)
            {
                var fighter = _director.Battle.FighterAt(side);
                fighter.TakeDamage(fighter.Health - 1);
            }

            while (_director.Playing)
            {
                _director.Attack();
                yield return Idle();
            }

            yield return Look(language, "summary");
            Push("ViewStats");
            yield return Look(language, "stats");
        }

        private IEnumerator Look(Language language, string screen)
        {
            yield return null;
            AssertReadable(language + " " + screen);
            yield return Shot("30_" + language + "_" + screen.Replace(' ', '_'), _camera, 1600, 900);
        }

        [UnityTest]
        public IEnumerator EverythingFitsInWindowsOfAnyUsualShape(
            [Values("1600x900", "1024x768", "1280x800", "2560x1080")] string size)
        {
            var parts = size.Split('x').Select(int.Parse).ToArray();
            yield return Window(parts[0], parts[1]);
            _hud.Menu.AllowContinue(true); // the longest menu
            yield return null;
            AssertInside(size, "NewGame", "Continue", "Credits", "Spanish", "Japanese", "Night");
            AssertApart(size, "Credits", "Portuguese");
            AssertApart(size, "Japanese", "Night");
            yield return Shot("20_" + size + "_menu", _camera, parts[0], parts[1]);

            Push("NewGame");
            yield return null;
            AssertInside(size, "Fight", "Back", "Load", "Player 0", "Player 1", "Name 0", "Name 1");
            AssertApart(size, "Player 0", "Player 1");
            AssertApart(size, "Player 0", "Back");
            AssertApart(size, "Player 1", "Load");
            AssertApart(size, "Fight", "Load");
            yield return Shot("20_" + size + "_setup", _camera, parts[0], parts[1]);

            _director.StartBattle(new AlwaysHits());
            for (var i = 0; i < 12 && _director.Battle.Arena.CellOf(0) > 0; i++)
            {
                // Player 1 is pushed to the end of the field, where the camera travels the most.
                _director.Move(_director.Battle.ActiveSide == 1);
                yield return Idle();
            }

            Assert.That(_director.Battle.Arena.CellOf(0), Is.Zero);
            yield return new WaitForSeconds(1.5f);
            AssertInside(size, "Attack", "Heal", "Advance", "Retreat", "Health 0", "Turn", "Health 1", "News", "Save", "Leave");
            AssertApart(size, "Health 0", "Turn");
            AssertApart(size, "Turn", "Health 1");
            AssertApart(size, "Leave", "News");
            AssertApart(size, "News", "Save");
            var half = _camera.orthographicSize * _camera.aspect;
            var middle = _camera.transform.position.x;
            foreach (var layer in new[] { "Forest", "Ferns" })
            {
                var bounds = GameObject.Find(layer).GetComponent<SpriteRenderer>().bounds;
                Assert.That(bounds.min.x, Is.LessThanOrEqualTo(middle - half + .01f), size + ": " + layer + " ends before the left border");
                Assert.That(bounds.max.x, Is.GreaterThanOrEqualTo(middle + half - .01f), size + ": " + layer + " ends before the right border");
            }

            for (var side = 0; side < 2; side++)
            {
                var head = _camera.WorldToViewportPoint(_director.ViewAt(side).Head);
                Assert.That(head.x, Is.InRange(.05f, .95f), size + ": fighter " + side);
                Assert.That(head.y, Is.LessThan(.88f), size + ": head of fighter " + side);
            }

            yield return Shot("20_" + size + "_battle", _camera, parts[0], parts[1]);

            _hud.ShowSummary(_director.Battle);
            yield return null;
            AssertInside(size, "Message", "Rematch", "Choose", "ViewStats", "ToMenu");
            AssertApart(size, "Turn", "Message");
            var feet = _camera.WorldToViewportPoint(_director.ViewAt(1).transform.position).y;
            Assert.That(OnScreen("Rematch").yMax, Is.LessThan(feet), size + ": the buttons cover the fighters");
        }

        [UnityTest]
        public IEnumerator TheLoserFallsWithoutJumping()
        {
            Time.captureDeltaTime = 1 / 60f;
            _director.StartBattle(new AlwaysHits());
            yield return null;
            var view = _director.ViewAt(1);
            var body = view.GetComponentInChildren<MeshRenderer>().transform;
            _director.StartCoroutine(view.Fall());
            var last = body.position;
            var largest = 0f;
            for (var i = 0; i < 90; i++)
            {
                yield return null;
                largest = Mathf.Max(largest, Vector3.Distance(last, body.position));
                last = body.position;
            }

            Assert.That(largest, Is.LessThan(.15f), "units moved in one frame");
        }
    }
}
