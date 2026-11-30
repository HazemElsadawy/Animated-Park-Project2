using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Animated_Park_Project.Objects
{
    /// <summary>
    /// بيانات شكل في ذاكرة المعالج. كل رأس = x, y, z, r, g, b
    /// </summary>
    public sealed class ShapeData
    {
        public float[] Vertices { get; }
        public uint[] Indices { get; }
        public PrimitiveType DrawMode { get; }

        public ShapeData(float[] vertices, uint[] indices, PrimitiveType drawMode)
        {
            Vertices = vertices;
            Indices = indices;
            DrawMode = drawMode;
        }
    }

    public static class Shapes
    {
        public const int FloatsPerVertex = 6;

        public static ShapeData CreateLine(
            Vector2 start,
            Vector2 end,
            Color4 startColor,
            Color4? endColor = null)
        {
            var vertices = new List<float>(2 * FloatsPerVertex);
            AddVertex(vertices, start, startColor);
            AddVertex(vertices, end, endColor ?? startColor);

            return new ShapeData(vertices.ToArray(), new uint[] { 0, 1 }, PrimitiveType.Lines);
        }

        // مثلث بلون مستقل لكل رأس (مناسب لاختبار تدرج الألوان)
        public static ShapeData CreateTriangle(
            Vector2 a, Vector2 b, Vector2 c,
            Color4 colorA, Color4 colorB, Color4 colorC)
        {
            var vertices = new List<float>(3 * FloatsPerVertex);
            AddVertex(vertices, a, colorA);
            AddVertex(vertices, b, colorB);
            AddVertex(vertices, c, colorC);

            return new ShapeData(vertices.ToArray(), new uint[] { 0, 1, 2 }, PrimitiveType.Triangles);
        }

        public static ShapeData CreateCircle(
            Vector2 center,
            float radius,
            Color4 centerColor,
            Color4? edgeColor = null,
            int segments = 48)
        {
            return CreateEllipse(center, radius, radius, centerColor, edgeColor, segments);
        }

        public static ShapeData CreateEllipse(
            Vector2 center,
            float radiusX,
            float radiusY,
            Color4 centerColor,
            Color4? edgeColor = null,
            int segments = 48)
        {
            if (segments < 3)
                throw new ArgumentOutOfRangeException(nameof(segments), "عدد المقاطع يجب أن يكون 3 على الأقل.");
            if (radiusX <= 0)
                throw new ArgumentOutOfRangeException(nameof(radiusX), "نصف القطر يجب أن يكون موجباً.");
            if (radiusY <= 0)
                throw new ArgumentOutOfRangeException(nameof(radiusY), "نصف القطر يجب أن يكون موجباً.");

            Color4 outerColor = edgeColor ?? centerColor;

            var vertices = new List<float>((segments + 1) * FloatsPerVertex);
            var indices = new List<uint>(segments * 3);

            // الرأس 0 هو المركز
            AddVertex(vertices, center, centerColor);

            float angleStep = MathHelper.TwoPi / segments;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * angleStep;
                var point = new Vector2(
                    center.X + MathF.Cos(angle) * radiusX,
                    center.Y + MathF.Sin(angle) * radiusY);

                AddVertex(vertices, point, outerColor);
            }

            // مثلث لكل مقطع: المركز + نقطتان متتاليتان على المحيط
            for (int i = 1; i <= segments; i++)
            {
                indices.Add(0);
                indices.Add((uint)i);
                indices.Add(i == segments ? 1u : (uint)(i + 1));
            }

            return new ShapeData(vertices.ToArray(), indices.ToArray(), PrimitiveType.Triangles);
        }

        private static void AddVertex(List<float> list, Vector2 position, Color4 color)
        {
            list.Add(position.X);
            list.Add(position.Y);
            list.Add(0.0f);
            list.Add(color.R);
            list.Add(color.G);
            list.Add(color.B);
        }
    }
}
