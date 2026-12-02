using Animated_Park_Project.Core;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Animated_Park_Project.Objects
{
    /// <summary>
    /// لعبة الكاروسيل: قاعدة وسقف خيمة وعمود مركزي وست مقاعد (فناجين) تدور حول العمود.
    /// الجسم من Triangles وTriangle Fan، والمقاعد تتحرك على مسار بيضاوي بالـ Translation.
    /// لازم تتنشأ داخل OnLoad لأن Mesh يحتاج OpenGL context.
    /// </summary>
    public sealed class Carousel : IDisposable
    {
        // سرعة الدوران الافتراضية بالراديان/ثانية (عجلة الملاهي = 0.38).
        // القيمة السالبة تعكس اتجاه الدوران.
        public const float DefaultRotationSpeed = 0.8f;

        // سرعة الدوران الحالية، تقدر تغيّرها في أي وقت (من الكود أو من ParkWindow)
        public float RotationSpeed = DefaultRotationSpeed;

        // مكان مركز القاعدة في العالم (800x600)، غيّره لو عايز تنقل اللعبة كلها.
        // على اليمين، بجانب العجلة: لا يغطي دعامتها ولا يخرج من النافذة،
        // وأعلى نقطة فيه (~220) تحت العلم لو اتحط في (680, 380).
        public Vector2 Origin = new Vector2(712f, 90f);

        private const int SeatCount = 6;
        private const int EllipseSegments = 48;

        // كل الأبعاد التالية نسبة إلى Origin، والمحور الرأسي يبدأ من مركز القاعدة السفلية.
        // القاعدة: أسطوانة قصيرة نراها بإمالة بسيطة، فتظهر دوائرها كأشكال بيضاوية.
        private const float BaseRadiusX = 70f;
        private const float BaseRadiusY = 14f;
        private const float BaseHeight = 14f;
        private const float FloorY = BaseHeight;          // مركز أرضية اللعبة (سطح القاعدة)

        // المسار البيضاوي للمقاعد (داخل حدود الأرضية)
        private const float PathRadiusX = 52f;
        private const float PathRadiusY = 9.5f;

        // السقف: مخروط قاعدته بيضاوية أوسع قليلاً من القاعدة
        private const float RoofBottomY = FloorY + 62f;
        private const float RoofRadiusX = 74f;
        private const float RoofRadiusY = 14f;
        private const float RoofHeight = 40f;

        // طول عمود المقعد ثابت (Translation فقط)، ويصل لداخل السقف عند كل المواضع
        private const float SeatPoleLength = RoofBottomY + 7f - FloorY;

        private static readonly Color4 SideRed = new Color4(0.70f, 0.10f, 0.14f, 1f);
        private static readonly Color4 SideRedDark = new Color4(0.48f, 0.06f, 0.10f, 1f);
        private static readonly Color4 Gold = new Color4(0.95f, 0.78f, 0.20f, 1f);
        private static readonly Color4 GoldLight = new Color4(1f, 0.93f, 0.56f, 1f);
        private static readonly Color4 Cream = new Color4(1f, 0.96f, 0.85f, 1f);
        private static readonly Color4 SeatBase = new Color4(0.30f, 0.20f, 0.15f, 1f);

        // لون كل مقعد
        private static readonly Color4[] SeatColors =
        {
            new Color4(0.90f, 0.15f, 0.15f, 1f),   // أحمر
            new Color4(0.98f, 0.80f, 0.12f, 1f),   // أصفر
            new Color4(0.15f, 0.45f, 0.95f, 1f),   // أزرق
            new Color4(0.20f, 0.72f, 0.35f, 1f),   // أخضر
            new Color4(0.62f, 0.28f, 0.85f, 1f),   // بنفسجي
            new Color4(0.98f, 0.50f, 0.12f, 1f),   // برتقالي
        };

        // الأجزاء الثابتة، بترتيب الرسم من الخلف للأمام
        private readonly Mesh _baseBottom;   // TriangleFan: الدائرة السفلية للقاعدة
        private readonly Mesh _baseSide;     // Triangles: جدار القاعدة والشرائط الذهبية
        private readonly Mesh _floor;        // TriangleFan: أرضية اللعبة
        private readonly Mesh _centerPole;   // Triangles: العمود المركزي
        private readonly Mesh _roof;         // TriangleFan: سقف الخيمة
        private readonly Mesh _roofTrim;     // Triangles: خطوط السقف والزينة والراية

        // أجزاء المقعد، مرسومة حوالين نقطة ملامسته للأرضية (0,0)
        private readonly Mesh _seatFrame;    // Triangles: العمود والقاعدة (مشتركة)
        private readonly Mesh _seatCushion;  // TriangleFan: فتحة الفنجان (مشتركة)
        private readonly Mesh[] _seatPods;   // TriangleFan: جسم المقعد بلونه الخاص

        // حالة الحركة
        private readonly Vector2[] _seatOffsets = new Vector2[SeatCount];  // إزاحة كل مقعد عن Origin
        private readonly float[] _sortKeys = new float[SeatCount];
        private readonly int[] _drawOrder = new int[SeatCount];
        private int _backSeatCount;   // عدد المقاعد الواقعة خلف العمود المركزي
        private float _angle;
        private bool _disposed;

        public Carousel()
        {
            _baseBottom = new Mesh(CreateEllipseFan(0f, 0f, BaseRadiusX, BaseRadiusY, SideRed, SideRed));
            _baseSide = new Mesh(CreateBaseSide());
            _floor = new Mesh(CreateEllipseFan(0f, FloorY, BaseRadiusX, BaseRadiusY,
                new Color4(0.95f, 0.82f, 0.58f, 1f), new Color4(0.78f, 0.60f, 0.36f, 1f)));
            _centerPole = new Mesh(CreateCenterPole());
            _roof = new Mesh(CreateRoof());
            _roofTrim = new Mesh(CreateRoofTrim());

            _seatFrame = new Mesh(CreateSeatFrame());
            _seatCushion = new Mesh(CreateEllipseFan(0f, 19f, 9f, 4.5f,
                Cream, new Color4(0.85f, 0.75f, 0.55f, 1f)));

            _seatPods = new Mesh[SeatCount];
            for (int i = 0; i < SeatCount; i++)
                _seatPods[i] = new Mesh(CreateSeatPod(SeatColors[i % SeatColors.Length]));

            // نحسب مواضع المقاعد مرة أولى حتى لا يُرسم أول إطار قبل أول Update
            UpdateSeats();
        }

        // deltaTime = الثواني من آخر إطار
        public void Update(float deltaTime)
        {
            _angle = (_angle + RotationSpeed * deltaTime) % MathHelper.TwoPi;
            UpdateSeats();
        }

        // كل مقعد يتحرك على بيضاوي: x = a*cos(t)، y = b*sin(t) (Translation فقط)
        // المقاعد ذات sin >= 0 في الخلف (أعلى على الشاشة)، والباقي في الأمام
        private void UpdateSeats()
        {
            for (int i = 0; i < SeatCount; i++)
            {
                float theta = _angle + i * MathHelper.TwoPi / SeatCount;
                float sin = MathF.Sin(theta);

                _seatOffsets[i] = new Vector2(
                    PathRadiusX * MathF.Cos(theta),
                    FloorY + PathRadiusY * sin);

                _sortKeys[i] = -sin;   // الترتيب التصاعدي = الأبعد أولاً
                _drawOrder[i] = i;
            }

            Array.Sort(_sortKeys, _drawOrder);

            _backSeatCount = 0;
            while (_backSeatCount < SeatCount && _sortKeys[_backSeatCount] <= 0f)
                _backSeatCount++;
        }

        public void Draw(ShaderProgram shader)
        {
            Matrix4 origin = Matrix4.CreateTranslation(Origin.X, Origin.Y, 0f);

            // القاعدة ثم الأرضية
            DrawMesh(shader, _baseBottom, origin);
            DrawMesh(shader, _baseSide, origin);
            DrawMesh(shader, _floor, origin);

            // المقاعد الخلفية، ثم العمود المركزي، ثم المقاعد الأمامية
            for (int k = 0; k < _backSeatCount; k++)
                DrawSeat(shader, _drawOrder[k]);

            DrawMesh(shader, _centerPole, origin);

            for (int k = _backSeatCount; k < SeatCount; k++)
                DrawSeat(shader, _drawOrder[k]);

            // السقف آخر شيء ليغطي أطراف أعمدة المقاعد
            DrawMesh(shader, _roof, origin);
            DrawMesh(shader, _roofTrim, origin);
        }

        private void DrawSeat(ShaderProgram shader, int index)
        {
            Matrix4 model = Matrix4.CreateTranslation(
                Origin.X + _seatOffsets[index].X,
                Origin.Y + _seatOffsets[index].Y,
                0f);

            shader.SetMatrix4("uModel", model);
            _seatFrame.Draw();
            _seatPods[index].Draw();
            _seatCushion.Draw();
        }

        private static void DrawMesh(ShaderProgram shader, Mesh mesh, Matrix4 model)
        {
            shader.SetMatrix4("uModel", model);
            mesh.Draw();
        }

        // ---------------------------------------------------------------------
        // بناء الأشكال (كل الأشكال تُبنى حوالين Origin = (0,0))
        // ---------------------------------------------------------------------

        // جدار القاعدة: مستطيل + شريط ذهبي منحني أسفل حافة الأرضية + حافة سفلية داكنة
        private static ShapeData CreateBaseSide()
        {
            var batch = new TriangleBatch();
            batch.AddRect(-BaseRadiusX, 0f, BaseRadiusX, FloorY, SideRed);

            batch.AddArcBand(new Vector2(0f, FloorY), BaseRadiusX, BaseRadiusY, 4f, Gold);
            batch.AddArcBand(new Vector2(0f, 3f), BaseRadiusX, BaseRadiusY, 3f, SideRedDark);
            return batch.ToShapeData();
        }

        // العمود المركزي بخطوط حمراء وقاعدة صغيرة
        private static ShapeData CreateCenterPole()
        {
            var batch = new TriangleBatch();
            float top = RoofBottomY + 10f;

            batch.AddRect(-6f, FloorY, 6f, top, Gold);
            batch.AddRect(-2f, FloorY, 2f, top, GoldLight);

            for (int i = 0; i < 3; i++)
            {
                float y = FloorY + 8f + i * 16f;
                batch.AddRect(-6f, y, 6f, y + 6f, SideRed);
            }

            batch.AddQuad(new Vector2(-14f, FloorY), new Vector2(14f, FloorY),
                          new Vector2(8f, FloorY + 7f), new Vector2(-8f, FloorY + 7f), SideRedDark);
            return batch.ToShapeData();
        }

        // السقف: Fan رأسه قمة المخروط ومحيطه الحافة الأمامية للقاعدة البيضاوية
        // (من الطرف الأيسر مروراً بالقوس الأمامي إلى الطرف الأيمن)
        private static ShapeData CreateRoof()
        {
            const int arcSegments = 24;
            var vertices = new List<float>();
            var indices = new List<uint>();

            AddVertex(vertices, 0f, RoofBottomY + RoofHeight, new Color4(1f, 0.45f, 0.35f, 1f));
            indices.Add(0);

            Color4 edge = new Color4(0.78f, 0.08f, 0.14f, 1f);
            for (int i = 0; i <= arcSegments; i++)
            {
                float angle = MathHelper.Pi + MathHelper.Pi * i / arcSegments;
                AddVertex(vertices,
                    RoofRadiusX * MathF.Cos(angle),
                    RoofBottomY + RoofRadiusY * MathF.Sin(angle),
                    edge);
                indices.Add((uint)(i + 1));
            }

            return new ShapeData(vertices.ToArray(), indices.ToArray(), PrimitiveType.TriangleFan);
        }

        // زينة السقف: أوتاد كريمية (شكل خيمة السيرك) + مثلثات معلّقة أسفل الحافة + عمود وراية في القمة
        private static ShapeData CreateRoofTrim()
        {
            const int wedgeCount = 12;
            const int bunting = 10;
            const float buntingDrop = 7f;
            const float buntingMargin = 0.12f;

            var batch = new TriangleBatch();
            Vector2 apex = new Vector2(0f, RoofBottomY + RoofHeight);

            // أوتاد متناوبة من القمة إلى الحافة الأمامية
            for (int i = 0; i < wedgeCount; i += 2)
            {
                float a0 = MathHelper.Pi + MathHelper.Pi * i / wedgeCount;
                float a1 = MathHelper.Pi + MathHelper.Pi * (i + 1) / wedgeCount;
                batch.AddTriangle(apex, RoofEdgePoint(a0), RoofEdgePoint(a1), Cream);
            }

            // مثلثات صغيرة معلّقة أسفل الحافة الأمامية بلونين متناوبين
            float start = MathHelper.Pi + buntingMargin;
            float span = MathHelper.Pi - 2f * buntingMargin;
            for (int i = 0; i < bunting; i++)
            {
                float a0 = start + span * i / bunting;
                float a1 = start + span * (i + 1) / bunting;
                Vector2 tip = RoofEdgePoint((a0 + a1) * 0.5f) - new Vector2(0f, buntingDrop);
                batch.AddTriangle(RoofEdgePoint(a0), RoofEdgePoint(a1), tip, i % 2 == 0 ? Gold : Cream);
            }

            // عمود وراية صغيرة في القمة
            batch.AddRect(-1f, apex.Y, 1f, apex.Y + 14f, Gold);
            batch.AddTriangle(new Vector2(1f, apex.Y + 14f), new Vector2(1f, apex.Y + 6f),
                              new Vector2(14f, apex.Y + 10f), SideRed);

            return batch.ToShapeData();
        }

        private static Vector2 RoofEdgePoint(float angle) =>
            new Vector2(RoofRadiusX * MathF.Cos(angle), RoofBottomY + RoofRadiusY * MathF.Sin(angle));

        // عمود المقعد وقاعدته: الشكل نفسه لكل المقاعد
        private static ShapeData CreateSeatFrame()
        {
            var batch = new TriangleBatch();
            batch.AddRect(-1.5f, 0f, 1.5f, SeatPoleLength, Gold);
            batch.AddRect(-0.5f, 0f, 0.5f, SeatPoleLength, GoldLight);
            batch.AddQuad(new Vector2(-12f, 0f), new Vector2(12f, 0f),
                          new Vector2(9f, 5f), new Vector2(-9f, 5f), SeatBase);
            return batch.ToShapeData();
        }

        // جسم المقعد (فنجان): Fan مركزه أفتح من حافته
        private static ShapeData CreateSeatPod(Color4 color)
        {
            Color4 light = new Color4(
                MathF.Min(1f, color.R + 0.25f),
                MathF.Min(1f, color.G + 0.25f),
                MathF.Min(1f, color.B + 0.25f), 1f);
            Color4 dark = new Color4(color.R * 0.75f, color.G * 0.75f, color.B * 0.75f, 1f);

            return CreateEllipseFan(0f, 15f, 13f, 10f, light, dark);
        }

        // Triangle Fan بيضاوي: الرأس 0 هو المركز، ثم نقاط المحيط، ونقطة زيادة لإغلاق الشكل
        private static ShapeData CreateEllipseFan(
            float centerX, float centerY, float radiusX, float radiusY,
            Color4 centerColor, Color4 edgeColor)
        {
            var vertices = new List<float>((EllipseSegments + 2) * Shapes.FloatsPerVertex);
            var indices = new List<uint>(EllipseSegments + 2);

            AddVertex(vertices, centerX, centerY, centerColor);
            indices.Add(0);

            for (int i = 0; i <= EllipseSegments; i++)
            {
                float angle = MathHelper.TwoPi * i / EllipseSegments;
                AddVertex(vertices,
                    centerX + radiusX * MathF.Cos(angle),
                    centerY + radiusY * MathF.Sin(angle),
                    edgeColor);
                indices.Add((uint)(i + 1));
            }

            return new ShapeData(vertices.ToArray(), indices.ToArray(), PrimitiveType.TriangleFan);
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
            _baseBottom.Dispose();
            _baseSide.Dispose();
            _floor.Dispose();
            _centerPole.Dispose();
            _roof.Dispose();
            _roofTrim.Dispose();
            _seatFrame.Dispose();
            _seatCushion.Dispose();
            foreach (Mesh pod in _seatPods)
                pod.Dispose();
            _disposed = true;
        }

        /// <summary>يجمّع مثلثات ملونة (Triangles) في شكل واحد.</summary>
        private sealed class TriangleBatch
        {
            private readonly List<float> _vertices = new();
            private readonly List<uint> _indices = new();

            public void AddTriangle(Vector2 a, Vector2 b, Vector2 c, Color4 color)
            {
                uint first = (uint)(_vertices.Count / Shapes.FloatsPerVertex);
                AddVertex(_vertices, a.X, a.Y, color);
                AddVertex(_vertices, b.X, b.Y, color);
                AddVertex(_vertices, c.X, c.Y, color);
                _indices.Add(first);
                _indices.Add(first + 1);
                _indices.Add(first + 2);
            }

            public void AddQuad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color4 color)
            {
                AddTriangle(a, b, c, color);
                AddTriangle(a, c, d, color);
            }

            public void AddRect(float x0, float y0, float x1, float y1, Color4 color)
            {
                AddQuad(new Vector2(x0, y0), new Vector2(x1, y0),
                        new Vector2(x1, y1), new Vector2(x0, y1), color);
            }

            // شريط منحني بسمك ثابت أسفل القوس الأمامي (النصف السفلي) للبيضاوي
            public void AddArcBand(Vector2 center, float radiusX, float radiusY, float thickness, Color4 color)
            {
                const int segments = 24;
                for (int i = 0; i < segments; i++)
                {
                    float a0 = MathHelper.Pi + MathHelper.Pi * i / segments;
                    float a1 = MathHelper.Pi + MathHelper.Pi * (i + 1) / segments;
                    Vector2 outer0 = center + new Vector2(radiusX * MathF.Cos(a0), radiusY * MathF.Sin(a0));
                    Vector2 outer1 = center + new Vector2(radiusX * MathF.Cos(a1), radiusY * MathF.Sin(a1));
                    Vector2 down = new Vector2(0f, thickness);
                    AddQuad(outer0, outer1, outer1 - down, outer0 - down, color);
                }
            }

            public ShapeData ToShapeData() =>
                new ShapeData(_vertices.ToArray(), _indices.ToArray(), PrimitiveType.Triangles);
        }
    }
}
