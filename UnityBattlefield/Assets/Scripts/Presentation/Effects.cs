using System.Collections;
using UnityEngine;

namespace Middlearth.Presentation
{
    /// <summary>Short-lived visuals: projectiles, blade trails, sparks and floating numbers.</summary>
    public sealed class Effects : MonoBehaviour
    {
        private const int Order = 40;
        private Font _font;

        public void Initialize(Font font) => _font = font;

        public IEnumerator Projectile(Vector3 from, Vector3 to, Color color, float speed, float size)
        {
            var angle = Mathf.Atan2(to.y - from.y, to.x - from.x) * Mathf.Rad2Deg;
            var trail = Textures.Spawn("Projectile", Textures.Streak, transform, from, new Vector2(size * 3.4f, size), color, Order);
            var core = Textures.Spawn("Core", Textures.Glow, transform, from, Vector2.one * size * 1.5f, color, Order);
            trail.transform.rotation = Quaternion.Euler(0, 0, angle);
            var duration = Vector3.Distance(from, to) / speed;
            for (var t = 0f; t < duration; t += Time.deltaTime)
            {
                var p = Vector3.Lerp(from, to, t / duration);
                core.transform.position = p;
                trail.transform.position = p - (to - from).normalized * size * 1.3f;
                yield return null;
            }

            Destroy(trail.gameObject);
            Destroy(core.gameObject);
        }

        public void Flash(Vector3 position, Color color, float size, float duration = .28f) =>
            StartCoroutine(Pulse(Textures.Glow, position, color, size * .4f, size, duration, 0));

        public void Shockwave(Vector3 position, Color color, float size) =>
            StartCoroutine(Pulse(Textures.Ring, position, color, size * .2f, size, .42f, 0));

        public void Slash(Vector3 position, int facing, Color color, float size, float tilt)
        {
            var renderer = Textures.Spawn("Slash", Textures.Slash, transform, position, Vector2.one * size, color, Order);
            var scale = renderer.transform.localScale;
            renderer.transform.localScale = new Vector3(scale.x * facing, scale.y, 1);
            StartCoroutine(Sweep(renderer, facing, tilt));
        }

        public void Sparks(Vector3 position, Color color, int count, float force, float gravity = 9)
        {
            for (var i = 0; i < count; i++)
            {
                StartCoroutine(Spark(position, color, Random.insideUnitCircle * force, gravity));
            }
        }

        public void Text(Vector3 position, string text, Color color, float size = 1)
        {
            StartCoroutine(FloatingText(position, text, color, size));
        }

        private IEnumerator Pulse(Sprite sprite, Vector3 position, Color color, float from, float to, float duration, float spin)
        {
            var renderer = Textures.Spawn("Pulse", sprite, transform, position, Vector2.one, color, Order);
            var unit = renderer.transform.localScale;
            for (var t = 0f; t < 1; t += Time.deltaTime / duration)
            {
                renderer.transform.localScale = unit * Mathf.Lerp(from, to, 1 - (1 - t) * (1 - t));
                renderer.transform.Rotate(0, 0, spin * Time.deltaTime);
                renderer.color = new Color(color.r, color.g, color.b, color.a * (1 - t));
                yield return null;
            }

            Destroy(renderer.gameObject);
        }

        private IEnumerator Sweep(SpriteRenderer renderer, int facing, float tilt)
        {
            var color = renderer.color;
            for (var t = 0f; t < 1; t += Time.deltaTime / .24f)
            {
                renderer.transform.rotation = Quaternion.Euler(0, 0, facing * Mathf.Lerp(tilt + 55, tilt - 45, t));
                renderer.color = new Color(color.r, color.g, color.b, color.a * Mathf.Sin(Mathf.PI * Mathf.Sqrt(t)));
                yield return null;
            }

            Destroy(renderer.gameObject);
        }

        private IEnumerator Spark(Vector3 position, Color color, Vector2 velocity, float gravity)
        {
            var renderer = Textures.Spawn("Spark", Textures.Glow, transform, position, Vector2.one * Random.Range(.12f, .34f), color, Order);
            var life = Random.Range(.3f, .75f);
            for (var t = 0f; t < life; t += Time.deltaTime)
            {
                velocity.y -= gravity * Time.deltaTime;
                renderer.transform.position += (Vector3)velocity * Time.deltaTime;
                renderer.color = new Color(color.r, color.g, color.b, color.a * (1 - t / life));
                yield return null;
            }

            Destroy(renderer.gameObject);
        }

        private IEnumerator FloatingText(Vector3 position, string content, Color color, float size)
        {
            var root = new GameObject("FloatingText").transform;
            root.SetParent(transform, false);
            root.position = position;
            var shadow = Label(root, content, new Color(0, 0, 0, .85f), new Vector3(.045f, -.045f, 0), Order + 5);
            var label = Label(root, content, color, Vector3.zero, Order + 6);
            for (var t = 0f; t < 1; t += Time.deltaTime / 1.15f)
            {
                root.position = position + Vector3.up * (1.1f * (1 - (1 - t) * (1 - t)));
                root.localScale = Vector3.one * size * (t < .12f ? Mathf.Lerp(.4f, 1.25f, t / .12f) : Mathf.Lerp(1.25f, 1, (t - .12f) / .2f));
                var alpha = Mathf.Clamp01((1 - t) * 3);
                label.color = new Color(color.r, color.g, color.b, alpha);
                shadow.color = new Color(0, 0, 0, alpha * .85f);
                yield return null;
            }

            Destroy(root.gameObject);
        }

        private TextMesh Label(Transform parent, string content, Color color, Vector3 offset, int order)
        {
            var mesh = new GameObject("Label").AddComponent<TextMesh>();
            mesh.transform.SetParent(parent, false);
            mesh.transform.localPosition = offset;
            mesh.font = _font;
            mesh.text = content;
            mesh.fontSize = 90;
            mesh.fontStyle = FontStyle.Bold;
            mesh.characterSize = .075f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
            var meshRenderer = mesh.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = _font.material;
            meshRenderer.sortingOrder = order;
            return mesh;
        }
    }
}
