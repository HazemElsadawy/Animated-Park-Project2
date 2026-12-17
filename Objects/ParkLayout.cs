

namespace Animated_Park_Project.Objects
{
    /// <summary>
    /// مواضع عناصر الحديقة داخل عالم 800x600 (ParkWindow.WorldWidth/WorldHeight).
    /// الأصل أسفل اليسار. كل العناصر يجب أن تبقى ضمن 0..800 أفقياً وإلا قصّها منفذ العرض.
    /// </summary>
    internal static class ParkLayout
    {
        public const float GroundTop = 100f;

        // لم يعد مستخدماً في Balloons (البالونات حرّة الآن). احذفه إن لم يستخدمه ملف آخر.
        public const float BalloonAnchorX = 105f;

        public const float FlagX = 505f;

        // مركز الكاروسيل: المنصة ±92 والخيول ≈ ±92 => 600..784 داخل العالم (800)
        // وعلى يمين قماش العلم (≈577) بدون تداخل.
        public const float CarouselX = 692f;
    }
}
