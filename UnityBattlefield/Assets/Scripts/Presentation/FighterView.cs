using System;
using System.Collections;
using Middlearth.Domain;
using UnityEngine;

namespace Middlearth.Presentation
{
    /// <summary>Draws and animates one fighter. It never decides rules, it only plays what already happened.</summary>
    public sealed class FighterView : MonoBehaviour
    {
        public const float Height = 5.1f;
        private const float StepSeconds = .62f;

        private static readonly int FlashColor = Shader.PropertyToID("_FlashColor");
        private static readonly int Tint = Shader.PropertyToID("_Color");

        private FighterRig _rig;
        private PuppetMesh _puppet;
        private Transform _body;
        private Material _material;
        private SpriteRenderer _shadow;
        private Effects _effects;
        private Sounds _sounds;
        private Pose _pose;
        private Color _flash;
        private float _phase;
        private bool _dead;
        private MeshRenderer _renderer;
        private int _order;

        public int Facing { get; private set; }
        public FighterRig Rig => _rig;
        public Vector3 Chest => transform.position + new Vector3(0, Height * .55f, 0);
        public Vector3 Head => transform.position + new Vector3(0, Height * .93f, 0);
        private Vector3 WeaponTip => _body.TransformPoint(_puppet.WeaponTip(_pose, Facing));

        public static FighterView Create(FighterClass fighterClass, int facing, Vector3 position, Transform parent, Effects effects, Sounds sounds, int order)
        {
            var rig = FighterRig.For(fighterClass);
            var view = new GameObject(rig.Sprite).AddComponent<FighterView>();
            view.transform.SetParent(parent, false);
            view.transform.position = position;
            view._sounds = sounds;
            view.Build(rig, facing, effects, order);
            return view;
        }

        private void Build(FighterRig rig, int facing, Effects effects, int order)
        {
            _rig = rig;
            _effects = effects;
            Facing = facing;
            _phase = facing > 0 ? 0 : 1.7f;
            _puppet = new PuppetMesh(rig, Height);

            _body = new GameObject("Body").transform;
            _body.SetParent(transform, false);
            _body.gameObject.AddComponent<MeshFilter>().sharedMesh = _puppet.Mesh;
            _material = new Material(Resources.Load<Shader>("Shaders/FighterPuppet"))
            {
                mainTexture = Resources.Load<Texture2D>("Fighters/" + rig.Sprite)
            };
            var meshRenderer = _body.gameObject.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = _material;
            meshRenderer.sortingOrder = order;
            _renderer = meshRenderer;
            _order = order;

            _shadow = Textures.Spawn("Shadow", Textures.Glow, transform, transform.position + new Vector3(0, .02f, 0),
                new Vector2(3.9f, .85f), new Color(0, 0, 0, .85f), 5, false);
        }

        private void OnDestroy()
        {
            Destroy(_material);
            Destroy(_puppet.Mesh);
        }

        private void LateUpdate()
        {
            var time = Time.time + _phase;
            var alive = _pose;
            if (!_dead)
            {
                alive.Breath += Mathf.Sin(time * 2.1f) * 7;
                alive.Lean += Mathf.Sin(time * 1.05f) * .7f;
                alive.Arm += Mathf.Sin(time * 2.1f + .9f) * 1.1f;
            }

            _puppet.Apply(alive, Facing, time);
            _flash.a = Mathf.MoveTowards(_flash.a, 0, Time.deltaTime * 3.2f);
            _material.SetColor(FlashColor, _flash);
        }

        /// <summary>Walks to another cell, facing the opponent even when stepping back.</summary>
        public IEnumerator Walk(float targetX)
        {
            var start = transform.position;
            var direction = Mathf.Sign(targetX - start.x) * Facing;
            const int steps = 2;
            for (var t = 0f; t < 1; t += Time.deltaTime / (StepSeconds * steps * .75f))
            {
                var eased = t * t * (3 - 2 * t);
                var cycle = t * steps * Mathf.PI * 2 * direction;
                var strength = Mathf.Clamp01(Mathf.Min(t, 1 - t) * 7);
                var stride = (_rig.Robe ? 6 : 13) * strength;
                var lift = (_rig.Robe ? 18 : 58) * strength;
                _pose = new Pose
                {
                    Lean = (direction > 0 ? 5 : -4) * strength,
                    Arm = Mathf.Sin(cycle) * 3 * strength,
                    LegLeft = Mathf.Sin(cycle) * stride,
                    LegRight = -Mathf.Sin(cycle) * stride,
                    LiftLeft = Mathf.Max(0, Mathf.Cos(cycle)) * lift,
                    LiftRight = Mathf.Max(0, -Mathf.Cos(cycle)) * lift
                };
                _body.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(cycle)) * .09f * strength, 0);
                transform.position = new Vector3(Mathf.Lerp(start.x, targetX, eased), start.y, start.z);
                yield return null;
            }

            transform.position = new Vector3(targetX, start.y, start.z);
            _body.localPosition = Vector3.zero;
            _pose = default;
        }

        /// <summary>Plays the attack and calls <paramref name="onImpact"/> at the moment the blow or shot arrives.</summary>
        public IEnumerator Attack(FighterView target, bool ranged, bool hits, Action onImpact)
        {
            _renderer.sortingOrder = _order + 10; // the attacker is drawn in front
            var windup = new Pose { Lean = -7, Arm = _rig.Windup, Crouch = 30, LegLeft = -3, LegRight = 3 };
            var strike = new Pose { Lean = 10, Arm = _rig.Strike, Crouch = 14, LegLeft = 9, LegRight = -9 };
            var goal = hits ? target.Chest : target.Chest + new Vector3(Facing * 3.4f, 1.3f, 0);

            switch (_rig.Style)
            {
                case AttackStyle.Shot:
                    yield return To(new Pose { Lean = 9, Arm = _rig.Windup, Crouch = 24 }, .34f);
                    yield return new WaitForSeconds(.16f);
                    _sounds.Play(_rig.Launch);
                    _effects.Flash(WeaponTip, _rig.Accent, 2.4f, .16f);
                    _effects.Sparks(WeaponTip, _rig.Accent, 7, 3.5f);
                    StartCoroutine(To(new Pose { Lean = -6, Arm = _rig.Strike }, .07f));
                    yield return _effects.Projectile(WeaponTip, goal, new Color(1, .93f, .7f), 34, .26f);
                    onImpact();
                    break;

                case AttackStyle.Cast:
                    yield return To(windup, .30f);
                    _sounds.Play(_rig.Launch); // it gathers for as long as the light below, and then leaves
                    var charge = Textures.Spawn("Charge", Textures.Glow, transform, WeaponTip, Vector2.one * .3f, _rig.Accent, 41);
                    var unit = charge.transform.localScale / .3f;
                    for (var t = 0f; t < 1; t += Time.deltaTime / .42f)
                    {
                        charge.transform.position = WeaponTip;
                        charge.transform.localScale = unit * Mathf.Lerp(.3f, 2.3f, t) * (1 + .1f * Mathf.Sin(t * 50));
                        yield return null;
                    }

                    Destroy(charge.gameObject);
                    StartCoroutine(To(strike, .12f));
                    yield return _effects.Projectile(WeaponTip, goal, _rig.Accent, ranged ? 15 : 12, .85f);
                    onImpact();
                    if (hits)
                    {
                        _effects.Shockwave(goal, _rig.Accent, 3.2f);
                    }

                    break;

                default:
                    yield return To(windup, .26f);
                    _sounds.Play(_rig.Launch);
                    StartCoroutine(To(strike, .11f));
                    yield return Lunge(.5f, .11f);
                    if (_rig.Style == AttackStyle.Slash)
                    {
                        _effects.Slash(target.Chest - new Vector3(Facing * .5f, 0, 0), Facing, new Color(_rig.Accent.r, _rig.Accent.g, _rig.Accent.b, .7f), 3.5f, 0);
                    }
                    else
                    {
                        _effects.Shockwave(goal, _rig.Accent, _rig.Style == AttackStyle.Smash ? 3.6f : 2.5f);
                    }

                    onImpact();
                    yield return new WaitForSeconds(.13f);
                    break;
            }

            StartCoroutine(Lunge(0, .24f));
            yield return To(default, .28f);
            _renderer.sortingOrder = _order;
        }

        public IEnumerator Hurt(Color color)
        {
            Flash(new Color(1, .22f, .15f), .5f);
            _effects.Sparks(Chest, color, 13, 5);
            StartCoroutine(Lunge(-.42f, .08f));
            yield return To(new Pose { Lean = -13, Arm = 6, Crouch = 18 }, .08f);
            StartCoroutine(Lunge(0, .26f));
            yield return To(default, .28f);
        }

        public IEnumerator Dodge()
        {
            StartCoroutine(Lunge(-.6f, .12f));
            yield return To(new Pose { Lean = -15, Crouch = 55, LegLeft = 6, LegRight = -6 }, .13f);
            StartCoroutine(Lunge(0, .26f));
            yield return To(default, .28f);
        }

        public IEnumerator Heal()
        {
            var color = new Color(.55f, 1, .5f);
            Flash(color, .45f);
            _effects.Shockwave(transform.position + new Vector3(0, .4f, 0), color, 3.4f);
            StartCoroutine(To(new Pose { Lean = -4, Arm = 5, Breath = 16 }, .3f));
            for (var i = 0; i < 5; i++)
            {
                _effects.Sparks(Chest + new Vector3(UnityEngine.Random.Range(-.8f, .8f), -1.2f, 0), color, 4, 1.4f, -4);
                yield return new WaitForSeconds(.1f);
            }

            yield return To(default, .3f);
        }

        public IEnumerator Fall()
        {
            _dead = true;
            yield return To(new Pose { Lean = -16, Crouch = 90, Arm = -6 }, .3f);
            var rest = new Vector3(Facing * .6f, .8f, 0);
            for (var t = 0f; t < 1; t += Time.deltaTime / .55f)
            {
                _body.localRotation = Quaternion.Euler(0, 0, Facing * 84 * t * t);
                _body.localPosition = rest * (t * t);
                yield return null;
            }

            _body.localRotation = Quaternion.Euler(0, 0, Facing * 84);
            _body.localPosition = rest;
            _effects.Sparks(transform.position + new Vector3(-Facing * 2, .2f, 0), new Color(.5f, .42f, .28f, .7f), 16, 3);
            _shadow.color = new Color(0, 0, 0, .4f);
            _material.SetColor(Tint, new Color(.62f, .62f, .66f, 1));
        }

        public void Flash(Color color, float strength)
        {
            _flash = color;
            _flash.a = strength;
        }

        private IEnumerator To(Pose target, float duration)
        {
            var from = _pose;
            for (var t = 0f; t < 1; t += Time.deltaTime / duration)
            {
                _pose = Pose.Lerp(from, target, t * t * (3 - 2 * t));
                yield return null;
            }

            _pose = target;
        }

        private IEnumerator Lunge(float distance, float duration)
        {
            var from = _body.localPosition;
            var to = new Vector3(distance * Facing, 0, 0);
            for (var t = 0f; t < 1; t += Time.deltaTime / duration)
            {
                _body.localPosition = Vector3.Lerp(from, to, t * t * (3 - 2 * t));
                yield return null;
            }

            _body.localPosition = to;
        }
    }
}
