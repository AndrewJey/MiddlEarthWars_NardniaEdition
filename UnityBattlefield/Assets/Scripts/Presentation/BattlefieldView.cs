using Middlearth.Domain;
using UnityEngine;

namespace Middlearth.Presentation
{
    /// <summary>The forest: parallax layers, floating leaves and the marks that show how far each fighter can move.</summary>
    public sealed class BattlefieldView : MonoBehaviour
    {
        public const float GroundLevel = -3.65f;
        public const float CellSize = 2.15f;

        private static readonly Color Idle = new Color(1, .95f, .75f, .10f);
        private static readonly Color Active = new Color(1, .80f, .30f, .75f);
        private static readonly Color Open = new Color(.45f, 1, .45f, .55f);
        private static readonly Color Closed = new Color(1, .25f, .18f, .60f);

        private static readonly Color Moonlight = new Color(.36f, .46f, .74f);

        private Camera _camera;
        private SpriteRenderer[] _layers;
        private ParticleSystem _fireflies;
        private Transform _front;
        private SpriteRenderer[] _cells;
        private SpriteRenderer[] _edges;
        private int _cellCount;
        private float _focus;
        private float _zoom = 5.3f;

        public void Build(Camera sceneCamera, int cells)
        {
            _camera = sceneCamera;
            _cellCount = cells;

            var back = Layer("Forest", "Forest/forest_back", 0);
            back.position = Vector3.zero;
            _front = Layer("Ferns", "Forest/forest_front", 60);
            _layers = new[] { back.GetComponent<SpriteRenderer>(), _front.GetComponent<SpriteRenderer>() };
            _front.localScale = Vector3.Scale(_front.localScale, new Vector3(1.15f, 1, 1)); // it slides, so it must be wider than the forest

            _cells = new SpriteRenderer[cells];
            for (var i = 0; i < cells; i++)
            {
                _cells[i] = Textures.Spawn("Cell " + i, Textures.Ring, transform, new Vector3(CellX(i), GroundLevel, 0), new Vector2(1.75f, .46f), Idle, 3);
            }

            _edges = new SpriteRenderer[2];
            for (var side = 0; side < 2; side++)
            {
                var x = side == 0 ? CellX(0) - CellSize * .62f : CellX(cells - 1) + CellSize * .62f;
                _edges[side] = Textures.Spawn("Edge " + side, Textures.Glow, transform, new Vector3(x, GroundLevel + 1.3f, 0), new Vector2(.5f, 5.5f), Color.clear, 4);
            }

            Leaves();
            Fireflies();
        }

        /// <summary>By night the forest turns blue and there are many more fireflies.</summary>
        public void Night(bool on)
        {
            foreach (var layer in _layers)
            {
                layer.color = on ? Moonlight : Color.white;
            }

            var emission = _fireflies.emission;
            emission.rateOverTime = on ? 22 : 7;
        }

        /// <summary>No battle: no marks on the ground, and the camera goes back to the middle.</summary>
        public void Rest()
        {
            foreach (var cell in _cells)
            {
                cell.color = Color.clear;
            }

            _edges[0].color = _edges[1].color = Color.clear;
            _focus = 0;
            _zoom = 5.3f;
        }

        public float CellX(int cell) => (cell - (_cellCount - 1) * .5f) * CellSize;

        public Vector3 CellPosition(int cell) => new Vector3(CellX(cell), GroundLevel, 0);

        /// <summary>Highlights the active cell, the cells within reach (green) and the limits already met (red).</summary>
        public void ShowLimits(Arena arena, int side, bool visible)
        {
            foreach (var cell in _cells)
            {
                cell.color = Idle;
            }

            _edges[0].color = _edges[1].color = Color.clear;
            if (!visible)
            {
                return;
            }

            var current = arena.CellOf(side);
            var forward = side == 0 ? 1 : -1;
            _cells[current].color = Active;
            if (arena.AdvanceLimit() == MoveLimit.None)
            {
                _cells[current + forward].color = Open;
            }

            switch (arena.RetreatLimit(side))
            {
                case MoveLimit.None:
                    _cells[current - forward].color = Open;
                    break;
                case MoveLimit.MaxDistance:
                    _cells[current - forward].color = Closed;
                    break;
                case MoveLimit.FieldEdge:
                    _edges[side].color = Closed;
                    break;
            }
        }

        /// <summary>The camera follows the duel and closes in when the fighters are face to face.</summary>
        public void Focus(Arena arena)
        {
            _focus = (CellX(arena.CellOf(0)) + CellX(arena.CellOf(1))) * .5f;
            _zoom = Mathf.Lerp(4.75f, 5.3f, arena.Distance / (float)arena.MaxDistance);
        }

        private void LateUpdate()
        {
            if (!_camera)
            {
                return;
            }

            var blend = 1 - Mathf.Exp(-Time.deltaTime * 2.6f);
            const float worldHalfWidth = 2560 / 240f;
            const float worldHalfHeight = 1280 / 240f;
            // Wide windows close in so the forest fills them (up to 21:9; closer than 4.4 would cut the heads).
            var widest = Mathf.Max(4.4f, worldHalfWidth / _camera.aspect);
            var half = Mathf.Min(Mathf.Lerp(_camera.orthographicSize, _zoom, blend), widest);
            _camera.orthographicSize = half;
            var room = Mathf.Max(0, worldHalfWidth - half * _camera.aspect);
            var x = Mathf.Lerp(_camera.transform.position.x, Mathf.Clamp(_focus * .6f, -room, room), blend);
            _camera.transform.position = new Vector3(Mathf.Clamp(x, -room, room), -(worldHalfHeight - half), -10);
            _front.position = new Vector3(-_camera.transform.position.x * .35f, _camera.transform.position.y - half + 1.15f, 0);
        }

        private Transform Layer(string layerName, string resource, int order)
        {
            var layer = new GameObject(layerName).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(transform, false);
            layer.sprite = Resources.Load<Sprite>(resource);
            layer.sortingOrder = order;
            layer.transform.localScale = Vector3.one * (layer.sprite.pixelsPerUnit / 120f);
            return layer.transform;
        }

        private void Leaves()
        {
            var system = Particles("Leaves", 45, new Vector3(0, 6, 0), new Vector3(24, .5f, 1), 30);
            var main = system.main;
            main.startLifetime = 13;
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(.14f, .30f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.52f, .62f, .16f, .8f), new Color(.72f, .52f, .16f, .8f));
            main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            var emission = system.emission;
            emission.rateOverTime = 2.6f;
            Drift(system, new Vector2(-.75f, -.2f), new Vector2(-1.1f, -.65f), .5f);
            var spin = system.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-2, 2);
            system.GetComponent<ParticleSystemRenderer>().sharedMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = Textures.Leaf.texture };
            system.Play();
        }

        private void Fireflies()
        {
            var system = _fireflies = Particles("Fireflies", 100, new Vector3(0, -.5f, 0), new Vector3(21, 6, 1), 6);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3, 6);
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(.06f, .2f);
            main.startColor = new Color(.95f, 1, .5f, .75f);
            var emission = system.emission;
            emission.rateOverTime = 7;
            Drift(system, new Vector2(-.15f, .15f), new Vector2(-.05f, .25f), .35f);
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .3f), new GradientAlphaKey(.35f, .6f), new GradientAlphaKey(0, 1) });
            fade.color = gradient;
            system.GetComponent<ParticleSystemRenderer>().sharedMaterial = new Material(Textures.GlowMaterial) { mainTexture = Textures.Glow.texture };
            system.Play();
        }

        private static void Drift(ParticleSystem system, Vector2 x, Vector2 y, float turbulence)
        {
            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(x.x, x.y);
            velocity.y = new ParticleSystem.MinMaxCurve(y.x, y.y);
            velocity.z = new ParticleSystem.MinMaxCurve(0, 0);
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = turbulence;
            noise.frequency = .3f;
        }

        private ParticleSystem Particles(string systemName, int max, Vector3 position, Vector3 area, int order)
        {
            var system = new GameObject(systemName).AddComponent<ParticleSystem>();
            system.Stop();
            system.transform.SetParent(transform, false);
            system.transform.position = position;
            var main = system.main;
            main.maxParticles = max;
            main.prewarm = true;
            main.loop = true;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = area;
            system.GetComponent<ParticleSystemRenderer>().sortingOrder = order;
            return system;
        }
    }
}
