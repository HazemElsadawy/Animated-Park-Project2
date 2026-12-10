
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
        private const float CabinScale = 0.85f;
        private const float DefaultWheelSpeed = 0.38f;
        private float _wheelSpeed = DefaultWheelSpeed;

        private static readonly Color4 FrameColor = new(0.35f, 0.035f, 0.045f, 1f);
        private static readonly Color4 CabinRed = new(0.86f, 0.12f, 0.10f, 1f);
        private static readonly Color4 GlassBlue = new(0.34f, 0.73f, 0.84f, 1f);
        private static readonly Color4 GlassShine = new(0.78f, 0.94f, 0.96f, 1f);
        private static readonly Color4 LightGold = new(1f, 0.77f, 0.16f, 1f);
        private static readonly Color4 LightCore = new(1f, 0.96f, 0.56f, 1f);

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
            _rotation = (_rotation + _wheelSpeed * deltaTime) % MathHelper.TwoPi;
        }
        public void IncreaseSpeed()
        {
            _wheelSpeed += 0.1f;
        }

        public void DecreaseSpeed()
        {
            _wheelSpeed = MathF.Max(0.1f, _wheelSpeed - 0.1f);
        }

        public void ResetSpeed()
        {
            _wheelSpeed = DefaultWheelSpeed;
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
                Matrix4 cabinModel = Matrix4.CreateScale(CabinScale, CabinScale, 1f)
                                   * Matrix4.CreateRotationZ(-phase)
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
            const float innerRadius = 38f;
            float outerRadius = FerrisWheel.WheelRadius - 10f;

            for (int i = 0; i < SpokeCount; i++)
            {
                float angle = i * MathHelper.TwoPi / SpokeCount;
                Vector2 direction = new(MathF.Cos(angle), MathF.Sin(angle));
                geometry.AddSegment(direction * innerRadius, direction * outerRadius, 7f, FrameColor);
            }

            return geometry.ToShapeData();
        }

        private static ShapeData CreateCabin()
        {
            var geometry = new FerrisWheelGeometry();
            geometry.AddRoundedRectangle(Vector2.Zero, 58f, 60f, 11f, FrameColor);
            geometry.AddRoundedRectangle(Vector2.Zero, 52f, 54f, 8f, CabinRed);
            geometry.AddRoundedRectangle(new Vector2(0f, 12f), 44f, 30f, 6f, FrameColor);
            geometry.AddRoundedRectangle(new Vector2(0f, 12f), 40f, 26f, 4f, GlassBlue);
            geometry.AddSegment(new Vector2(0f, 0f), new Vector2(0f, 26f), 3f, CabinRed);
            geometry.AddSegment(new Vector2(-17f, 22f), new Vector2(-5f, 8f), 2f, GlassShine);
            geometry.AddSegment(new Vector2(4f, 22f), new Vector2(16f, 8f), 2f, GlassShine);
            return geometry.ToShapeData();
        }

        private static ShapeData CreateHub()
        {
            var geometry = new FerrisWheelGeometry();
            geometry.AddCircle(Vector2.Zero, 40f, FrameColor, 48);
            geometry.AddCircle(Vector2.Zero, 29f, CabinRed, 48);
            geometry.AddCircle(Vector2.Zero, 17f, LightGold, 40);
            geometry.AddCircle(Vector2.Zero, 9f, LightCore, 32);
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
