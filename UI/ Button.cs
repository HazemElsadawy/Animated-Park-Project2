
using ImGuiNET;
using Vector2 = System.Numerics.Vector2;
using Vector4 = System.Numerics.Vector4;

namespace Animated_Park_Project.UI
{
    /// <summary>أنماط الزر الجاهزة.</summary>
    public enum ButtonStyle
    {
        Normal,
        Primary,
        Danger,
    }

    /// <summary>
    /// زر قابل لإعادة الاستخدام فوق ImGui.NET: نص، أيقونة نصية اختيارية، نمط لوني، وحالة تعطيل.
    /// لا يعرف شيئاً عن المشهد؛ يرجع true في الإطار الذي يُضغط فيه فقط.
    /// </summary>
    public static class Button
    {
        public static bool Draw(
            string label,
            float width = -1f,
            ButtonStyle style = ButtonStyle.Normal,
            bool enabled = true,
            string? icon = null)
        {
            string text = icon is null ? label : $"{icon}  {label}";
            (Vector4 normal, Vector4 hover, Vector4 active) = Colors(style);

            ImGui.PushStyleColor(ImGuiCol.Button, normal);
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, hover);
            ImGui.PushStyleColor(ImGuiCol.ButtonActive, active);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 5f);

            if (!enabled)
                ImGui.BeginDisabled();

            bool clicked = ImGui.Button(text, new Vector2(width, 0f));

            if (!enabled)
                ImGui.EndDisabled();

            ImGui.PopStyleVar();
            ImGui.PopStyleColor(3);

            return clicked && enabled;
        }

        private static (Vector4, Vector4, Vector4) Colors(ButtonStyle style) => style switch
        {
            ButtonStyle.Primary => (new Vector4(0.16f, 0.45f, 0.78f, 1f),
                                    new Vector4(0.22f, 0.55f, 0.90f, 1f),
                                    new Vector4(0.12f, 0.36f, 0.64f, 1f)),
            ButtonStyle.Danger => (new Vector4(0.70f, 0.20f, 0.20f, 1f),
                                   new Vector4(0.84f, 0.27f, 0.27f, 1f),
                                   new Vector4(0.56f, 0.14f, 0.14f, 1f)),
            _ => (new Vector4(0.26f, 0.29f, 0.36f, 1f),
                  new Vector4(0.34f, 0.38f, 0.47f, 1f),
                  new Vector4(0.20f, 0.23f, 0.29f, 1f)),
        };
    }
}

