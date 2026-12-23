using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Middlearth.Domain;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Middlearth.Presentation.Tests
{
    /// <summary>Enters the game the way a player does: keys, clicks and windows of different shapes.</summary>
    public class ScreenAndInputTests
    {
        private sealed class AlwaysHits : IRandomSource
        {
            public int Next(int minInclusive, int maxExclusive) => maxExclusive - 1;

            public double NextDouble() => 0;
        }

        private readonly List<InputDevice> _devices = new List<InputDevice>();
        private BattleDirector _director;
        private Camera _camera;
        private RenderTexture _window;
        private InputSettings.BackgroundBehavior _background;
        private InputSettings.EditorInputBehaviorInPlayMode _editorInput;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            // Tests run without a focused window.
            _background = InputSystem.settings.backgroundBehavior;
            _editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            yield return SceneManager.LoadSceneAsync("ForestBattle");
            _director = Object.FindAnyObjectByType<BattleDirector>();
            _camera = Camera.main;
            yield return null;
        }

        [TearDown]
        public void Restore()
        {
            Time.captureDeltaTime = 0;
            _devices.ForEach(InputSystem.RemoveDevice);
            _devices.Clear();
            InputSystem.settings.backgroundBehavior = _background;
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
            if (_window)
            {
                _camera.targetTexture = null;
                Object.Destroy(_window);
            }
        }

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

        [UnityTest]
        public IEnumerator ClicksPickAFighterStartTheBattleAndMove()
        {
            yield return Window(1600, 900);
            var mouse = Add<Mouse>();
            yield return Click(mouse, "ElfFire");
            yield return Click(mouse, "Fight");
            Assert.That(_director.Playing, "the Fight button starts the battle");
            Assert.That(_director.Battle.FighterAt(0).Class, Is.EqualTo(FighterClass.ElfFire));

            var cell = _director.Battle.Arena.CellOf(0);
            yield return Click(mouse, "Advance");
            Assert.That(_director.Battle.Arena.CellOf(0), Is.EqualTo(cell + 1));
        }

        [UnityTest]
        public IEnumerator EverythingFitsInWindowsOfAnyUsualShape(
            [Values("1600x900", "1024x768", "1280x800", "2560x1080")] string size)
        {
            var parts = size.Split('x').Select(int.Parse).ToArray();
            yield return Window(parts[0], parts[1]);
            AssertInside(size, "Fight", "Player 0", "Player 1");
            AssertApart(size, "Player 0", "Player 1");
            AssertApart(size, "Player 0", "Fight");
            yield return ForestBattleTests.Shot("20_" + size + "_selection", _camera, parts[0], parts[1]);

            _director.StartBattle(new AlwaysHits());
            for (var i = 0; i < 12 && _director.Battle.Arena.CellOf(0) > 0; i++)
            {
                // Player 1 is pushed to the end of the field, where the camera travels the most.
                _director.Move(_director.Battle.ActiveSide == 1);
                yield return Idle();
            }

            Assert.That(_director.Battle.Arena.CellOf(0), Is.Zero);
            yield return new WaitForSeconds(1.5f);
            AssertInside(size, "Attack", "Heal", "Advance", "Retreat", "Health 0", "Turn", "Health 1");
            AssertApart(size, "Health 0", "Turn");
            AssertApart(size, "Turn", "Health 1");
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

            yield return ForestBattleTests.Shot("20_" + size + "_battle", _camera, parts[0], parts[1]);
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

        private T Add<T>() where T : InputDevice
        {
            var device = InputSystem.AddDevice<T>();
            _devices.Add(device);
            return device;
        }

        private IEnumerator Press(Keyboard keyboard, Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return Idle();
        }

        private IEnumerator Click(Mouse mouse, string button)
        {
            var target = Find(button);
            var position = RectTransformUtility.WorldToScreenPoint(_camera, target.TransformPoint(target.rect.center));
            foreach (var pressed in new[] { false, true, false })
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { position = position }.WithButton(MouseButton.Left, pressed));
                yield return null;
                yield return null;
            }

            yield return Idle();
        }

        private IEnumerator Window(int width, int height)
        {
            _window = new RenderTexture(width, height, 24);
            _camera.targetTexture = _window;
            _camera.ResetAspect();
            for (var i = 0; i < 3; i++)
            {
                yield return null;
                Canvas.ForceUpdateCanvases();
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

        /// <summary>First active element with that name: the cards of player 1 come before those of player 2.</summary>
        private static RectTransform Find(string element)
        {
            var found = Object.FindAnyObjectByType<Hud>().GetComponentsInChildren<Image>().FirstOrDefault(image => image.name == element);
            Assert.That(found, Is.Not.Null, element + " is not on screen");
            return found.rectTransform;
        }

        private Rect OnScreen(string element)
        {
            var corners = new Vector3[4];
            Find(element).GetWorldCorners(corners);
            var min = _camera.WorldToViewportPoint(corners[0]);
            var max = _camera.WorldToViewportPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private void AssertInside(string size, params string[] elements)
        {
            foreach (var element in elements)
            {
                var rect = OnScreen(element);
                Assert.That(rect.xMin >= 0 && rect.yMin >= 0 && rect.xMax <= 1 && rect.yMax <= 1, $"{size}: {element} is cut: {rect}");
            }
        }

        private void AssertApart(string size, string a, string b) =>
            Assert.That(OnScreen(a).Overlaps(OnScreen(b)), Is.False, $"{size}: {a} and {b} overlap");
    }
}
