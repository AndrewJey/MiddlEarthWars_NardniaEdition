using System;
using System.Collections;
using Middlearth.Domain;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Middlearth.Presentation
{
    /// <summary>
    /// Entry point of the scene. Asks the domain what happens, then plays it on screen.
    /// Keyboard: A / left and D / right move the active fighter in that direction of the screen, space = attack, H = heal, Esc = back.
    /// </summary>
    public sealed class BattleDirector : MonoBehaviour
    {
        [Header("Battlefield limits")]
        [SerializeField, Range(5, 8), Tooltip("Total space: number of cells of the field.")]
        private int cells = Arena.DefaultCells;

        [SerializeField, Range(1, 3), Tooltip("Maximum retreat: largest distance allowed between fighters.")]
        private int maxDistance = Arena.DefaultMaxDistance;

        [SerializeField, Range(0, 3), Tooltip("Distance between fighters when the battle starts.")]
        private int startDistance = Arena.DefaultStartDistance;

        [Header("Default fighters")]
        [SerializeField] private FighterClass player1 = FighterClass.HumanSword;
        [SerializeField] private FighterClass player2 = FighterClass.OrcHammer;

        [SerializeField, Range(0, 1)] private float musicVolume = .35f;
        [SerializeField, Range(0, 1)] private float soundVolume = .8f;

        private readonly FighterClass[] _picks = new FighterClass[2];
        private readonly string[] _names = new string[2];
        private readonly FighterView[] _views = new FighterView[2];
        private BattlefieldView _field;
        private Effects _effects;
        private Sounds _sounds;
        private Hud _hud;
        private Navigator _navigator;
        private InputAction _back;

        public Battle Battle { get; private set; }
        public bool Busy { get; private set; }
        public bool Playing => Battle != null && Battle.Outcome == BattleOutcome.InProgress;

        /// <summary>The battle has just ended, before the loser falls.</summary>
        public event Action<Battle> Decided;

        public FighterView ViewAt(int side) => _views[side];

        private void Awake()
        {
            startDistance = Mathf.Min(startDistance, maxDistance);
            Texts.Language = LanguagePreference.Load();
            Application.targetFrameRate = 60; // phones run at 30 unless told otherwise
            var title = Resources.Load<Font>("Fonts/LifeCraft_Font");
            var button = Resources.Load<Font>("Fonts/Starcraft Normal");
            var body = Resources.Load<Font>("Fonts/UbuntuMono");
            var accents = Resources.Load<Font>("Fonts/Exocet Heavy");
            var sceneCamera = Camera.main;

            _field = new GameObject("Battlefield").AddComponent<BattlefieldView>();
            _field.Build(sceneCamera, cells);
            _effects = new GameObject("Effects").AddComponent<Effects>();
            _effects.Initialize(body);
            _sounds = new GameObject("Sounds").AddComponent<Sounds>();
            _sounds.Initialize(soundVolume);
            _hud = new GameObject("Hud", typeof(RectTransform)).AddComponent<Hud>();
            _hud.Build(sceneCamera, new Kit(title, button, body, accents));

            _hud.Battle.AttackPressed += Attack;
            _hud.Battle.HealPressed += Heal;
            _hud.Battle.AdvancePressed += () => Move(true);
            _hud.Battle.RetreatPressed += () => Move(false);
            _navigator = new Navigator(this, _field, _hud, new Storage());

            // Escape is also the gesture to go back of Android, which presses and releases at once. Asking for the key in
            // every frame misses the first gesture, so an action listens for it.
            _back = new InputAction("Back", InputActionType.Button, "<Keyboard>/escape");
            _back.performed += _ => _navigator.Back();
            _back.Enable();

            Pick(0, player1);
            Pick(1, player2);
            _hud.Translate();
            _navigator.Menu();
            PlayMusic();
        }

        private void OnDestroy() => _back.Dispose();

        public void Pick(int side, FighterClass fighter)
        {
            _picks[side] = fighter;
            _hud.Setup.MarkPick(side, fighter);
        }

        public void Name(int side, string player)
        {
            _names[side] = player;
            _hud.Setup.WriteName(side, player);
        }

        public void Speak(Language language)
        {
            Texts.Language = language;
            LanguagePreference.Save(language);
            _hud.Translate();
        }

        public void StartBattle(IRandomSource random) =>
            Enter(new Battle(NewFighter(0), NewFighter(1), random, new Arena(cells, startDistance, maxDistance)));

        /// <summary>Goes on with a saved battle. False when the file is damaged or does not fit this field.</summary>
        public bool Resume(SavedBattle saved, IRandomSource random)
        {
            if (!Battle.TryRestore(saved, random, cells, maxDistance, out var battle))
            {
                return false;
            }

            for (var side = 0; side < 2; side++)
            {
                Pick(side, battle.FighterAt(side).Class); // for the rematch
                Name(side, battle.FighterAt(side).Name);
            }

            Enter(battle);
            return true;
        }

        /// <summary>Takes the fighters out of the field.</summary>
        public void Leave()
        {
            StopAllCoroutines();
            Busy = false;
            Battle = null;
            for (var side = 0; side < 2; side++)
            {
                if (_views[side])
                {
                    Destroy(_views[side].gameObject);
                }
            }

            _field.Rest();
        }

        private Fighter NewFighter(int side) =>
            new Fighter(_picks[side], string.IsNullOrEmpty(_names[side]) ? Texts.Player(side) : _names[side]);

        private void Enter(Battle battle)
        {
            Leave();
            Battle = battle;
            for (var side = 0; side < 2; side++)
            {
                _views[side] = FighterView.Create(battle.FighterAt(side).Class, side == 0 ? 1 : -1, _field.CellPosition(battle.Arena.CellOf(side)), transform, _effects, _sounds, 10 + side);
            }

            _hud.ShowBattle(battle);
            Ready();
        }

        public void Attack()
        {
            if (CanAct && Battle.CanAttack)
            {
                StartCoroutine(PlayAttack());
            }
        }

        public void Heal()
        {
            if (CanAct && Battle.Active.LostHealth > 0)
            {
                StartCoroutine(PlayHeal());
            }
        }

        /// <summary>Moves one cell. The arena has the last word: at a limit nothing moves and the turn is kept.</summary>
        public void Move(bool forward)
        {
            if (!CanAct)
            {
                return;
            }

            var limit = forward ? Battle.Advance() : Battle.Retreat();
            if (limit == MoveLimit.None)
            {
                StartCoroutine(PlayMove(forward));
            }
            else
            {
                _effects.Text(_views[Battle.ActiveSide].Head, Texts.MoveHint(limit), new Color(1, .55f, .4f), .62f);
            }
        }

        private bool CanAct => Playing && !Busy && !_hud.Dialog.Open;

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !CanAct)
            {
                return;
            }

            // Keys follow the screen: "towards the opponent" is right for player 1 and left for player 2.
            var right = keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame;
            var left = keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame;
            if (right || left)
            {
                Move(right == (Battle.ActiveSide == 0));
            }
            else if (keyboard.spaceKey.wasPressedThisFrame)
            {
                Attack();
            }
            else if (keyboard.hKey.wasPressedThisFrame)
            {
                Heal();
            }
        }

        private IEnumerator PlayAttack()
        {
            Begin();
            var attacker = _views[Battle.ActiveSide];
            var defender = _views[1 - Battle.ActiveSide];
            var ranged = Battle.Arena.Distance > 0;
            var result = Battle.Attack();
            var hit = result.Outcome == AttackOutcome.Hit;

            yield return attacker.Attack(defender, ranged, hit, () =>
            {
                _sounds.Play(hit ? attacker.Rig.Impact : Sounds.Miss);
                _hud.Battle.Tell(Texts.Attacked(Battle.Active.Name, result));
                if (!hit)
                {
                    _effects.Text(defender.Head, Texts.Miss, Color.white, .8f);
                    StartCoroutine(defender.Dodge());
                    return;
                }

                _effects.Text(defender.Head, "-" + result.Damage, new Color(1, .35f, .22f), 1 + Mathf.Clamp01(result.Damage / 30f) * .5f);
                StartCoroutine(defender.Hurt(attacker.Rig.Accent));
                if (result.SelfDamage > 0)
                {
                    _effects.Text(attacker.Head, "-" + result.SelfDamage, new Color(1, .65f, .3f), .8f);
                    attacker.Flash(new Color(1, .3f, .2f), .5f);
                }

                _hud.Battle.Refresh(Battle, false);
            });

            yield return new WaitForSeconds(.4f);
            yield return Finish(result.EndsTurn);
        }

        private IEnumerator PlayHeal()
        {
            Begin();
            var view = _views[Battle.ActiveSide];
            var healed = Battle.Heal();
            _sounds.Play(view.Rig.Healing);
            _effects.Text(view.Head, "+" + healed, new Color(.5f, 1, .45f));
            _hud.Battle.Tell(Texts.Healed(Battle.Active, healed));
            _hud.Battle.Refresh(Battle, false);
            yield return view.Heal();
            yield return Finish(true);
        }

        private IEnumerator PlayMove(bool forward)
        {
            Begin();
            var side = Battle.ActiveSide;
            _sounds.Play(forward ? Sounds.Advance : Sounds.Retreat);
            _hud.Battle.Tell(Texts.Moved(Battle.Active.Name, forward));
            _field.Focus(Battle.Arena);
            _hud.Battle.Refresh(Battle, false);
            yield return _views[side].Walk(_field.CellX(Battle.Arena.CellOf(side)));
            yield return Finish(true);
        }

        private void Begin()
        {
            Busy = true;
            _hud.Battle.Refresh(Battle, false);
            _field.ShowLimits(Battle.Arena, Battle.ActiveSide, false);
        }

        private IEnumerator Finish(bool endsTurn)
        {
            if (Playing && endsTurn)
            {
                var effects = Battle.NextTurn();
                var view = _views[Battle.ActiveSide];
                if (effects.BleedDamage > 0)
                {
                    _effects.Text(view.Head, "-" + effects.BleedDamage, new Color(.85f, .1f, .1f), .8f);
                    _effects.Sparks(view.Chest, new Color(.9f, .05f, .05f), 8, 2.5f);
                    view.Flash(new Color(.8f, 0, 0), .5f);
                    yield return new WaitForSeconds(.35f);
                }

                if (effects.Healed > 0)
                {
                    _effects.Text(view.Head, "+" + effects.Healed, new Color(.5f, 1, .45f), .8f);
                    view.Flash(new Color(.4f, 1, .4f), .4f);
                    yield return new WaitForSeconds(.35f);
                }
            }

            if (Playing)
            {
                Ready();
                yield break;
            }

            Decided?.Invoke(Battle);
            _hud.Battle.Refresh(Battle, false);
            for (var side = 0; side < 2; side++)
            {
                if (Battle.FighterAt(side).IsDead)
                {
                    StartCoroutine(_views[side].Fall());
                }
            }

            yield return new WaitForSeconds(1.3f);
            _hud.ShowSummary(Battle);
            Busy = false;
        }

        private void Ready()
        {
            Busy = false;
            _field.Focus(Battle.Arena);
            _field.ShowLimits(Battle.Arena, Battle.ActiveSide, true);
            _hud.Battle.Refresh(Battle, true);
        }

        private void PlayMusic()
        {
            var clip = Resources.Load<AudioClip>("Audio/theme");
            if (!clip)
            {
                return;
            }

            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.volume = musicVolume;
            source.Play();
        }
    }
}
