
using ImGuiNET;
using Vector2 = System.Numerics.Vector2;

namespace Animated_Park_Project.Core
{
    /// <summary>
    /// مفتاح ON/OFF مخصص يُرسم عبر ImDrawList: أخضر مع توهّج خفيف عند التشغيل، رمادي داكن عند الإيقاف،
    /// ومقبض دائري أبيض بظل خفيف. كل نسخة تحتفظ بحالة حركة الانتقال الخاصة بها
    /// (لذلك تُنشأ نسخة واحدة لكل مفتاح مرة واحدة، لا في كل إطار).
    /// يجب على المستدعي عمل ImGui.PushID قبل Draw لتمييز المعرّفات.
    /// </summary>
    public sealed class ToggleSwitch
    {
        private const float AnimSpeed = 10f;   // وحدات/ثانية: الانتقال الكامل ≈ 100ms

        private float _t;                      // 0 = OFF ، 1 = ON
        private bool _initialized;

        /// <summary>يرسم المفتاح ويعالج النقر. يعيد true إذا تغيّرت القيمة في هذا الإطار.</summary>
        public bool Draw(ImDrawListPtr drawList, Vector2 pos, Vector2 size, ref bool value)
        {
            ImGui.SetCursorScreenPos(pos);
            bool changed = false;
            if (ImGui.InvisibleButton("##toggle", size))
            {
                value = !value;
                changed = true;
            }
            bool hovered = ImGui.IsItemHovered();

            // حركة ناعمة نحو الهدف؛ أول إطار يبدأ مباشرة من الحالة الحالية دون حركة
            float target = value ? 1f : 0f;
            if (!_initialized)
            {
                _t = target;
                _initialized = true;
            }
            else
            {
                float step = ImGui.GetIO().DeltaTime * AnimSpeed;
                if (_t < target) _t = MathF.Min(target, _t + step);
                else if (_t > target) _t = MathF.Max(target, _t - step);
            }

            float r = size.Y * 0.5f;
            Vector2 max = new(pos.X + size.X, pos.Y + size.Y);

            // توهّج أخضر خفيف يظهر تدريجياً مع التشغيل
            if (_t > 0.02f)
                drawList.AddRectFilled(new Vector2(pos.X - 2f, pos.Y - 2f), new Vector2(max.X + 2f, max.Y + 2f),
                    UiTheme.WithAlpha(UiTheme.On, (int)(60f * _t)), r + 2f);

            uint track = UiTheme.Mix(UiTheme.Off, UiTheme.On, _t);
            if (hovered)
                track = UiTheme.Mix(track, UiTheme.White, 0.16f);
            drawList.AddRectFilled(pos, max, track, r);

            // المقبض: ظل صغير ثم دائرة بيضاء واضحة
            float left = pos.X + r, right = pos.X + size.X - r;
            var center = new Vector2(left + (right - left) * _t, pos.Y + r);
            drawList.AddCircleFilled(new Vector2(center.X, center.Y + 1.2f), r - 3f, UiTheme.WithAlpha(UiTheme.Black, 70), 24);
            drawList.AddCircleFilled(center, r - 3f, UiTheme.Knob, 24);

            return changed;
        }
    }
}
