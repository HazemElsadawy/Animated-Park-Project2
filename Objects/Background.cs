
using Animated_Park_Project.Core;
using OpenTK.Mathematics;

namespace Animated_Park_Project.Objects
{
    /// <summary>السماء (تدرج نهاري أو ليلي) والأرضية الخضراء.</summary>
    public sealed class Background : IDisposable
    {
        private readonly Mesh _day;
        private readonly Mesh _night;
        private bool _disposed;

        public Background()
        {
            _day = Create(
                new Color4(0.74f, 0.91f, 0.96f, 1f), new Color4(0.22f, 0.52f, 0.78f, 1f),
                new Color4(0.30f, 0.66f, 0.36f, 1f), new Color4(0.47f, 0.80f, 0.45f, 1f));

            _night = Create(
                new Color4(0.14f, 0.19f, 0.36f, 1f), new Color4(0.03f, 0.04f, 0.12f, 1f),
                new Color4(0.06f, 0.17f, 0.13f, 1f), new Color4(0.11f, 0.27f, 0.19f, 1f));
        }

        private static Mesh Create(Color4 horizon, Color4 zenith, Color4 grass, Color4 grassEdge)
        {
            var geometry = new FerrisWheelGeometry();
            float top = ParkLayout.GroundTop;

            geometry.AddGradientRectangle(new Vector2(0f, top),
                new Vector2(ParkWindow.WorldWidth, ParkWindow.WorldHeight), horizon, zenith);
            geometry.AddGradientRectangle(Vector2.Zero,
                new Vector2(ParkWindow.WorldWidth, top), grass, grass);
            geometry.AddGradientRectangle(new Vector2(0f, top - 10f),
                new Vector2(ParkWindow.WorldWidth, top), grassEdge, grassEdge);

            return new Mesh(geometry.ToShapeData());
        }

        public void Draw(ShaderProgram shader, bool isNight)
        {
            shader.SetMatrix4("uModel", Matrix4.Identity);
            (isNight ? _night : _day).Draw();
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
