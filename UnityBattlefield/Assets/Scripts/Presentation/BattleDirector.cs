using System.Collections;
using Middlearth.Domain;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Middlearth.Presentation
{
    /// <summary>
    /// Entry point of the scene. Asks the domain what happens, then plays it on screen.
    /// Keyboard: A / left and D / right move the active fighter in that direction of the screen, space = attack, H = heal.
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

        private readonly FighterClass[] _picks = new FighterClass[2];
        private readonly FighterView[] _views = new FighterView[2];
        private BattlefieldView _field;
        private Effects _effects;
        private Hud _hud;

        public Battle Battle { get; private set; }
        public bool Busy { get; private set; }
        public bool Playing => Battle != null && Battle.Outcome == BattleOutcome.InProgress;

        public FighterView ViewAt(int side) => _views[side];

        private void Awake()
        {
            startDistance = Mathf.Min(startDistance, maxDistance);
            var title = Resources.Load<Font>("Fonts/LifeCraft_Font");
            var body = Resources.Load<Font>("Fonts/OpenSans-Semibold");
            var sceneCamera = Camera.main;

            _field = new GameObject("Battlefield").AddComponent<BattlefieldView>();
            _field.Build(sceneCamera, cells);
            _effects = new GameObject("Effects").AddComponent<Effects>();
            _effects.Initialize(body);
            _hud = new GameObject("Hud", typeof(RectTransform)).AddComponent<Hud>();
            _hud.Build(sceneCamera, title, body);

            _hud.AttackPressed += Attack;
            _hud.HealPressed += Heal;
            _hud.AdvancePressed += () => Move(true);
            _hud.RetreatPressed += () => Move(false);
            _hud.FightPressed += () => StartBattle(new SystemRandomSource());
            _hud.RematchPressed += () => StartBattle(new SystemRandomSource());
            _hud.ChoosePressed += _hud.ShowSelection;
            _hud.FighterPicked += Pick;

            Pick(0, player1);
            Pick(1, player2);
            _hud.ShowSelection();
            PlayMusic();
        }

        public void Pick(int side, FighterClass fighter)
        {
            _picks[side] = fighter;
            _hud.MarkPick(side, fighter);
        }

        public void StartBattle(IRandomSource random)
        {
            StopAllCoroutines();
            Busy = false;
            Battle = new Battle(
                new Fighter(_picks[0], FighterRig.For(_picks[0]).Name),
                new Fighter(_picks[1], FighterRig.For(_picks[1]).Name),
                random,
                new Arena(cells, startDistance, maxDistance));

            for (var side = 0; side < 2; side++)
            {
                if (_views[side])
                {
                    Destroy(_views[side].gameObject);
                }

                _views[side] = FighterView.Create(_picks[side], side == 0 ? 1 : -1, _field.CellPosition(Battle.Arena.CellOf(side)), transform, _effects, 10 + side);
            }

            _hud.ShowBattle(Battle);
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
                StartCoroutine(PlayMove());
            }
            else
            {
                _effects.Text(_views[Battle.ActiveSide].Head, Texts.MoveHint(limit), new Color(1, .55f, .4f), .62f);
            }
        }

        private bool CanAct => Playing && !Busy;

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

                _hud.Refresh(Battle, false);
            });

            yield return new WaitForSeconds(.4f);
            yield return Finish(result.EndsTurn);
        }

        private IEnumerator PlayHeal()
        {
            Begin();
            var view = _views[Battle.ActiveSide];
            var healed = Battle.Heal();
            _effects.Text(view.Head, "+" + healed, new Color(.5f, 1, .45f));
            _hud.Refresh(Battle, false);
            yield return view.Heal();
            yield return Finish(true);
        }

        private IEnumerator PlayMove()
        {
            Begin();
            var side = Battle.ActiveSide;
            _field.Focus(Battle.Arena);
            _hud.Refresh(Battle, false);
            yield return _views[side].Walk(_field.CellX(Battle.Arena.CellOf(side)));
            yield return Finish(true);
        }

        private void Begin()
        {
            Busy = true;
            _hud.Refresh(Battle, false);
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

            _hud.Refresh(Battle, false);
            for (var side = 0; side < 2; side++)
            {
                if (Battle.FighterAt(side).IsDead)
                {
                    StartCoroutine(_views[side].Fall());
                }
            }

            yield return new WaitForSeconds(1.3f);
            _hud.ShowResult(Message());
            Busy = false;
        }

        private void Ready()
        {
            Busy = false;
            _field.Focus(Battle.Arena);
            _field.ShowLimits(Battle.Arena, Battle.ActiveSide, true);
            _hud.Refresh(Battle, true);
        }

        private string Message()
        {
            switch (Battle.Outcome)
            {
                case BattleOutcome.Side0Wins: return Texts.Winner(0, Battle.FighterAt(0).Name);
                case BattleOutcome.Side1Wins: return Texts.Winner(1, Battle.FighterAt(1).Name);
                default: return Texts.Draw;
            }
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
