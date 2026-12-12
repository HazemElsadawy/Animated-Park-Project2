
using ImGuiNET;

namespace Animated_Park_Project.UI
{
    /// <summary>
    /// منزلق عشري قابل لإعادة الاستخدام. يعرض القيمة الحالية داخله، ويقيّدها بين الحد الأدنى والأقصى،
    /// ويعيدها إلى القيمة الافتراضية بالنقر المزدوج.
    /// </summary>
    public static class Slider
    {
        /// <param name="id">معرّف فريد (لا يظهر على الشاشة).</param>
        /// <param name="format">تنسيق عرض القيمة، مثل "Speed x%.2f".</param>
        /// <param name="defaultValue">القيمة التي يعود إليها المنزلق بالنقر المزدوج.</param>
        /// <returns>true في الإطار الذي تغيّرت فيه القيمة.</returns>
        public static bool Draw(
            string id,
            ref float value,
            float min,
            float max,
            float defaultValue,
            string format = "%.2f",
            float width = -1f)
        {
            ImGui.SetNextItemWidth(width);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 5f);
            ImGui.PushStyleVar(ImGuiStyleVar.GrabRounding, 5f);

            bool changed = ImGui.SliderFloat("##" + id, ref value, min, max, format);

            ImGui.PopStyleVar(2);

            if (ImGui.IsItemHovered() && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
            {
                value = defaultValue;
                changed = true;
            }

            return changed;
        }
    }
}

