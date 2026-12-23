using System.Linq;
using Middlearth.Domain;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Middlearth.Presentation
{
    /// <summary>The canvas with every screen. It shows them; <see cref="Navigator"/> decides which one.</summary>
    public sealed class Hud : MonoBehaviour
    {
        private Kit _kit;
        private RectTransform[] _screens;

        public MenuScreen Menu { get; private set; }
        public SetupScreen Setup { get; private set; }
        public BattleScreen Battle { get; private set; }
        public SummaryScreen Summary { get; private set; }
        public PageScreen Page { get; private set; }
        public Dialog Dialog { get; private set; }

        public void Build(Camera uiCamera, Kit kit)
        {
            _kit = kit;
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = uiCamera;
            canvas.planeDistance = 5;
            canvas.sortingOrder = 100;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // never less than 1920x1080 units, so nothing is cut
            gameObject.AddComponent<GraphicRaycaster>();
            if (!FindAnyObjectByType<EventSystem>())
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            }

            Battle = new BattleScreen(kit, transform);
            Summary = new SummaryScreen(kit, transform);
            Menu = new MenuScreen(kit, transform);
            Setup = new SetupScreen(kit, transform);
            Page = new PageScreen(kit, transform);
            Dialog = new Dialog(kit, transform); // the last one is drawn over the others
            _screens = new[] { Battle.Root, Summary.Root, Menu.Root, Setup.Root, Page.Root };
        }

        public void Show(params RectTransform[] visible)
        {
            foreach (var screen in _screens)
            {
                screen.gameObject.SetActive(visible.Contains(screen));
            }
        }

        public void ShowBattle(Battle battle)
        {
            Battle.Open(battle);
            Show(Battle.Root);
        }

        public void ShowSummary(Battle battle)
        {
            Battle.ShowActions(false);
            Battle.Tell(string.Empty);
            Summary.Fill(battle);
            Show(Battle.Root, Summary.Root);
        }

        public void Translate()
        {
            _kit.Translate();
            Menu.MarkLanguage(Texts.Language);
        }

        private void Update() => Battle.Animate(Time.deltaTime);
    }
}
