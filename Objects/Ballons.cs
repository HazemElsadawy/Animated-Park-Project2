

using Animated_Park_Project.Core;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Animated_Park_Project.Objects
{
    /// <summary>
    /// بالونات حرّة: لكل بالونة ارتفاع وانجراف وتمايل وطور ونبض خاص بها.
    /// تصعد في السماء، وعند خروجها من الأعلى تعود للظهور من الأسفل بقيم جديدة.
    /// لازم تتنشأ داخل OnLoad لأن Mesh يحتاج OpenGL context.
    /// </summary>
    public sealed class Balloons : IDisposable
    {
        private const int Segments = 32;
        private const float RadiusX = 20f;
        private const float RadiusY = 26f;
        private const float StringLength = 34f;

        private const float WrapMargin = 70f;                          // خارج الشاشة تماماً
        private const float SpawnY = -RadiusY * 2f;                    // أسفل المشهد
        private const float TopY = ParkWindow.WorldHeight + RadiusY * 2f;
        private const int Seed = 20260;                                // إعادة الضبط تعطي نفس البداية دائماً

        // مواضع البداية (تفريق أولي في السماء)
        private static readonly Vector2[] StartPositions =
        {
            new Vector2(62, 205),
            new Vector2(105, 248),
            new Vector2(147, 200),
            new Vector2(430, 430),
            new Vector2(580, 400),
        };

        private static readonly Color4[] Colors =
        {
            new Color4(0.90f, 0.10f, 0.10f, 1f),   // أحمر
            new Color4(0.10f, 0.40f, 0.95f, 1f),   // أزرق
            new Color4(0.95f, 0.80f, 0.10f, 1f),   // أصفر
            new Color4(0.15f, 0.70f, 0.30f, 1f),   // أخضر
            new Color4(0.65f, 0.30f, 0.85f, 1f),   // بنفسجي
        };

        private struct BalloonState
        {
            public float BaseX;      // محور التمايل الأفقي (ينجرف ببطء)
            public float Y;          // مركز البالونة
            public float Rise;       // سرعة الصعود (وحدة/ثانية)
            public float DriftX;     // انجراف أفقي بطيء
            public float SwayAmp;    // سعة التمايل
            public float SwayFreq;   // تردد التمايل
            public float Phase;      // إزاحة الطور
            public float PulseSpeed; // سرعة الانتفاخ/الانكماش
        }

        private readonly Mesh[] _balloons;
        private readonly Mesh _string;
        private readonly BalloonState[] _state = new BalloonState[StartPositions.Length];

        private Random _rng = new(Seed);
        private float _time;
        private bool _disposed;

        public Balloons()
        {
            _balloons = new Mesh[StartPositions.Length];
            for (int i = 0; i < _balloons.Length; i++)
                _balloons[i] = new Mesh(CreateBalloon(Colors[i]));

            // خط بطول 1 على محور x، يُمدد ويُدار ليتدلى تحت كل بالونة
            _string = new Mesh(Shapes.CreateLine(
                Vector2.Zero,
                Vector2.UnitX,
                new Color4(0.45f, 0.45f, 0.5f, 1f)));

            Initialize();
        }

        private float Range(float min, float max) => min + (float)_rng.NextDouble() * (max - min);

        private BalloonState NewState(float x, float y) => new()
        {
            BaseX = x,
            Y = y,
            Rise = Range(18f, 34f),
            DriftX = Range(-5f, 5f),
            SwayAmp = Range(10f, 22f),
            SwayFreq = Range(0.6f, 1.3f),
            Phase = Range(0f, MathHelper.TwoPi),
            PulseSpeed = Range(1.0f, 1.8f),
        };

        private void Initialize()
        {
            _rng = new Random(Seed);
            _time = 0f;
            for (int i = 0; i < _state.Length; i++)
                _state[i] = NewState(StartPositions[i].X, StartPositions[i].Y);
        }

        // البالونة مرسومة حوالين (0,0) عشان الـ Scaling والدوران يحصلوا حوالين مركزها
        private static ShapeData CreateBalloon(Color4 color)
        {
            var vertices = new List<float>();
            var indices = new List<uint>();

            AddVertex(vertices, 0f, 0f, new Color4(
                MathF.Min(1f, color.R + 0.3f),
                MathF.Min(1f, color.G + 0.3f),
                MathF.Min(1f, color.B + 0.3f), 1f));
            indices.Add(0);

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

        // deltaTime = الثواني من آخر إطار (مضروبة مسبقاً في السرعة، وصفر عند الإيقاف)
        public void Update(float deltaTime)
        {
            if (deltaTime <= 0f) return;

            _time += deltaTime;

            const float width = ParkWindow.WorldWidth;
            for (int i = 0; i < _state.Length; i++)
            {
                ref BalloonState b = ref _state[i];
                b.Y += b.Rise * deltaTime;
                b.BaseX += b.DriftX * deltaTime;

                // التفاف أفقي خارج الشاشة
                if (b.BaseX < -WrapMargin) b.BaseX += width + 2f * WrapMargin;
                else if (b.BaseX > width + WrapMargin) b.BaseX -= width + 2f * WrapMargin;

                // خرجت من أعلى السماء: تعود من الأسفل بقيم جديدة
                if (b.Y > TopY)
                    b = NewState(Range(40f, width - 40f), SpawnY);
            }
        }

        // لزرار R
        public void Reset() => Initialize();

        public void Draw(ShaderProgram shader)
        {
            for (int i = 0; i < _balloons.Length; i++)
            {
                BalloonState b = _state[i];

                float wave = MathF.Sin(_time * b.SwayFreq + b.Phase);
                float x = b.BaseX + b.SwayAmp * wave;
                float y = b.Y;

                // انتفاخ خفيف + ميلان صغير يتبع التمايل
                float s = 1f + 0.08f * MathF.Sin(_time * b.PulseSpeed + b.Phase);
                float tilt = -0.12f * MathF.Cos(_time * b.SwayFreq + b.Phase);

                // الخيط يتدلى من عقدة أسفل البالونة (بعد الدوران) ويتأخر قليلاً عن الميلان
                float h = RadiusY * s;
                Vector2 knot = new(x + h * MathF.Sin(tilt), y - h * MathF.Cos(tilt));
                float stringAngle = -MathHelper.PiOver2 - tilt * 1.5f;

                Matrix4 stringModel = Matrix4.CreateScale(StringLength, 1f, 1f)
                                    * Matrix4.CreateRotationZ(stringAngle)
                                    * Matrix4.CreateTranslation(knot.X, knot.Y, 0f);
                shader.SetMatrix4("uModel", stringModel);
                _string.Draw();

                Matrix4 model = Matrix4.CreateScale(s, s, 1f)
                              * Matrix4.CreateRotationZ(tilt)
                              * Matrix4.CreateTranslation(x, y, 0f);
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
