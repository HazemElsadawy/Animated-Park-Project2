
using Animated_Park_Project.Core;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Animated_Park_Project.Objects
{
    /// <summary>
    /// ثلاث بالونات (Triangle Fan) تنتفخ وتنكمش باستخدام Scaling.
    /// لازم تتنشأ داخل OnLoad لأن Mesh يحتاج OpenGL context.
    /// </summary>
    public sealed class Balloons : IDisposable
    {
        private const int Segments = 32;
        private const float RadiusX = 20f;
        private const float RadiusY = 26f;

        // كل الخيوط مربوطة في نقطة واحدة على الأرض
        private static readonly Vector2 Anchor =
            new Vector2(ParkLayout.BalloonAnchorX, ParkLayout.GroundTop - 4f);

        // مكان كل بالونة، ولكل واحدة طور وسرعة مختلفين عشان ما يتحركوش مع بعض
        private readonly Vector2[] _centers =
        {
            new Vector2(62, 205),
            new Vector2(105, 248),
            new Vector2(147, 200),
        };
        private readonly float[] _phases = { 0f, 1.3f, 2.1f };
        private readonly float[] _speeds = { 1.5f, 1.2f, 1.8f };
        private readonly Color4[] _colors =
        {
            new Color4(0.9f, 0.1f, 0.1f, 1f),    // أحمر
            new Color4(0.1f, 0.4f, 0.95f, 1f),   // أزرق
            new Color4(0.95f, 0.8f, 0.1f, 1f),   // أصفر
        };

        private readonly Mesh[] _balloons;
        private readonly Mesh _string;
        private float _time;
        private bool _disposed;

        public Balloons()
        {
            _balloons = new Mesh[_centers.Length];
            for (int i = 0; i < _balloons.Length; i++)
                _balloons[i] = new Mesh(CreateBalloon(_colors[i]));

            // خط بطول 1 على محور x، يُمدد ويُدار ليصل كل بالونة بنقطة الربط
            _string = new Mesh(Shapes.CreateLine(
                Vector2.Zero,
                Vector2.UnitX,
                new Color4(0.45f, 0.45f, 0.5f, 1f)));
        }

        // البالونة مرسومة حوالين (0,0) عشان الـ Scaling يحصل حوالين مركزها
        private static ShapeData CreateBalloon(Color4 color)
        {
            var vertices = new List<float>();
            var indices = new List<uint>();

            // مركز الـ Fan بلون أفتح شوية
            AddVertex(vertices, 0f, 0f, new Color4(
                MathF.Min(1f, color.R + 0.3f),
                MathF.Min(1f, color.G + 0.3f),
                MathF.Min(1f, color.B + 0.3f), 1f));
            indices.Add(0);

            // نقط المحيط، ونقطة زيادة في الآخر عشان الشكل يقفل
            for (int i = 0; i <= Segments; i++)
            {
                float angle = MathHelper.TwoPi * i / Segments;
                AddVertex(vertices, RadiusX * MathF.Cos(angle), RadiusY * MathF.Sin(angle), color);
                indices.Add((uint)(i + 1));
            }

            return new ShapeData(vertices.ToArray(), indices.ToArray(), PrimitiveType.TriangleFan);
        }

        private static void AddVertex(List<float> list, float x, float y, Color4 color)
        {
            list.Add(x);
            list.Add(y);
            list.Add(0f);
            list.Add(color.R);
            list.Add(color.G);
            list.Add(color.B);
        }

        // deltaTime = الثواني من آخر إطار
        public void Update(float deltaTime)
        {
            _time += deltaTime;
        }

        // لزرار R
        public void Reset()
        {
            _time = 0f;
        }

        public void Draw(ShaderProgram shader)
        {
            for (int i = 0; i < _balloons.Length; i++)
            {
                // Scaling: s بين 0.8 و 1.2
                float s = 1f + 0.2f * MathF.Sin(_time * _speeds[i] + _phases[i]);

                // حركة خفيفة لفوق وتحت
                float bob = 8f * MathF.Sin(_time + _phases[i]);

                // الترتيب: scale الأول وبعدين translation
                Matrix4 model = Matrix4.CreateScale(s, s, 1f)
                              * Matrix4.CreateTranslation(_centers[i].X, _centers[i].Y + bob, 0f);

                // الخيط أولاً: من أسفل البالونة الحالي إلى نقطة الربط
                Vector2 knot = new Vector2(_centers[i].X, _centers[i].Y + bob - RadiusY * s);
                Vector2 toAnchor = Anchor - knot;
                Matrix4 stringModel = Matrix4.CreateScale(toAnchor.Length, 1f, 1f)
                                    * Matrix4.CreateRotationZ(MathF.Atan2(toAnchor.Y, toAnchor.X))
                                    * Matrix4.CreateTranslation(knot.X, knot.Y, 0f);

                shader.SetMatrix4("uModel", stringModel);
                _string.Draw();

                shader.SetMatrix4("uModel", model);
                _balloons[i].Draw();
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            foreach (Mesh balloon in _balloons)
                balloon.Dispose();
            _string.Dispose();
            _disposed = true;
        }
    }
}
