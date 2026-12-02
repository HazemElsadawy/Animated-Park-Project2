using Animated_Park_Project.Core;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Animated_Park_Project.Objects
{
    /// <summary>
    /// عناصر الخلفية: سماء، غيوم (Triangle Fan) تتحرك أفقياً باستمرار، وأرضية الحديقة.
    /// الاسم ParkEnvironment وليس Environment حتى لا يتعارض مع System.Environment.
    /// لازم يتنشأ داخل OnLoad لأن Mesh يحتاج OpenGL context.
    /// </summary>
    public sealed class ParkEnvironment : IDisposable
    {
        // ارتفاع سطح العشب في العالم (800x600). منصة العجلة (y = 14..62) داخل العشب.
        private const float GroundTopY = 112f;

        private const int CloudOutlineSegments = 64;
        private const float CloudFlatBottom = 16f;   // بعد قاع السحابة عن مركزها
        private const float EdgeMargin = 4f;         // هامش إضافي خارج النافذة قبل إعادة الظهور

        private static readonly Color4 CloudWhite = new Color4(1f, 1f, 1f, 1f);
        private static readonly Color4 CloudShade = new Color4(0.78f, 0.85f, 0.94f, 1f);

        // شكلان للسحابة: كل نفخة = (x, y, نصف القطر) حوالين (0,0)
        private static readonly Vector3[][] PuffLayouts =
        {
            new[]
            {
                new Vector3(-42f, -6f, 20f), new Vector3(-16f, 8f, 28f), new Vector3(16f, 4f, 26f),
                new Vector3(42f, -6f, 19f), new Vector3(0f, -8f, 24f),
            },
            new[]
            {
                new Vector3(-30f, -4f, 18f), new Vector3(0f, 6f, 26f),
                new Vector3(30f, -2f, 20f), new Vector3(0f, -8f, 20f),
            },
        };

        // لكل سحابة: الشكل، المكان، الحجم، والسرعة بالبكسل/ثانية (كلها مختلفة).
        // الأكبر أسرع شوية، وكلها أبطأ بكثير من حافة عجلة الملاهي (~63 بكسل/ثانية).
        private readonly Cloud[] _clouds =
        {
            new Cloud(shape: 0, x: 140f, y: 525f, scale: 1.15f, speed: 17f),
            new Cloud(shape: 1, x: 520f, y: 565f, scale: 0.90f, speed: 12f),
            new Cloud(shape: 0, x: 330f, y: 455f, scale: 0.70f, speed: 8f),
            new Cloud(shape: 1, x: 700f, y: 490f, scale: 0.60f, speed: 5f),
        };

        private readonly Mesh _sky;
        private readonly Mesh _ground;
        private readonly Mesh[] _cloudMeshes;
        private readonly float[] _cloudHalfWidths;
        private bool _disposed;

        public ParkEnvironment()
        {
            _sky = new Mesh(CreateSky());
            _ground = new Mesh(CreateGround());

            _cloudMeshes = new Mesh[PuffLayouts.Length];
            _cloudHalfWidths = new float[PuffLayouts.Length];
            for (int i = 0; i < PuffLayouts.Length; i++)
            {
                _cloudMeshes[i] = new Mesh(CreateCloud(PuffLayouts[i]));
                _cloudHalfWidths[i] = GetHalfWidth(PuffLayouts[i]);
            }
        }

        // deltaTime = الثواني من آخر إطار
        public void Update(float deltaTime)
        {
            foreach (Cloud cloud in _clouds)
            {
                cloud.X += cloud.Speed * deltaTime;

                // لما السحابة تخرج كلها من الحافة اليمنى ترجع من الحافة اليسرى
                float halfWidth = _cloudHalfWidths[cloud.Shape] * cloud.Scale + EdgeMargin;
                if (cloud.X - halfWidth > ParkWindow.WorldWidth)
                    cloud.X = -halfWidth;
            }
        }

        // الترتيب: السماء، الغيوم، ثم الأرضية (حتى تختفي الغيوم خلف الأفق)
        public void Draw(ShaderProgram shader)
        {
            shader.SetMatrix4("uModel", Matrix4.Identity);
            _sky.Draw();

            foreach (Cloud cloud in _clouds)
            {
                // الترتيب: scale الأول وبعدين translation
                Matrix4 model = Matrix4.CreateScale(cloud.Scale, cloud.Scale, 1f)
                              * Matrix4.CreateTranslation(cloud.X, cloud.Y, 0f);

                shader.SetMatrix4("uModel", model);
                _cloudMeshes[cloud.Shape].Draw();
            }

            shader.SetMatrix4("uModel", Matrix4.Identity);
            _ground.Draw();
        }

        // سماء متدرجة تغطي النافذة كلها: أفتح عند الأفق وأزرق في الأعلى
        private static ShapeData CreateSky()
        {
            var vertices = new List<float>();
            Color4 horizon = new Color4(0.86f, 0.95f, 0.99f, 1f);
            Color4 top = new Color4(0.42f, 0.70f, 0.94f, 1f);

            AddVertex(vertices, 0f, 0f, horizon);
            AddVertex(vertices, ParkWindow.WorldWidth, 0f, horizon);
            AddVertex(vertices, ParkWindow.WorldWidth, ParkWindow.WorldHeight, top);
            AddVertex(vertices, 0f, ParkWindow.WorldHeight, top);

            return new ShapeData(vertices.ToArray(), new uint[] { 0, 1, 2, 0, 2, 3 }, PrimitiveType.Triangles);
        }

        // أرضية العشب بتدرج لوني + مثلثات صغيرة على الحافة العلوية كأنها أعشاب
        private static ShapeData CreateGround()
        {
            var vertices = new List<float>();
            var indices = new List<uint>();

            Color4 grassBottom = new Color4(0.20f, 0.50f, 0.18f, 1f);
            Color4 grassTop = new Color4(0.42f, 0.74f, 0.30f, 1f);
            AddVertex(vertices, 0f, 0f, grassBottom);
            AddVertex(vertices, ParkWindow.WorldWidth, 0f, grassBottom);
            AddVertex(vertices, ParkWindow.WorldWidth, GroundTopY, grassTop);
            AddVertex(vertices, 0f, GroundTopY, grassTop);
            indices.AddRange(new uint[] { 0, 1, 2, 0, 2, 3 });

            // أعشاب بارتفاعين متناوبين فوق الحافة العلوية
            Color4 blade = new Color4(0.36f, 0.68f, 0.26f, 1f);
            const float step = 16f;
            int count = (int)MathF.Ceiling(ParkWindow.WorldWidth / step);
            for (int i = 0; i < count; i++)
            {
                float x = i * step;
                float height = i % 2 == 0 ? 9f : 6f;
                uint first = (uint)(vertices.Count / Shapes.FloatsPerVertex);
                AddVertex(vertices, x, GroundTopY - 1f, blade);
                AddVertex(vertices, x + step, GroundTopY - 1f, blade);
                AddVertex(vertices, x + step * 0.5f, GroundTopY + height, blade);
                indices.Add(first);
                indices.Add(first + 1);
                indices.Add(first + 2);
            }

            return new ShapeData(vertices.ToArray(), indices.ToArray(), PrimitiveType.Triangles);
        }

        // سحابة = Triangle Fan واحد: مركزه (0,0) ومحيطه الحد الخارجي لاتحاد دوائر (النفخات)
        // بقاع مسطح. لكل زاوية نأخذ أبعد نقطة تخرج عندها الشعاع من أي دائرة.
        private static ShapeData CreateCloud(Vector3[] puffs)
        {
            var vertices = new List<float>((CloudOutlineSegments + 2) * Shapes.FloatsPerVertex);
            var indices = new List<uint>(CloudOutlineSegments + 2);

            AddVertex(vertices, 0f, 0f, CloudWhite);
            indices.Add(0);

            float shadeRange = CloudFlatBottom + 12f;
            for (int i = 0; i <= CloudOutlineSegments; i++)
            {
                float angle = MathHelper.TwoPi * i / CloudOutlineSegments;
                float dx = MathF.Cos(angle);
                float dy = MathF.Sin(angle);

                float radius = 0f;
                foreach (Vector3 puff in puffs)
                {
                    float along = dx * puff.X + dy * puff.Y;
                    float discriminant = along * along - (puff.X * puff.X + puff.Y * puff.Y) + puff.Z * puff.Z;
                    if (discriminant < 0f) continue;

                    radius = MathF.Max(radius, along + MathF.Sqrt(discriminant));
                }

                // قاع مسطح: نقص الشعاع بحيث لا ينزل المحيط عن -CloudFlatBottom
                if (dy < -0.0001f)
                    radius = MathF.Min(radius, CloudFlatBottom / -dy);

                float x = dx * radius;
                float y = dy * radius;

                // أبيض في الأعلى وبلون مزرق خفيف عند القاع
                float k = Math.Clamp((y + CloudFlatBottom) / shadeRange, 0f, 1f);
                Color4 color = new Color4(
                    CloudShade.R + (CloudWhite.R - CloudShade.R) * k,
                    CloudShade.G + (CloudWhite.G - CloudShade.G) * k,
                    CloudShade.B + (CloudWhite.B - CloudShade.B) * k, 1f);

                AddVertex(vertices, x, y, color);
                indices.Add((uint)(i + 1));
            }

            return new ShapeData(vertices.ToArray(), indices.ToArray(), PrimitiveType.TriangleFan);
        }

        private static float GetHalfWidth(Vector3[] puffs)
        {
            float halfWidth = 0f;
            foreach (Vector3 puff in puffs)
                halfWidth = MathF.Max(halfWidth, MathF.Abs(puff.X) + puff.Z);
            return halfWidth;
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

        public void Dispose()
        {
            if (_disposed) return;
            _sky.Dispose();
            _ground.Dispose();
            foreach (Mesh mesh in _cloudMeshes)
                mesh.Dispose();
            _disposed = true;
        }

        private sealed class Cloud
        {
            public readonly int Shape;
            public readonly float Y;
            public readonly float Scale;
            public readonly float Speed;
            public float X;

            public Cloud(int shape, float x, float y, float scale, float speed)
            {
                Shape = shape;
                X = x;
                Y = y;
                Scale = scale;
                Speed = speed;
            }
        }
    }
}
