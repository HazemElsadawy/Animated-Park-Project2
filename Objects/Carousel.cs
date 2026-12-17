

using Animated_Park_Project.Core;
using OpenTK.Mathematics;

namespace Animated_Park_Project.Objects
{
    /// <summary>
    /// كاروسيل: الخيول تدور في مسار بيضاوي مع حركة رأسية،
    /// والخلفية منها تُرسم أصغر وخلف العمود لإعطاء إحساس بالعمق.
    /// </summary>
    public sealed class Carousel : IDisposable
    {
        private const int HorseCount = 4;
        private const float OrbitX = 62f;
        private const float OrbitY = 12f;
        private const float HorseY = 160f;
        private const float RoofBottom = 240f;
        private const float AngularSpeed = 0.8f;
        private const float ExtraOffsetX = 50f;

        private static readonly Color4 Coral = new(0.93f, 0.36f, 0.40f, 1f);
        private static readonly Color4 Cream = new(1f, 0.93f, 0.80f, 1f);
        private static readonly Color4 Gold = new(1f, 0.76f, 0.22f, 1f);
        private static readonly Color4 Blue = new(0.24f, 0.52f, 0.80f, 1f);
        private static readonly Color4 Brown = new(0.62f, 0.40f, 0.24f, 1f);
        private static readonly Color4 Mane = new(0.32f, 0.18f, 0.10f, 1f);
        private static readonly Color4 Metal = new(0.24f, 0.24f, 0.34f, 1f);

        private readonly Mesh _body;
        private readonly Mesh _roof;
        private readonly Mesh _pole;
        private readonly Mesh[] _horses;
        private float _time;
        private bool _disposed;

        public Carousel()
        {
            _body = new Mesh(CreateBody());
            _roof = new Mesh(CreateRoof());
            _pole = new Mesh(CreatePole());
            _horses = new[] { new Mesh(CreateHorse(Brown)), new Mesh(CreateHorse(Cream)) };
        }

        // المنصة والعمود الأوسط، بإحداثيات محلية: x = 0 هو محور الدوران
        private static ShapeData CreateBody()
        {
            var geometry = new FerrisWheelGeometry();
            float ground = ParkLayout.GroundTop;

            geometry.AddRoundedRectangle(new Vector2(0f, ground), 184f, 16f, 6f, Gold);
            geometry.AddRoundedRectangle(new Vector2(0f, ground + 13f), 170f, 12f, 5f, Coral);
            geometry.AddRectangle(new Vector2(0f, (ground + 18f + RoofBottom) * 0.5f),
                30f, RoofBottom - ground - 18f, Coral);
            geometry.AddRectangle(new Vector2(0f, (ground + 18f + RoofBottom) * 0.5f),
                8f, RoofBottom - ground - 18f, Cream);
            return geometry.ToShapeData();
        }

        private static ShapeData CreateRoof()
        {
            var geometry = new FerrisWheelGeometry();
            const int stripes = 6;
            Vector2 apex = new(0f, 316f);

            for (int i = 0; i < stripes; i++)
            {
                float x0 = -90f + i * 180f / stripes;
                float x1 = -90f + (i + 1) * 180f / stripes;
                geometry.AddTriangle(new Vector2(x0, 258f), new Vector2(x1, 258f), apex,
                    i % 2 == 0 ? Coral : Cream);
            }

            geometry.AddRectangle(new Vector2(0f, RoofBottom + 9f), 184f, 18f, Blue);
            for (int i = 0; i < 9; i++)
                geometry.AddCircle(new Vector2(-80f + i * 20f, RoofBottom + 9f), 4f, Gold, 16);

            geometry.AddSegment(apex, new Vector2(0f, 330f), 3f, Metal);
            geometry.AddCircle(new Vector2(0f, 332f), 5f, Gold, 20);
            return geometry.ToShapeData();
        }

        // قضيب بطول 1، يتمدد بالـ Scaling حتى يصل من السقف إلى الحصان
        private static ShapeData CreatePole()
        {
            var geometry = new FerrisWheelGeometry();
            geometry.AddRectangle(new Vector2(0f, 0.5f), 3f, 1f, Metal);
            return geometry.ToShapeData();
        }

        // الحصان مرسوم حوالين (0,0) ووجهه ناحية اليمين
        private static ShapeData CreateHorse(Color4 coat)
        {
            var geometry = new FerrisWheelGeometry();

            geometry.AddSegment(new Vector2(-11f, -4f), new Vector2(-15f, -18f), 4f, coat);
            geometry.AddSegment(new Vector2(-6f, -5f), new Vector2(-6f, -19f), 4f, coat);
            geometry.AddSegment(new Vector2(7f, -5f), new Vector2(11f, -18f), 4f, coat);
            geometry.AddSegment(new Vector2(12f, -3f), new Vector2(19f, -12f), 4f, coat);
            geometry.AddSegment(new Vector2(-15f, 3f), new Vector2(-23f, -8f), 5f, Mane);
            geometry.AddRoundedRectangle(Vector2.Zero, 34f, 16f, 8f, coat);
            geometry.AddSegment(new Vector2(11f, 2f), new Vector2(18f, 15f), 9f, coat);
            geometry.AddSegment(new Vector2(8f, 6f), new Vector2(14f, 17f), 3f, Mane);
            geometry.AddSegment(new Vector2(16f, 16f), new Vector2(26f, 11f), 8f, coat);
            geometry.AddTriangle(new Vector2(15f, 19f), new Vector2(20f, 19f), new Vector2(17f, 25f), coat);
            geometry.AddRoundedRectangle(new Vector2(-1f, 5f), 14f, 8f, 3f, Blue);
            return geometry.ToShapeData();
        }

        public void Update(float deltaTime) => _time += deltaTime;

        public void Reset() => _time = 0f;

        public void Draw(ShaderProgram shader)
        {
            float carouselPosition = ParkLayout.CarouselX;

            Matrix4 place = Matrix4.CreateTranslation(
                carouselPosition, 0f, 0f);

            DrawHorses(shader, back: true);

            shader.SetMatrix4("uModel", place);
            _body.Draw();

            DrawHorses(shader, back: false);

            shader.SetMatrix4("uModel", place);
            _roof.Draw();
        }

        private void DrawHorses(ShaderProgram shader, bool back)
        {
            for (int i = 0; i < HorseCount; i++)
            {
                float angle = _time * AngularSpeed + i * MathHelper.TwoPi / HorseCount;
                float depth = MathF.Sin(angle); // موجب = في الخلف
                if ((depth > 0f) != back) continue;

                float x = ParkLayout.CarouselX + OrbitX * MathF.Cos(angle);
                float y = HorseY + OrbitY * depth + 8f * MathF.Sin(_time * 3f + i * MathHelper.Pi);
                float scale = 1f - 0.15f * depth;

                // اتجاه الحصان مع اتجاه الحركة الأفقية
                float facing = depth > 0f ? -1f : 1f;

                shader.SetMatrix4("uModel",
                    Matrix4.CreateScale(1f, RoofBottom - y, 1f) *
                    Matrix4.CreateTranslation(x, y, 0f));
                _pole.Draw();

                shader.SetMatrix4("uModel",
                    Matrix4.CreateScale(scale * facing, scale, 1f) *
                    Matrix4.CreateTranslation(x, y, 0f));
                _horses[i % _horses.Length].Draw();
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _body.Dispose();
            _roof.Dispose();
            _pole.Dispose();
            foreach (Mesh horse in _horses)
                horse.Dispose();
            _disposed = true;
        }
    }
}

