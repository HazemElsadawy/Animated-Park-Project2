
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Animated_Park_Project.Objects
{
    /// <summary>Builds colored triangle meshes used by the Ferris wheel components.</summary>
    internal sealed class FerrisWheelGeometry
    {
        private readonly List<float> _vertices = new();
        private readonly List<uint> _indices = new();

        public void AddRectangle(Vector2 center, float width, float height, Color4 color)
        {
            float halfWidth = width * 0.5f;
            float halfHeight = height * 0.5f;
            AddQuad(
                new Vector2(center.X - halfWidth, center.Y - halfHeight),
                new Vector2(center.X + halfWidth, center.Y - halfHeight),
                new Vector2(center.X + halfWidth, center.Y + halfHeight),
                new Vector2(center.X - halfWidth, center.Y + halfHeight), color);
        }

        public void AddRoundedRectangle(Vector2 center, float width, float height, float radius, Color4 color)
        {
            radius = Math.Clamp(radius, 0f, MathF.Min(width, height) * 0.5f);
            var perimeter = new List<Vector2>(20);
            AddCorner(perimeter, center.X + width * 0.5f - radius, center.Y + height * 0.5f - radius, radius, 0f);
            AddCorner(perimeter, center.X - width * 0.5f + radius, center.Y + height * 0.5f - radius, radius, 90f);
            AddCorner(perimeter, center.X - width * 0.5f + radius, center.Y - height * 0.5f + radius, radius, 180f);
            AddCorner(perimeter, center.X + width * 0.5f - radius, center.Y - height * 0.5f + radius, radius, 270f);
            AddFan(center, perimeter, color);
        }

        public void AddCircle(Vector2 center, float radius, Color4 color, int segments)
        {
            var perimeter = new List<Vector2>(segments);
            for (int i = 0; i < segments; i++)
            {
                float angle = i * MathHelper.TwoPi / segments;
                perimeter.Add(center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius);
            }
            AddFan(center, perimeter, color);
        }

        public void AddRing(Vector2 center, float innerRadius, float outerRadius, Color4 color, int segments)
        {
            uint first = (uint)(_vertices.Count / Shapes.FloatsPerVertex);
            for (int i = 0; i < segments; i++)
            {
                float angle = i * MathHelper.TwoPi / segments;
                Vector2 direction = new(MathF.Cos(angle), MathF.Sin(angle));
                AddVertex(center + direction * outerRadius, color);
                AddVertex(center + direction * innerRadius, color);
            }

            for (int i = 0; i < segments; i++)
            {
                uint outer = first + (uint)(i * 2);
                uint inner = outer + 1;
                uint nextOuter = first + (uint)(((i + 1) % segments) * 2);
                uint nextInner = nextOuter + 1;
                _indices.Add(outer);
                _indices.Add(inner);
                _indices.Add(nextOuter);
                _indices.Add(nextOuter);
                _indices.Add(inner);
                _indices.Add(nextInner);
            }
        }

        public void AddSegment(Vector2 start, Vector2 end, float width, Color4 color)
        {
            Vector2 direction = end - start;
            if (direction.LengthSquared < 0.0001f) return;
            Vector2 normal = Vector2.Normalize(new Vector2(-direction.Y, direction.X)) * (width * 0.5f);
            AddQuad(start + normal, start - normal, end - normal, end + normal, color);
        }

        public void AddTriangle(Vector2 a, Vector2 b, Vector2 c, Color4 color)
        {
            uint first = (uint)(_vertices.Count / Shapes.FloatsPerVertex);
            AddVertex(a, color);
            AddVertex(b, color);
            AddVertex(c, color);
            _indices.Add(first);
            _indices.Add(first + 1);
            _indices.Add(first + 2);
        }

        // مستطيل بلون مختلف في الأسفل والأعلى (للسماء)
        public void AddGradientRectangle(Vector2 min, Vector2 max, Color4 bottom, Color4 top)
        {
            uint first = (uint)(_vertices.Count / Shapes.FloatsPerVertex);
            AddVertex(min, bottom);
            AddVertex(new Vector2(max.X, min.Y), bottom);
            AddVertex(max, top);
            AddVertex(new Vector2(min.X, max.Y), top);
            _indices.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
        }

        public ShapeData ToShapeData() => new(_vertices.ToArray(), _indices.ToArray(), PrimitiveType.Triangles);

        private void AddFan(Vector2 center, IReadOnlyList<Vector2> perimeter, Color4 color)
        {
            uint centerIndex = (uint)(_vertices.Count / Shapes.FloatsPerVertex);
            AddVertex(center, color);
            foreach (Vector2 point in perimeter)
                AddVertex(point, color);

            for (int i = 0; i < perimeter.Count; i++)
            {
                _indices.Add(centerIndex);
                _indices.Add(centerIndex + 1u + (uint)i);
                _indices.Add(centerIndex + 1u + (uint)((i + 1) % perimeter.Count));
            }
        }

        private void AddQuad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color4 color)
        {
            uint first = (uint)(_vertices.Count / Shapes.FloatsPerVertex);
            AddVertex(a, color);
            AddVertex(b, color);
            AddVertex(c, color);
            AddVertex(d, color);
            _indices.Add(first);
            _indices.Add(first + 1);
            _indices.Add(first + 2);
            _indices.Add(first);
            _indices.Add(first + 2);
            _indices.Add(first + 3);
        }

        private void AddVertex(Vector2 position, Color4 color)
        {
            _vertices.Add(position.X);
            _vertices.Add(position.Y);
            _vertices.Add(0f);
            _vertices.Add(color.R);
            _vertices.Add(color.G);
            _vertices.Add(color.B);
        }

        private static void AddCorner(List<Vector2> points, float centerX, float centerY, float radius, float startDegrees)
        {
            for (int i = 0; i < 5; i++)
            {
                float angle = (startDegrees + i * 22.5f) * MathHelper.Pi / 180f;
                points.Add(new Vector2(
                    centerX + MathF.Cos(angle) * radius,
                    centerY + MathF.Sin(angle) * radius));
            }
        }
    }
}
