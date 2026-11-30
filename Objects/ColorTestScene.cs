using OpenTK.Mathematics;

namespace Animated_Park_Project.Objects
{
    /// <summary>
    /// مشهد اختبار ألوان الرؤوس. الإحداثيات داخل عالم 800×600 والأصل أسفل اليسار.
    /// </summary>
    public static class ColorTestScene
    {
        public static IEnumerable<ShapeData> Create()
        {
            // 1) مثلث أحمر/أخضر/أزرق: يجب أن تتدرج الألوان بين الرؤوس
            yield return Shapes.CreateTriangle(
                new Vector2(60, 180), new Vector2(300, 180), new Vector2(180, 420),
                new Color4(1f, 0f, 0f, 1f),
                new Color4(0f, 1f, 0f, 1f),
                new Color4(0f, 0f, 1f, 1f));

            // 2) دائرة: مركز أصفر وحافة برتقالية
            yield return Shapes.CreateCircle(
                new Vector2(450, 300), 100,
                new Color4(1f, 1f, 0.2f, 1f),
                new Color4(1f, 0.45f, 0f, 1f));

            // 3) قطع ناقص: مركز فاتح وحافة خضراء داكنة
            yield return Shapes.CreateEllipse(
                new Vector2(670, 300), 90, 140,
                new Color4(0.6f, 1f, 0.5f, 1f),
                new Color4(0f, 0.35f, 0.1f, 1f));

            // 4) خط يتدرج من الأبيض إلى البنفسجي
            yield return Shapes.CreateLine(
                new Vector2(60, 100), new Vector2(740, 100),
                new Color4(1f, 1f, 1f, 1f),
                new Color4(0.8f, 0.2f, 1f, 1f));
        }
    }
}
