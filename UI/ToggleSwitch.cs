
using ImGuiNET;
using Vector2 = System.Numerics.Vector2;
using Vector4 = System.Numerics.Vector4;

namespace Animated_Park_Project.UI
{
    /// <summary>
    /// مفتاح ON/OFF قابل لإعادة الاستخدام، يُرسم بـ ImGui DrawList (مسار ومقبض دائري) مع نص الحالة.
    /// </summary>
    public static class ToggleSwitch
    {
        private static readonly Vector4 OnColor = new(0.20f, 0.70f, 0.38f, 1f);
        private static readonly Vector4 OffColor = new(0.35f, 0.37f, 0.42f, 1f);
        private static readonly Vector4 Knob = new(0.96f, 0.96f, 0.96f, 1f);

        /// <returns>true في الإطار الذي تغيّرت فيه القيمة.</returns>
        public static bool Draw(string label, ref bool value)
        {
            ImGui.PushID(label);

            float height = ImGui.GetFrameHeight() * 0.85f;
            float width = height * 1.8f;
            Vector2 pos = ImGui.GetCursorScreenPos();

            bool changed = false;
            if (ImGui.InvisibleButton("##toggle", new Vector2(width, height)))
            {
                value = !value;
                changed = true;
            }

            bool hovered = ImGui.IsItemHovered();
            Vector4 track = value ? OnColor : OffColor;
            if (hovered)
                track = new Vector4(track.X + 0.08f, track.Y + 0.08f, track.Z + 0.08f, 1f);

            var draw = ImGui.GetWindowDrawList();
            float radius = height * 0.5f;
            draw.AddRectFilled(pos, new Vector2(pos.X + width, pos.Y + height),
                ImGui.GetColorU32(track), radius);

            float knobX = value ? pos.X + width - radius : pos.X + radius;
            draw.AddCircleFilled(new Vector2(knobX, pos.Y + radius), radius - 2f, ImGui.GetColorU32(Knob));

            ImGui.SameLine();
            ImGui.AlignTextToFramePadding();
            ImGui.TextUnformatted(value ? $"{label}  ON" : $"{label}  OFF");

            ImGui.PopID();
            return changed;
        }
    }
}
