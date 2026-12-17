
using System.Globalization;
using ImGuiNET;
using Vector2 = System.Numerics.Vector2;

namespace Animated_Park_Project.Core
{
    /// <summary>
    /// منزلق سرعة قابل لإعادة الاستخدام: مسار أسمك + تعبئة زرقاء + مقبض دائري بارز.
    /// الضغط المزدوج يعيد القيمة إلى DefaultValue (1.00). القيمة تُقرّب لمنزلتين عشريتين.
    /// كل نسخة مستقلة (لها حالتها ونصها المخزّن) فلا تتداخل المنزلقات السبعة.
    /// يجب على المستدعي عمل ImGui.PushID قبل Draw.
    /// </summary>
    public sealed class Slider
    {
        public const float KnobRadius = 9f;
        public const float TrackHalfThickness = 3f;   // سماكة المسار = 6px
        public const float HitHeight = 30f;           // منطقة تفاعل أكبر من الرسم

        public float Min { get; }
        public float Max { get; }
        public float DefaultValue { get; }
        public string Prefix { get; }

        private bool _ignoreDrag;               // بعد الضغط المزدوج نتجاهل السحب حتى تُترك الفأرة
        private int _textKey = int.MinValue;
        private string _text = "";

        public Slider(float min, float max, float defaultValue = 1f, string prefix = "Speed x")
        {
            Min = min;
            Max = max;
            DefaultValue = defaultValue;
            Prefix = prefix;
        }

        /// <summary>النص المعروض، مثل "Speed x1.00" (منزلتان عشريتان دائماً). يُعاد بناؤه عند تغيّر القيمة فقط.</summary>
        public string FormatValue(float value)
        {
            int key = (int)MathF.Round(value * 100f);
            if (key != _textKey)
            {
                _textKey = key;
                _text = Prefix + (key / 100f).ToString("0.00", CultureInfo.InvariantCulture);
            }
            return _text;
        }

        /// <summary>أطول نص ممكن للتخطيط (عرض ثابت للتسمية بجانب المنزلق).</summary>
        public float MeasureLabelWidth() => ImGui.CalcTextSize(Prefix + "0.00").X;

        /// <summary>
        /// يرسم المنزلق من x0 إلى x1 على الارتفاع cy ويعدّل القيمة مباشرة.
        /// يعيد true إذا تغيّرت القيمة في هذا الإطار.
        /// </summary>
        public bool Draw(ImDrawListPtr drawList, float x0, float x1, float cy, ref float value)
        {
            float before = value;

            ImGui.SetCursorScreenPos(new Vector2(x0, cy - HitHeight * 0.5f));
            ImGui.InvisibleButton("##slider", new Vector2(x1 - x0, HitHeight));
            bool hovered = ImGui.IsItemHovered();
            bool active = ImGui.IsItemActive();

            float trackL = x0 + KnobRadius, trackR = x1 - KnobRadius;

            if (!ImGui.IsMouseDown(ImGuiMouseButton.Left))
                _ignoreDrag = false;

            if (active && !_ignoreDrag)
            {
                float mouseX = ImGui.GetIO().MousePos.X;
                float t = Math.Clamp((mouseX - trackL) / (trackR - trackL), 0f, 1f);
                value = MathF.Round((Min + t * (Max - Min)) * 100f) / 100f;
            }

            // الضغط المزدوج له الأولوية على السحب في نفس الإطار
            if (hovered && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
            {
                value = DefaultValue;
                _ignoreDrag = true;
            }

            float frac = Math.Clamp((value - Min) / (Max - Min), 0f, 1f);
            float knobX = trackL + (trackR - trackL) * frac;
            float th = TrackHalfThickness;

            // المسار (تباين أعلى) ثم التعبئة الزرقاء
            drawList.AddRectFilled(new Vector2(trackL - th, cy - th), new Vector2(trackR + th, cy + th), UiTheme.Track, th);
            drawList.AddRectFilled(new Vector2(trackL - th, cy - th), new Vector2(knobX, cy + th), UiTheme.Accent, th);

            // المقبض: هالة عند hover/سحب، ظل، ثم دائرة زرقاء بحد فاتح
            bool hot = hovered || active;
            if (hot)
                drawList.AddCircleFilled(new Vector2(knobX, cy), KnobRadius + 5f, UiTheme.WithAlpha(UiTheme.Accent, 55), 24);
            drawList.AddCircleFilled(new Vector2(knobX, cy + 1.2f), KnobRadius, UiTheme.WithAlpha(UiTheme.Black, 80), 24);
            drawList.AddCircleFilled(new Vector2(knobX, cy), KnobRadius, hot ? UiTheme.AccentLight : UiTheme.Accent, 24);
            drawList.AddCircle(new Vector2(knobX, cy), KnobRadius, UiTheme.WithAlpha(UiTheme.White, 150), 24, 1.5f);

            return value != before;
        }
    }
}
