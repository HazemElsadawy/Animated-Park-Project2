using Animated_Park_Project.Core;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Animated_Park_Project.Objects
{
    /// <summary>The rotating rim, spokes, upright cabins, and center hub.</summary>
    public sealed class FerrisWheel_Rim : IDisposable
    {
        private const int SpokeCount = 8;
        private const int CabinCount = 8;
        private const float WheelSpeed = 0.32f;

        private static readonly Color4 FrameColor = new(0.42f, 0.055f, 0.085f, 1f);
        private static readonly Color4 CabinRed = new(0.70f, 0.10f, 0.14f, 1f);
        private static readonly Color4 GlassBlue = new(0.42f, 0.76f, 0.82f, 1f);
        private static readonly Color4 GlassShine = new(0.82f, 0.95f, 0.91f, 1f);
        private static readonly Color4 LightGold = new(0.95f, 0.78f, 0.20f, 1f);
        private static readonly Color4 LightCore = new(1f, 0.93f, 0.56f, 1f);

        private readonly Mesh _ring;
        private readonly Mesh _spokes;
        private readonly Mesh _cabin;
        private readonly Mesh _hub;
        private float _rotation;
        private bool _disposed;

        public FerrisWheel_Rim()
        {
            _ring = new Mesh(CreateRing());
            _spokes = new Mesh(CreateSpokes());
            _cabin = new Mesh(CreateCabin());
            _hub = new Mesh(CreateHub());
        }

        public void Update(float deltaTime)
        {
            _rotation = (_rotation + WheelSpeed * deltaTime) % MathHelper.TwoPi;
        }

        public void DrawFrame(ShaderProgram shader)
        {
            Matrix4 wheelModel = Matrix4.CreateRotationZ(_rotation)
                               * Matrix4.CreateTranslation(FerrisWheel.CenterX, FerrisWheel.CenterY, 0f);
            DrawMesh(shader, _ring, wheelModel);
            DrawMesh(shader, _spokes, wheelModel);
        }

        public void DrawCabinsAndHub(ShaderProgram shader)
        {
            // Counter-rotation keeps each cabin upright as it travels around the rim.
            for (int i = 0; i < CabinCount; i++)
            {
                float phase = MathHelper.PiOver2 + i * MathHelper.TwoPi / CabinCount + _rotation;
                Matrix4 cabinModel = Matrix4.CreateRotationZ(-phase)
                                   * Matrix4.CreateTranslation(0f, FerrisWheel.WheelRadius, 0f)
                                   * Matrix4.CreateRotationZ(phase)
                                   * Matrix4.CreateTranslation(FerrisWheel.CenterX, FerrisWheel.CenterY, 0f);
                DrawMesh(shader, _cabin, cabinModel);
            }

            DrawMesh(shader, _hub,
                Matrix4.CreateTranslation(FerrisWheel.CenterX, FerrisWheel.CenterY, 0f));
        }

        private static ShapeData CreateRing()
        {
            var geometry = new FerrisWheelGeometry();
            geometry.AddRing(Vector2.Zero, FerrisWheel.WheelRadius - 8f,
                FerrisWheel.WheelRadius, FrameColor, 96);
            return geometry.ToShapeData();
        }

        private static ShapeData CreateSpokes()
        {
            var geometry = new FerrisWheelGeometry();
            const float innerRadius = 44f;
            float outerRadius = FerrisWheel.WheelRadius - 11f;

            for (int i = 0; i < SpokeCount; i++)
            {
                float angle = i * MathHelper.TwoPi / SpokeCount;
                Vector2 direction = new(MathF.Cos(angle), MathF.Sin(angle));
                geometry.AddSegment(direction * innerRadius, direction * outerRadius, 8f, FrameColor);
            }

            return geometry.ToShapeData();
        }

        private static ShapeData CreateCabin()
        {
            var geometry = new FerrisWheelGeometry();
            geometry.AddRoundedRectangle(Vector2.Zero, 66f, 68f, 11f, FrameColor);
            geometry.AddRoundedRectangle(Vector2.Zero, 59f, 61f, 9f, CabinRed);
            geometry.AddRoundedRectangle(new Vector2(0f, 13f), 51f, 32f, 7f, FrameColor);
            geometry.AddRoundedRectangle(new Vector2(0f, 13f), 46f, 27f, 5f, GlassBlue);
            geometry.AddSegment(new Vector2(0f, 0f), new Vector2(0f, 25f), 3f, CabinRed);
            geometry.AddSegment(new Vector2(-18f, 23f), new Vector2(-6f, 9f), 2f, GlassShine);
            geometry.AddSegment(new Vector2(5f, 23f), new Vector2(17f, 9f), 2f, GlassShine);
            return geometry.ToShapeData();
        }

        private static ShapeData CreateHub()
        {
            var geometry = new FerrisWheelGeometry();
            geometry.AddCircle(Vector2.Zero, 48f, FrameColor, 48);
            geometry.AddCircle(Vector2.Zero, 36f, CabinRed, 48);
            geometry.AddCircle(Vector2.Zero, 21f, LightGold, 40);
            geometry.AddCircle(Vector2.Zero, 11f, LightCore, 32);
            return geometry.ToShapeData();
        }

        private static void DrawMesh(ShaderProgram shader, Mesh mesh, Matrix4 model)
        {
            shader.SetMatrix4("uModel", model);
            mesh.Draw();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _ring.Dispose();
            _spokes.Dispose();
            _cabin.Dispose();
            _hub.Dispose();
            _disposed = true;
        }
    }
}
