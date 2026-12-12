
using ImGuiNET;
using Vector2 = System.Numerics.Vector2;

namespace Animated_Park_Project.UI
{
    /// <summary>
    /// منسّق لوحة التحكم على يمين النافذة. يحتفظ بحالة مركزية (تشغيل/سرعة/إظهار/ليل)
    /// ويرتّب الأقسام باستخدام Button وSlider وToggleSwitch.
    /// لا يعرف شيئاً عن هندسة أي عنصر: ParkWindow يقرأ هذه الحالة ويطبّقها على الكائنات الموجودة.
    /// القيم الافتراضية = سلوك المشهد الأصلي تماماً.
    /// </summary>
    public sealed class ControlPanel
    {
        public const float Width = 300f;

        /// <summary>إظهار/إخفاء اللوحة (F1). عند الإخفاء لا يُحجز لها مكان في النافذة.</summary>
        public bool IsVisible = true;

        /// <summary>العرض الذي يُحجز لها يميناً، بالبكسل.</summary>
        public float ReservedWidth => IsVisible ? Width : 0f;

        public bool IsNight;
        public bool PauseAll;

        public bool PlayWheel = true, PlayClouds = true, PlayFlag = true,
                    PlayBalloons = true, PlayCarousel = true, PlayLights = true, PlayFireworks = true;

        // مضاعف سرعة: 1 = السرعة الأصلية
        public float SpeedWheel = 1f, SpeedClouds = 1f, SpeedFlag = 1f,
                     SpeedBalloons = 1f, SpeedCarousel = 1f, SpeedLights = 1f, SpeedFireworks = 1f;

        public bool ShowWheel = true, ShowClouds = true, ShowFlag = true,
                    ShowBalloons = true, ShowCarousel = true, ShowLights = true, ShowFireworks = true;

        // طلبات تُنفَّذ في ParkWindow ثم تُصفَّر
        public bool ResetAnimationsRequested;
        public bool ResetAllRequested;

        public void Draw(int framebufferWidth, int framebufferHeight)
        {
            if (!IsVisible)
                return;

            ImGui.SetNextWindowPos(new Vector2(framebufferWidth - Width, 0f));
            ImGui.SetNextWindowSize(new Vector2(Width, framebufferHeight));

            const ImGuiWindowFlags flags = ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize |
                                           ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoTitleBar |
                                           ImGuiWindowFlags.NoSavedSettings;

            if (!ImGui.Begin("Control Panel", flags))
            {
                ImGui.End();
                return;
            }

            ImGui.Text("Animated Park - Controls");
            ImGui.Separator();

            DrawGeneralSection();
            DrawAnimationSection();
            DrawVisibilitySection();
            DrawFooter();

            ImGui.End();
        }

        private void DrawGeneralSection()
        {
            ToggleSwitch.Draw("Night mode (D)", ref IsNight);
            ToggleSwitch.Draw("Pause everything", ref PauseAll);
        }

        private void DrawAnimationSection()
        {
            if (!ImGui.CollapsingHeader("Animation", ImGuiTreeNodeFlags.DefaultOpen))
                return;

            AnimationRow("Ferris wheel (Space)", ref PlayWheel, ref SpeedWheel);
            AnimationRow("Clouds", ref PlayClouds, ref SpeedClouds);
            AnimationRow("Flag", ref PlayFlag, ref SpeedFlag);
            AnimationRow("Balloons", ref PlayBalloons, ref SpeedBalloons);
            AnimationRow("Carousel", ref PlayCarousel, ref SpeedCarousel);
            AnimationRow("Festival lights (night)", ref PlayLights, ref SpeedLights);
            AnimationRow("Fireworks (night)", ref PlayFireworks, ref SpeedFireworks);
        }

        private void DrawVisibilitySection()
        {
            if (!ImGui.CollapsingHeader("Visibility", ImGuiTreeNodeFlags.DefaultOpen))
                return;

            ToggleSwitch.Draw("Ferris wheel", ref ShowWheel);
            ToggleSwitch.Draw("Clouds", ref ShowClouds);
            ToggleSwitch.Draw("Flag", ref ShowFlag);
            ToggleSwitch.Draw("Balloons", ref ShowBalloons);
            ToggleSwitch.Draw("Carousel", ref ShowCarousel);
            ToggleSwitch.Draw("Festival lights (night)", ref ShowLights);
            ToggleSwitch.Draw("Fireworks (night)", ref ShowFireworks);
        }

        private void DrawFooter()
        {
            ImGui.Separator();

            if (Button.Draw("Reset animation (R)", style: ButtonStyle.Primary, icon: "<"))
                ResetAnimationsRequested = true;

            if (Button.Draw("Reset all controls", style: ButtonStyle.Danger, icon: "x"))
                ResetAllRequested = true;

            ImGui.Separator();
            ImGui.TextWrapped("Keys: Space pause wheel | Up/Down or +/- wheel speed | R reset | D day/night | F1 hide panel | Esc quit");
        }

        private static void AnimationRow(string label, ref bool play, ref float speed)
        {
            ImGui.PushID(label);
            ToggleSwitch.Draw(label, ref play);
            Slider.Draw("speed", ref speed, 0f, 3f, defaultValue: 1f, format: "Speed x%.2f");
            ImGui.PopID();
        }

        /// <summary>يعيد السرعات إلى الأصل (مضاعف 1).</summary>
        public void RestoreAnimationDefaults()
        {
            SpeedWheel = SpeedClouds = SpeedFlag = SpeedBalloons = SpeedCarousel = SpeedLights = SpeedFireworks = 1f;
        }

        /// <summary>يعيد كل عناصر اللوحة إلى الوضع الأصلي (نهار، الكل يعمل ومرئي).</summary>
        public void RestoreAllDefaults()
        {
            RestoreAnimationDefaults();
            IsNight = false;
            PauseAll = false;
            PlayWheel = PlayClouds = PlayFlag = PlayBalloons = PlayCarousel = PlayLights = PlayFireworks = true;
            ShowWheel = ShowClouds = ShowFlag = ShowBalloons = ShowCarousel = ShowLights = ShowFireworks = true;
        }
    }
}
