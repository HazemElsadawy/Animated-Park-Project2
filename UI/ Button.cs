
using ImGuiNET;
using Vector2 = System.Numerics.Vector2;

namespace Animated_Park_Project.Core
{
    public enum ButtonStyle
    {
        Normal,
        Primary,
        Danger,
    }

    /// <summary>يرسم أيقونة داخل زر. تُنشأ النسخة مرة واحدة (لا lambda في الإطار) لتفادي التخصيص.</summary>
    public delegate void IconPainter(ImDrawListPtr drawList, Vector2 center, float radius, uint background);

    /// <summary>
    /// زر مدوّر بارز قابل لإعادة الاستخدام بثلاثة أنماط (Normal / Primary / Danger):
    /// ظل سفلي، حد علوي فاتح، نص عريض كبير، وحالات hover وactive (الضغط).
    /// Draw يعيد true عند النقر. يجب على المستدعي عمل ImGui.PushID قبل Draw.
    /// </summary>
    public sealed class Button
    {
        private const float IconDiameter = 26f;
        private const float IconSpacing = 12f;
        private const float ShadowOffset = 3f;

        public string Label { get; set; }
        public ButtonStyle Style { get; set; }
        public IconPainter? Icon { get; set; }
        public float Rounding { get; set; } = 12f;

        public Button(string label, ButtonStyle style = ButtonStyle.Normal, IconPainter? icon = null)
        {
            Label = label;
            Style = style;
            Icon = icon;
        }

        private static uint BaseColor(ButtonStyle style) => style switch
        {
            ButtonStyle.Primary => UiTheme.ButtonBlue,
            ButtonStyle.Danger => UiTheme.ButtonRed,
            _ => UiTheme.Off,
        };

        public bool Draw(ImDrawListPtr drawList, Vector2 pos, Vector2 size)
        {
            ImGui.SetCursorScreenPos(pos);
            bool pressed = ImGui.InvisibleButton("##button", size);
            bool hovered = ImGui.IsItemHovered();
            bool held = ImGui.IsItemActive();

            uint baseColor = BaseColor(Style);
            uint fill = held ? UiTheme.Mix(baseColor, UiTheme.Black, 0.22f)
                      : hovered ? UiTheme.Mix(baseColor, UiTheme.White, 0.16f)
                      : baseColor;

            // عند الضغط يهبط الزر قليلاً (يختفي الظل) ليبدو مضغوطاً
            float drop = held ? ShadowOffset : 0f;
            Vector2 p0 = new(pos.X, pos.Y + drop);
            Vector2 p1 = new(pos.X + size.X, pos.Y + size.Y - ShadowOffset + drop);

            if (!held)
                drawList.AddRectFilled(new Vector2(p0.X, p0.Y + ShadowOffset), new Vector2(p1.X, p1.Y + ShadowOffset),
                    UiTheme.Mix(baseColor, UiTheme.Black, 0.55f), Rounding);

            drawList.AddRectFilled(p0, p1, fill, Rounding);
            drawList.AddRect(p0, p1, UiTheme.Mix(fill, UiTheme.White, 0.28f), Rounding);

            // المحتوى (أيقونة + نص عريض) في منتصف الزر أفقياً وعمودياً
            float fontPx = UiTheme.FontPx(UiTheme.ButtonSize);
            float textW = UiTheme.TextWidth(UiTheme.ButtonFont, Label);
            float contentW = textW + (Icon != null ? IconDiameter + IconSpacing : 0f);
            float x = p0.X + (p1.X - p0.X - contentW) * 0.5f;
            float cy = (p0.Y + p1.Y) * 0.5f;

            if (Icon != null)
            {
                Icon(drawList, new Vector2(x + IconDiameter * 0.5f, cy), IconDiameter * 0.5f, fill);
                x += IconDiameter + IconSpacing;
            }

            UiTheme.DrawText(drawList, UiTheme.ButtonFont, UiTheme.ButtonSize,
                new Vector2(x, cy - fontPx * 0.5f), Style == ButtonStyle.Normal ? UiTheme.Text : UiTheme.White, Label);
            return pressed;
        }
    }
}
