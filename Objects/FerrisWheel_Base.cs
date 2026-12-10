
using Animated_Park_Project.Core;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Animated_Park_Project.Objects
{
    /// <summary>The Ferris wheel's illuminated A-frame supports and loading platform.</summary>
    public sealed class FerrisWheel_Base : IDisposable
    {
        private const int PlatformLightCount = 7;
        private const float PlatformWidth = 200f;
        private const float LegSpread = 80f;
        private const float PlatformY = ParkLayout.GroundTop + 4f;
        private static readonly Color4 FrameColor = new(0.35f, 0.035f, 0.045f, 1f);
        private static readonly Color4 FrameHighlight = new(0.54f, 0.075f, 0.055f, 1f);
        private static readonly Color4 CabinRed = new(0.86f, 0.12f, 0.10f, 1f);
        private static readonly Color4 LightGold = new(1f, 0.77f, 0.16f, 1f);
        private static readonly Color4 LightCore = new(1f, 0.96f, 0.56f, 1f);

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
            geometry.AddRoundedRectangle(new Vector2(FerrisWheel.CenterX, PlatformY),
                PlatformWidth, 20f, 6f, FrameColor);
            geometry.AddRectangle(new Vector2(FerrisWheel.CenterX, PlatformY + 8f),
                PlatformWidth - 10f, 6f, FrameHighlight);

            float firstX = FerrisWheel.CenterX - PlatformWidth * 0.5f + 16f;
            float step = (PlatformWidth - 32f) / (PlatformLightCount - 1);

            for (int i = 0; i < PlatformLightCount; i++)
            {
                float x = firstX + i * step;
                geometry.AddCircle(new Vector2(x, PlatformY), 6f, FrameHighlight, 20);
                geometry.AddCircle(new Vector2(x, PlatformY), 4f, LightGold, 20);
                geometry.AddCircle(new Vector2(x, PlatformY + 1f), 2f, LightCore, 16);
            }

            return geometry.ToShapeData();
        }

        private static ShapeData CreateSupports()
        {
            var geometry = new FerrisWheelGeometry();

            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 start = new(FerrisWheel.CenterX + side * 12f, FerrisWheel.CenterY - 5f);
                Vector2 end = new(FerrisWheel.CenterX + side * LegSpread, PlatformY + 6f);
                geometry.AddSegment(start, end, 18f, FrameColor);
                geometry.AddSegment(start, end, 9f, CabinRed);

                for (int i = 1; i <= 7; i++)
                {
                    Vector2 point = Vector2.Lerp(start, end, i / 8f);
                    geometry.AddCircle(point, 6f, FrameHighlight, 20);
                    geometry.AddCircle(point, 4f, LightGold, 20);
                    geometry.AddCircle(point, 2f, LightCore, 16);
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
