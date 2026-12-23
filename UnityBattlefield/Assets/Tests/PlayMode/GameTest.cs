using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Middlearth.Domain;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Middlearth.Presentation.Tests
{
    /// <summary>
    /// Opens the real scene with empty records in a temporary folder, and leaves the preferences of the player as they were.
    /// Set MIDDLEARTH_SHOTS to a folder to also save pictures.
    /// </summary>
    public abstract class GameTest
    {
        protected sealed class AlwaysHits : IRandomSource
        {
            public int Next(int minInclusive, int maxExclusive) => maxExclusive - 1;

            public double NextDouble() => 0;
        }

        protected sealed class AlwaysMisses : IRandomSource
        {
            public int Next(int minInclusive, int maxExclusive) => minInclusive;

            public double NextDouble() => .999;
        }

        protected BattleDirector _director;
        protected Hud _hud;
        protected Camera _camera;

        private readonly List<InputDevice> _devices = new List<InputDevice>();
        private RenderTexture _window;
        private InputSettings.BackgroundBehavior _background;
        private InputSettings.EditorInputBehaviorInPlayMode _editorInput;
        private string _savedLanguage;
        private int _savedNight;

        [UnitySetUp]
        public IEnumerator OpenTheGame()
        {
            // Tests run without a focused window.
            _background = InputSystem.settings.backgroundBehavior;
            _editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _savedLanguage = PlayerPrefs.GetString(LanguagePreference.Key);
            _savedNight = PlayerPrefs.GetInt(Navigator.NightKey);
            PlayerPrefs.SetInt(Navigator.NightKey, 0);
            Storage.Folder = Path.Combine(Application.temporaryCachePath, "tests-" + Guid.NewGuid().ToString("N"));
            yield return Load();
        }

        protected IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("ForestBattle");
            _director = Object.FindAnyObjectByType<BattleDirector>();
            _hud = Object.FindAnyObjectByType<Hud>();
            _camera = Camera.main;
            yield return null;
        }

        [TearDown]
        public void LeaveEverythingAsItWas()
        {
            Time.captureDeltaTime = 0;
            Time.timeScale = 1;
            PlayerPrefs.SetString(LanguagePreference.Key, _savedLanguage);
            PlayerPrefs.SetInt(Navigator.NightKey, _savedNight);
            if (Directory.Exists(Storage.Folder))
            {
                Directory.Delete(Storage.Folder, true);
            }

            Storage.Folder = null;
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

        protected T Add<T>() where T : InputDevice
        {
            var device = InputSystem.AddDevice<T>();
            _devices.Add(device);
            return device;
        }

        protected IEnumerator Press(Keyboard keyboard, Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return Idle();
        }

        /// <summary>Moves the mouse over the element and clicks, so anything drawn over it gets the click instead.</summary>
        protected IEnumerator Click(Mouse mouse, string button)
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

        /// <summary>Quicker than <see cref="Click"/>, for tests that are not about the mouse.</summary>
        protected static void Push(string button)
        {
            var found = Find(button).GetComponent<Button>();
            Assert.That(found.interactable, button + " is disabled");
            found.onClick.Invoke();
        }

        protected static void Type(string field, string words) => Find(field).GetComponent<InputField>().text = words;

        protected IEnumerator Window(int width, int height)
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

        protected IEnumerator Idle()
        {
            for (var i = 0; i < 3000 && _director.Busy; i++)
            {
                yield return null;
            }

            Assert.That(_director.Busy, Is.False, "the action never finished");
        }

        protected static bool OnView(string element) => Images().Any(image => image.name == element);

        /// <summary>First active element with that name: the cards of player 1 come before those of player 2.</summary>
        protected static RectTransform Find(string element)
        {
            var found = Images().FirstOrDefault(image => image.name == element);
            Assert.That(found, Is.Not.Null, element + " is not on screen");
            return found.rectTransform;
        }

        protected static string Words(string element) => string.Join("\n", Find(element).GetComponentsInChildren<Text>().Select(label => label.text));

        /// <summary>Labels shrink to fit. One that shrinks a lot means that a translation is too long for its place.</summary>
        protected static void AssertReadable(string screen)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var label in Object.FindAnyObjectByType<Hud>().GetComponentsInChildren<Text>().Where(label => label.text.Length > 0))
            {
                if (!label.resizeTextForBestFit)
                {
                    Assert.That(label.rectTransform.rect.height, Is.GreaterThan(label.fontSize * .9f), $"{screen}: \"{label.text}\" has no room");
                    continue;
                }

                var generator = label.cachedTextGeneratorForLayout;
                generator.Populate(label.text, label.GetGenerationSettings(label.rectTransform.rect.size));
                var used = generator.fontSizeUsedForBestFit / label.pixelsPerUnit;
                Assert.That(used, Is.GreaterThan(label.fontSize * .7f), $"{screen}: \"{label.text}\" is too long");
            }
        }

        protected void AssertInside(string size, params string[] elements)
        {
            foreach (var element in elements)
            {
                var rect = OnScreen(element);
                Assert.That(rect.xMin >= 0 && rect.yMin >= 0 && rect.xMax <= 1 && rect.yMax <= 1, $"{size}: {element} is cut: {rect}");
            }
        }

        protected void AssertApart(string size, string a, string b) =>
            Assert.That(OnScreen(a).Overlaps(OnScreen(b)), Is.False, $"{size}: {a} and {b} overlap");

        protected static IEnumerator Shot(string shotName, Camera camera, int width, int height)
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
            Object.Destroy(target);
            Object.Destroy(picture);
        }

        private static IEnumerable<Image> Images() => Object.FindAnyObjectByType<Hud>().GetComponentsInChildren<Image>();

        protected Rect OnScreen(string element)
        {
            var corners = new Vector3[4];
            Find(element).GetWorldCorners(corners);
            var min = _camera.WorldToViewportPoint(corners[0]);
            var max = _camera.WorldToViewportPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
