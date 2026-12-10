
using Animated_Park_Project.Core;
using OpenTK.Mathematics;

namespace Animated_Park_Project.Objects
{
    /// <summary>غيوم تتحرك أفقياً (Translation) وتعود من اليسار بعد خروجها من اليمين.</summary>
    public sealed class Clouds : IDisposable
    {
        // أقصى نصف عرض للغيمة قبل ضربه في المقياس
        private const float HalfWidth = 62f;

        // x البداية، y، المقياس، السرعة (وحدة/ثانية)
        private static readonly (float X, float Y, float Scale, float Speed)[] Items =
        {
            (90f, 535f, 1.0f, 18f),
            (300f, 560f, 0.6f, 11f),
            (520f, 525f, 0.85f, 15f),
            (720f, 555f, 0.7f, 22f),
        };

        private readonly Mesh _day;
        private readonly Mesh _night;
        private float _time;
        private bool _disposed;

        public Clouds()
        {
            _day = Create(new Color4(0.97f, 0.98f, 1f, 1f));
            _night = Create(new Color4(0.24f, 0.28f, 0.44f, 1f));
        }

        private static Mesh Create(Color4 color)
        {
            var geometry = new FerrisWheelGeometry();
            geometry.AddCircle(new Vector2(-30f, 0f), 18f, color, 32);
            geometry.AddCircle(new Vector2(-4f, 8f), 27f, color, 32);
            geometry.AddCircle(new Vector2(27f, 3f), 21f, color, 32);
            geometry.AddRoundedRectangle(new Vector2(0f, -8f), 2f * HalfWidth, 22f, 11f, color);
            return new Mesh(geometry.ToShapeData());
        }

        public void Update(float deltaTime) => _time += deltaTime;

        public void Reset() => _time = 0f;

        public void Draw(ShaderProgram shader, bool isNight)
        {
            Mesh mesh = isNight ? _night : _day;

            foreach (var item in Items)
            {
                // الالتفاف يحدث والغيمة كلها خارج الشاشة، فلا تظهر قفزة
                float margin = HalfWidth * item.Scale;
                float span = ParkWindow.WorldWidth + 2f * margin;
                float x = (item.X + margin + item.Speed * _time) % span - margin;

                shader.SetMatrix4("uModel",
                    Matrix4.CreateScale(item.Scale, item.Scale, 1f) *
                    Matrix4.CreateTranslation(x, item.Y, 0f));
                mesh.Draw();
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _day.Dispose();
            _night.Dispose();
            _disposed = true;
        }
    }
}
