using System;
using System.Linq;
using System.Text;
using Middlearth.Domain;
using UnityEngine;

namespace Middlearth.Presentation
{
    /// <summary>Decides which screen comes next. What happens inside a battle belongs to <see cref="BattleDirector"/>.</summary>
    public sealed class Navigator
    {
        public const string NightKey = "night";
        private const int SaveNameLimit = 60;
        private const int MatchesShown = 50;

        private readonly BattleDirector _director;
        private readonly BattlefieldView _field;
        private readonly Hud _hud;
        private readonly Storage _storage;
        private Action _closePage;

        public Navigator(BattleDirector director, BattlefieldView field, Hud hud, Storage storage)
        {
            _director = director;
            _field = field;
            _hud = hud;
            _storage = storage;

            hud.Menu.NewGamePressed += SetUp;
            hud.Menu.ContinuePressed += () => Resume(storage.Battles[0]);
            hud.Menu.StatsPressed += () => Stats(Menu);
            hud.Menu.RulesPressed += Rules;
            hud.Menu.CreditsPressed += Credits;
            hud.Menu.LanguagePicked += director.Speak;
            hud.Menu.NightPressed += () => Night(!IsNight);

            hud.Setup.FightPressed += Fight;
            hud.Setup.BackPressed += Menu;
            hud.Setup.LoadPressed += SavedBattles;
            hud.Setup.FighterPicked += director.Pick;

            hud.Battle.SavePressed += Save;
            hud.Battle.LeavePressed += AskToLeave;
            director.Decided += battle => storage.Register(battle);

            hud.Summary.RematchPressed += () => director.StartBattle(new SystemRandomSource());
            hud.Summary.ChoosePressed += SetUp;
            hud.Summary.StatsPressed += () => Stats(() => hud.Show(hud.Battle.Root, hud.Summary.Root));
            hud.Summary.MenuPressed += Menu;
            hud.Page.BackPressed += () => _closePage();
            Night(IsNight);
        }

        private static bool IsNight => PlayerPrefs.GetInt(NightKey) == 1;

        public void Menu()
        {
            _director.Leave();
            _hud.Menu.AllowContinue(_storage.Battles.Count > 0);
            _hud.Show(_hud.Menu.Root);
        }

        /// <summary>The Escape key, which on Android is also the button or gesture to go back.</summary>
        public void Back()
        {
            if (_hud.Dialog.Open)
            {
                _hud.Dialog.Close();
            }
            else if (_hud.Setup.StopWriting())
            {
                return; // back only ended the writing
            }
            else if (Visible(_hud.Page.Root))
            {
                _closePage();
            }
            else if (Visible(_hud.Setup.Root) || Visible(_hud.Summary.Root))
            {
                Menu();
            }
            else if (Visible(_hud.Battle.Root))
            {
                AskToLeave();
            }
            else if (Application.platform == RuntimePlatform.Android)
            {
                Application.Quit();
            }
        }

        private static bool Visible(RectTransform screen) => screen.gameObject.activeSelf;

        private void Night(bool on)
        {
            PlayerPrefs.SetInt(NightKey, on ? 1 : 0);
            _field.Night(on);
            _hud.Menu.MarkNight(on);
        }

        private void SetUp()
        {
            _director.Leave();
            _hud.Show(_hud.Setup.Root);
        }

        private void Fight()
        {
            var names = new[] { Clean(_hud.Setup.NameOf(0)), Clean(_hud.Setup.NameOf(1)) };
            if (names.Any(name => name.Length == 0))
            {
                _hud.Dialog.Tell(Texts.MissingData, Texts.MissingNames);
                return;
            }

            for (var side = 0; side < 2; side++)
            {
                _director.Name(side, names[side]);
            }

            _director.StartBattle(new SystemRandomSource());
        }

        /// <summary>The same name must be the same player, however the keyboard writes its accents.</summary>
        private static string Clean(string name) => name.Normalize(NormalizationForm.FormC).Trim();

        private void AskToLeave()
        {
            if (!_director.Busy)
            {
                _hud.Dialog.Ask(Texts.Menu, Texts.LeaveQuestion, Texts.Leave, Menu);
            }
        }

        private void Save()
        {
            var battle = _director.Battle;
            _hud.Dialog.AskText(Texts.Save, Texts.SaveQuestion, Texts.SaveAccept, Texts.SaveName(battle), SaveNameLimit, name =>
            {
                if (Clean(name).Length > 0)
                {
                    _hud.Dialog.Tell(Texts.Save, _storage.Save(battle, Clean(name)) ? Texts.Saved : Texts.NotSaved);
                }
            });
        }

        private void Resume(SavedBattle saved)
        {
            if (!_director.Resume(saved, new SystemRandomSource()))
            {
                _hud.Dialog.Tell(Texts.LoadBattle, Texts.NotLoaded);
            }
        }

        private PageScreen Open(string title, Action close)
        {
            _closePage = close;
            _hud.Page.Open(title);
            _hud.Show(_hud.Page.Root);
            return _hud.Page;
        }

        private void SavedBattles()
        {
            var page = Open(Texts.LoadBattle, SetUp);
            page.Heading(_storage.Battles.Count > 0 ? Texts.ChooseSaved : Texts.NoSaved);
            foreach (var saved in _storage.Battles)
            {
                page.Row("Saved", saved.Name, Texts.SavedDetails(saved),
                    () => _hud.Dialog.Ask(Texts.LoadBattle, Texts.LoadQuestion(saved.Name), Texts.Accept, () => Resume(saved)));
            }
        }

        private void Stats(Action close)
        {
            var records = _storage.Records;
            var page = Open(Texts.PlayerStats, close);
            if (records.Players.Count == 0)
            {
                page.Heading(Texts.NoMatches);
                return;
            }

            foreach (var player in records.Ranking())
            {
                page.Row("PlayerRecord", player.Name, Texts.Record(player));
            }

            page.Heading(Texts.History(Math.Min(MatchesShown, records.Matches.Count), records.Matches.Count));
            foreach (var match in Enumerable.Reverse(records.Matches).Take(MatchesShown))
            {
                page.Row("MatchRecord", Texts.MatchWinner(match), Texts.MatchDetails(match));
            }
        }

        private void Rules()
        {
            var page = Open(Texts.Rules, Menu);
            foreach (var (heading, body) in Texts.RulesPage)
            {
                page.Heading(heading);
                page.Paragraph(body);
            }

            page.Paragraph(Texts.FilesPlace + "\n" + Application.persistentDataPath);
            var log = Application.consoleLogPath;
            if (!string.IsNullOrEmpty(log))
            {
                page.Row("CopyLog", Texts.CopyLog, log, () =>
                {
                    GUIUtility.systemCopyBuffer = log;
                    _hud.Dialog.Tell(Texts.CopyLog, Texts.Copied);
                });
            }
        }

        private void Credits()
        {
            var page = Open(Texts.Credits, Menu);
            foreach (var (heading, body) in Texts.CreditsPage)
            {
                page.Heading(heading);
                page.Paragraph(body);
            }
        }
    }
}
