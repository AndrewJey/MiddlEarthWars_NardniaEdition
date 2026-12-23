using System;
using UnityEngine;

namespace Middlearth.Presentation
{
    /// <summary>Small shapes drawn once in memory: glows, rings, slashes and interface panels.</summary>
    public static class Textures
    {
        private static Sprite _glow;
        private static Sprite _ring;
        private static Sprite _slash;
        private static Sprite _streak;
        private static Sprite _panel;
        private static Sprite _square;
        private static Sprite _leaf;
        private static Material _glowMaterial;

        public static Sprite Glow => _glow ? _glow : _glow = Radial(d => Mathf.Pow(Mathf.Clamp01(1 - d), 2.2f));

        public static Sprite Ring => _ring ? _ring : _ring = Radial(d =>
            Mathf.Exp(-Mathf.Pow((d - .82f) / .045f, 2)) + .28f * Mathf.Exp(-Mathf.Pow((d - .60f) / .03f, 2)) + .16f * Mathf.Clamp01(1 - d));

        /// <summary>Crescent left in the air by a blade.</summary>
        public static Sprite Slash => _slash ? _slash : _slash = Draw(256, 256, (u, v) =>
        {
            var x = u * 2 - 1;
            var y = v * 2 - 1;
            var outer = Mathf.Sqrt(x * x + y * y);
            var inner = Mathf.Sqrt((x + .30f) * (x + .30f) + y * y);
            var body = Mathf.Clamp01((.95f - outer) * 9) * Mathf.Clamp01((inner - .82f) * 5);
            return body * Mathf.Clamp01(1.15f - Mathf.Abs(y));
        });

        public static Sprite Streak => _streak ? _streak : _streak = Draw(128, 32, (u, v) =>
            Mathf.Pow(u, 1.6f) * Mathf.Clamp01((1 - u) * 12) * Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(v * 2 - 1)), 1.5f));

        public static Sprite Leaf => _leaf ? _leaf : _leaf = Draw(64, 64, (u, v) =>
        {
            var x = Mathf.Abs(u * 2 - 1);
            var width = .42f * Mathf.Pow(Mathf.Sin(Mathf.PI * v), .8f) * (1.15f - .5f * v);
            var vein = x < .035f ? .72f : 1;
            return Mathf.Clamp01((width - x) * 14) * vein;
        });

        public static Sprite Square => _square ? _square : _square = Draw(8, 8, (u, v) => 1);

        /// <summary>Rounded panel, sliced so it can be stretched to any size.</summary>
        public static Sprite Panel
        {
            get
            {
                if (_panel)
                {
                    return _panel;
                }

                const int size = 48;
                const float radius = 13;
                var texture = NewTexture(size, size);
                for (var y = 0; y < size; y++)
                {
                    for (var x = 0; x < size; x++)
                    {
                        var dx = Mathf.Max(radius - x - .5f, x + .5f - (size - radius), 0);
                        var dy = Mathf.Max(radius - y - .5f, y + .5f - (size - radius), 0);
                        var depth = radius - Mathf.Sqrt(dx * dx + dy * dy);
                        if (dx <= 0 && dy <= 0)
                        {
                            depth = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y)) + .5f;
                        }

                        var border = Mathf.Clamp01(3.2f - depth);
                        var tone = Mathf.Lerp(.80f + .20f * y / size, 1.7f, border * .55f);
                        texture.SetPixel(x, y, new Color(tone, tone, tone, Mathf.Clamp01(depth)));
                    }
                }

                texture.Apply();
                return _panel = UnityEngine.Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0,
                    SpriteMeshType.FullRect, new Vector4(16, 16, 16, 16));
            }
        }

        public static Material GlowMaterial =>
            _glowMaterial ? _glowMaterial : _glowMaterial = new Material(Resources.Load<Shader>("Shaders/Glow"));

        public static SpriteRenderer Spawn(string name, Sprite sprite, Transform parent, Vector3 position, Vector2 size, Color color, int order, bool additive = true)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.transform.position = position;
            renderer.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1);
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            if (additive)
            {
                renderer.sharedMaterial = GlowMaterial;
            }

            return renderer;
        }

        private static Sprite Radial(Func<float, float> alpha) => Draw(128, 128, (u, v) =>
            alpha(new Vector2(u * 2 - 1, v * 2 - 1).magnitude));

        private static Sprite Draw(int width, int height, Func<float, float, float> alpha)
        {
            var texture = NewTexture(width, height);
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(alpha((x + .5f) / width, (y + .5f) / height))));
                }
            }

            texture.Apply();
            return UnityEngine.Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.5f, .5f), 100);
        }

        private static Texture2D NewTexture(int width, int height) => new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
    }
}
