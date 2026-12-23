using UnityEngine;

namespace Middlearth.Presentation
{
    /// <summary>Everything that can bend. Angles in degrees; positive leg and lean angles go towards the opponent.</summary>
    public struct Pose
    {
        public float Lean;
        public float Arm;
        public float LegLeft;
        public float LegRight;
        public float LiftLeft;
        public float LiftRight;
        public float Crouch;
        public float Breath;

        public static Pose Lerp(Pose a, Pose b, float t) => new Pose
        {
            Lean = Mathf.LerpUnclamped(a.Lean, b.Lean, t),
            Arm = Mathf.LerpUnclamped(a.Arm, b.Arm, t),
            LegLeft = Mathf.LerpUnclamped(a.LegLeft, b.LegLeft, t),
            LegRight = Mathf.LerpUnclamped(a.LegRight, b.LegRight, t),
            LiftLeft = Mathf.LerpUnclamped(a.LiftLeft, b.LiftLeft, t),
            LiftRight = Mathf.LerpUnclamped(a.LiftRight, b.LiftRight, t),
            Crouch = Mathf.LerpUnclamped(a.Crouch, b.Crouch, t),
            Breath = Mathf.LerpUnclamped(a.Breath, b.Breath, t)
        };
    }

    /// <summary>
    /// A single painting on a grid that bends like a 2D skeleton. Each vertex stores how much it belongs
    /// to each leg, to the torso and to the weapon arm, and a <see cref="Pose"/> moves those parts.
    /// </summary>
    public sealed class PuppetMesh
    {
        public const float CanvasWidth = 1024;
        public const float CanvasHeight = 1536;
        private const int Columns = 24;
        private const int Rows = 36;

        private readonly FighterRig _rig;
        private readonly float _unit;
        private readonly Vector2[] _rest;
        private readonly Vector3[] _vertices;
        private readonly float[] _arm;
        private readonly float[] _left;
        private readonly float[] _torso;
        private readonly float[] _cloth;
        private readonly float _hip;

        public PuppetMesh(FighterRig rig, float height)
        {
            _rig = rig;
            _unit = height / CanvasHeight;
            _hip = rig.GroundY - rig.HipY;

            var count = (Columns + 1) * (Rows + 1);
            _rest = new Vector2[count];
            _vertices = new Vector3[count];
            _arm = new float[count];
            _left = new float[count];
            _torso = new float[count];
            _cloth = new float[count];
            var uv = new Vector2[count];

            for (int row = 0, i = 0; row <= Rows; row++)
            {
                for (var column = 0; column <= Columns; column++, i++)
                {
                    uv[i] = new Vector2((float)column / Columns, 1f - (float)row / Rows);
                    var pixel = new Vector2(uv[i].x * CanvasWidth, (1 - uv[i].y) * CanvasHeight);
                    var p = ToPuppet(pixel);
                    _rest[i] = p;
                    _arm[i] = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, rig.ArmSoftness, DistanceToWeapon(pixel)));
                    _left[i] = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(rig.LegSplitX - 45, rig.LegSplitX + 45, pixel.x));
                    _torso[i] = Mathf.Max(_arm[i], Mathf.SmoothStep(0, 1, Mathf.InverseLerp(_hip - 60, _hip + 240, p.y)));
                    var low = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(_hip + 100, 0, p.y));
                    var rim = Mathf.Clamp01(Mathf.Abs(pixel.x - rig.LegSplitX) / 300);
                    _cloth[i] = low * rim * (1 - _arm[i]) * (rig.Robe ? 1f : .25f);
                }
            }

            var triangles = new int[Columns * Rows * 6];
            for (int row = 0, t = 0; row < Rows; row++)
            {
                for (var column = 0; column < Columns; column++)
                {
                    var a = row * (Columns + 1) + column;
                    var b = a + Columns + 1;
                    triangles[t++] = a;
                    triangles[t++] = a + 1;
                    triangles[t++] = b;
                    triangles[t++] = a + 1;
                    triangles[t++] = b + 1;
                    triangles[t++] = b;
                }
            }

            Mesh = new Mesh { name = rig.Sprite };
            Mesh.MarkDynamic();
            Apply(default, 1, 0);
            Mesh.uv = uv;
            Mesh.triangles = triangles;
            Mesh.bounds = new Bounds(new Vector3(0, height / 2, 0), new Vector3(height * 3, height * 3, 1));
        }

        public Mesh Mesh { get; }

        /// <summary>Bends the drawing. <paramref name="facing"/> is 1 when the opponent is on the right.</summary>
        public void Apply(Pose pose, int facing, float time)
        {
            for (var i = 0; i < _rest.Length; i++)
            {
                _vertices[i] = ToLocal(Bend(_rest[i], _arm[i], _left[i], _torso[i], _cloth[i], pose, time), facing);
            }

            Mesh.vertices = _vertices;
        }

        /// <summary>Local position of the weapon tip in the given pose, where shots and spells are born.</summary>
        public Vector3 WeaponTip(Pose pose, int facing) => ToLocal(Bend(ToPuppet(_rig.WeaponTip), 1, 0, 1, 0, pose, 0), facing);

        private Vector2 Bend(Vector2 p, float arm, float left, float torso, float cloth, Pose pose, float time)
        {
            var side = _rig.WeaponSide;
            if (arm > 0)
            {
                p = Rotate(p, ToPuppet(_rig.ArmPivot), pose.Arm * arm * side);
            }

            if (p.y < _hip)
            {
                var drop = _hip - p.y;
                var free = 1 - arm;
                var stride = Mathf.Lerp(pose.LegRight, pose.LegLeft, left);
                var lift = Mathf.Lerp(pose.LiftRight, pose.LiftLeft, left);
                p.x += side * Mathf.Tan(stride * Mathf.Deg2Rad) * drop * free;
                p.y += lift * Mathf.SmoothStep(0, 1, drop / _hip) * free;
            }

            p.y -= pose.Crouch * Mathf.Clamp01(p.y / _hip);
            p = Rotate(p, new Vector2(_rig.LegSplitX - CanvasWidth / 2, _hip - pose.Crouch), -pose.Lean * torso * side);
            p.y += pose.Breath * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(_hip, _hip + 480, p.y));
            p.x += Mathf.Sin(time * 1.7f + p.y * .007f) * 9 * cloth;
            return p;
        }

        private Vector3 ToLocal(Vector2 p, int facing) => new Vector3(p.x * _unit * facing * _rig.WeaponSide, p.y * _unit, 0);

        private Vector2 ToPuppet(Vector2 pixel) => new Vector2(pixel.x - CanvasWidth / 2, _rig.GroundY - pixel.y);

        /// <summary>Pixels to the surface of the weapon; negative inside it.</summary>
        private float DistanceToWeapon(Vector2 pixel)
        {
            var best = float.MaxValue;
            for (var i = 1; i < _rig.WeaponLine.Length; i++)
            {
                var from = _rig.WeaponLine[i - 1];
                var to = _rig.WeaponLine[i];
                Vector2 a = from;
                var ab = (Vector2)to - a;
                var t = Mathf.Clamp01(Vector2.Dot(pixel - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(pixel, a + ab * t) - Mathf.Lerp(from.z, to.z, t));
            }

            return best;
        }

        private static Vector2 Rotate(Vector2 p, Vector2 pivot, float degrees)
        {
            var r = degrees * Mathf.Deg2Rad;
            var d = p - pivot;
            var cos = Mathf.Cos(r);
            var sin = Mathf.Sin(r);
            return pivot + new Vector2(d.x * cos - d.y * sin, d.x * sin + d.y * cos);
        }
    }
}
