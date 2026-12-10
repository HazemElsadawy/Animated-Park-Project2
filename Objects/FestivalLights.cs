

using Animated_Park_Project.Core;
using OpenTK.Mathematics;

namespace Animated_Park_Project.Objects
{
    public sealed class FestivalLights : IDisposable
    {
        private const int BulbCount = 24;
        // مأخوذة من العجلة مباشرة حتى تبقى متطابقة معها لو تغيّر موضعها
        private const float CenterX = FerrisWheel.CenterX;
        private const float CenterY = FerrisWheel.CenterY;
        private const float LightRadius = FerrisWheel.WheelRadius - 4f;

        private readonly Mesh[] _bulbs;
        private float _time;
        private bool _disposed;

        private static readonly Color4[] Colors =
        {
            new Color4(1f, 0.1f, 0.1f, 1f),  // Red
            new Color4(0.1f, 0.4f, 1f, 1f),  // Blue
            new Color4(0.1f, 1f, 0.25f, 1f), // Green
            new Color4(1f, 0.8f, 0.1f, 1f)   // Yellow
        };

        public FestivalLights()
        {
            _bulbs = new Mesh[Colors.Length];

            for (int i = 0; i < Colors.Length; i++)
            {
                var geometry = new FerrisWheelGeometry();

                geometry.AddCircle(
                    Vector2.Zero,
                    6f,
                    Colors[i],
                    24
                );

                _bulbs[i] = new Mesh(geometry.ToShapeData());
            }
        }

        public void Update(float deltaTime)
        {
            _time += deltaTime;
        }

        public void Draw(ShaderProgram shader)
        {
            for (int i = 0; i < BulbCount; i++)
            {
                float angle = MathHelper.TwoPi * i / BulbCount;

                float x = CenterX + LightRadius * MathF.Cos(angle);
                float y = CenterY + LightRadius * MathF.Sin(angle);

                // كل لمبة تومض في توقيت مختلف
                float pulse = 0.65f + 0.55f *
                    (0.5f + 0.5f * MathF.Sin(_time * 4f + i * 0.8f));

                Matrix4 model =
                    Matrix4.CreateScale(pulse, pulse, 1f) *
                    Matrix4.CreateTranslation(x, y, 0f);

                shader.SetMatrix4("uModel", model);

                _bulbs[i % Colors.Length].Draw();
            }
        }

        public void Dispose()
        {
            if (_disposed) return;

            foreach (Mesh bulb in _bulbs)
                bulb.Dispose();

            _disposed = true;
        }
    }
}
