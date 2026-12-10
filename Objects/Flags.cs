

using Animated_Park_Project.Core;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Animated_Park_Project.Objects
{
    /// <summary>
    /// علم (Triangles) بيتمايل باستخدام Shearing مرتبط بالزمن.
    /// لازم يتنشأ داخل OnLoad لأن Mesh يحتاج OpenGL context.
    /// </summary>
    public sealed class Flag : IDisposable
    {
        // مكان أسفل العمود في العالم (800x600)، غيّره لو عايز تنقل العلم
        public Vector2 Origin = new Vector2(ParkLayout.FlagX, ParkLayout.GroundTop - 8f);

        private const float PoleHeight = 120f;
        private const float ClothWidth = 70f;
        private const float ClothHeight = 40f;

        private readonly Mesh _pole;
        private readonly Mesh _cloth;
        private float _time;
        private bool _disposed;

        public Flag()
        {
            var brown = new Color4(0.4f, 0.25f, 0.1f, 1f);
            var red = new Color4(0.9f, 0.1f, 0.1f, 1f);
            var lightRed = new Color4(1f, 0.3f, 0.2f, 1f);

            // العمود والقماشة مرسومين حوالين (0,0): العمود عند x = 0
            _pole = new Mesh(CreateRect(-2f, 0f, 2f, PoleHeight, brown, brown));
            _cloth = new Mesh(CreateRect(2f, PoleHeight - ClothHeight, 2f + ClothWidth, PoleHeight, red, lightRed));
        }

        // مستطيل = مثلثين (Triangles)، وأعلاه ممكن يكون بلون مختلف
        private static ShapeData CreateRect(float x0, float y0, float x1, float y1, Color4 bottom, Color4 top)
        {
            var vertices = new List<float>();
            AddVertex(vertices, x0, y0, bottom);
            AddVertex(vertices, x1, y0, bottom);
            AddVertex(vertices, x1, y1, top);
            AddVertex(vertices, x0, y1, top);

            return new ShapeData(vertices.ToArray(), new uint[] { 0, 1, 2, 0, 2, 3 }, PrimitiveType.Triangles);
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
            Matrix4 move = Matrix4.CreateTranslation(Origin.X, Origin.Y, 0f);

            // العمود ثابت، translation بس
            shader.SetMatrix4("uModel", move);
            _pole.Draw();

            // Shearing: x ثابت و y = y + k * x
            // الجنب اللي عند العمود (x = 0) ما بيتحركش، والطرف البعيد بيطلع وينزل
            float k = 0.3f * MathF.Sin(_time * 3f);
            Matrix4 shear = new Matrix4(
                1f, k, 0f, 0f,
                0f, 1f, 0f, 0f,
                0f, 0f, 1f, 0f,
                0f, 0f, 0f, 1f);

            // الترتيب: shear الأول وبعدين translation
            shader.SetMatrix4("uModel", shear * move);
            _cloth.Draw();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _pole.Dispose();
            _cloth.Dispose();
            _disposed = true;
        }
    }
}
