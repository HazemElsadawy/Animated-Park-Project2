using Animated_Park_Project.Core;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Animated_Park_Project.Objects
{
    /// <summary>The Ferris wheel's illuminated A-frame supports and loading platform.</summary>
    public sealed class FerrisWheel_Base : IDisposable
    {
        private const int PlatformLightCount = 12;
        private static readonly Color4 FrameColor = new(0.42f, 0.055f, 0.085f, 1f);
        private static readonly Color4 FrameHighlight = new(0.68f, 0.12f, 0.13f, 1f);
        private static readonly Color4 CabinRed = new(0.70f, 0.10f, 0.14f, 1f);
        private static readonly Color4 LightGold = new(0.95f, 0.78f, 0.20f, 1f);
        private static readonly Color4 LightCore = new(1f, 0.93f, 0.56f, 1f);

        private readonly Mesh _platform;
        private readonly Mesh _supports;
        private bool _disposed;

        public FerrisWheel_Base()
        {
            _platform = new Mesh(CreatePlatform());
            _supports = new Mesh(CreateSupports());
        }

        public void DrawPlatform(ShaderProgram shader) => DrawMesh(shader, _platform);

        public void DrawSupports(ShaderProgram shader) => DrawMesh(shader, _supports);

        private static ShapeData CreatePlatform()
        {
            var geometry = new FerrisWheelGeometry();
            const float platformY = 72f;
            const float platformWidth = 590f;
            const float lightStripY = 86f;
            geometry.AddRoundedRectangle(new Vector2(FerrisWheel.CenterX, platformY), platformWidth, 36f, 9f, FrameColor);
            geometry.AddRectangle(new Vector2(FerrisWheel.CenterX, lightStripY), platformWidth - 10f, 8f, FrameHighlight);

            for (int i = 0; i < PlatformLightCount; i++)
            {
                float x = FerrisWheel.CenterX - (platformWidth - 36f) * 0.5f
                        + i * ((platformWidth - 36f) / (PlatformLightCount - 1));
                geometry.AddCircle(new Vector2(x, lightStripY), 7f, FrameColor, 20);
                geometry.AddCircle(new Vector2(x, lightStripY + 1f), 4.5f, LightGold, 20);
                geometry.AddCircle(new Vector2(x, lightStripY + 1.5f), 2.5f, LightCore, 16);
            }

            return geometry.ToShapeData();
        }

        private static ShapeData CreateSupports()
        {
            var geometry = new FerrisWheelGeometry();
            const float platformY = 90f;

            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 start = new(FerrisWheel.CenterX + side * 11f, FerrisWheel.CenterY - 4f);
                Vector2 end = new(FerrisWheel.CenterX + side * 195f, platformY);
                geometry.AddSegment(start, end, 22f, FrameColor);
                geometry.AddSegment(start, end, 11f, CabinRed);

                for (int i = 1; i <= 7; i++)
                {
                    Vector2 point = Vector2.Lerp(start, end, i / 8f);
                    geometry.AddCircle(point, 7f, FrameHighlight, 20);
                    geometry.AddCircle(point, 4.5f, LightGold, 20);
                    geometry.AddCircle(point, 2.5f, LightCore, 16);
                }
            }

            return geometry.ToShapeData();
        }

        private static void DrawMesh(ShaderProgram shader, Mesh mesh)
        {
            shader.SetMatrix4("uModel", Matrix4.Identity);
            mesh.Draw();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _platform.Dispose();
            _supports.Dispose();
            _disposed = true;
        }
    }
}
