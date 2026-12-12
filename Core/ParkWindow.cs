

using Animated_Park_Project.Objects;
using Animated_Park_Project.UI;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Animated_Park_Project.Core
{
    /// <summary>نافذة العرض الرئيسية للمشروع.</summary>
    public sealed class ParkWindow : GameWindow
    {
        // أبعاد العالم المنطقي: كل إحداثيات الأشكال تُكتب بهذه الوحدات
        public const float WorldWidth = 800f;
        public const float WorldHeight = 600f;

        private ShaderProgram? _shader;
        private FerrisWheel? _ferrisWheel;
        private FestivalLights? _festivalLights;
        private Fireworks? _fireworks;
        private Background? _background;
        private Clouds? _clouds;
        private Flag? _flag;
        private Balloons? _balloons;
        private Carousel? _carousel;

        // طبقة الواجهة: منفصلة عن المشهد
        private ImGuiController? _imgui;
        private readonly ControlPanel _panel = new();

        public ParkWindow(GameWindowSettings gameSettings, NativeWindowSettings nativeSettings)
            : base(gameSettings, nativeSettings)
        {
        }

        protected override void OnLoad()
        {
            base.OnLoad();

            // لون الأشرطة الجانبية عند تغيير نسبة النافذة (السماء ترسمها Background)
            GL.ClearColor(0f, 0f, 0f, 1f);

            string shaderDir = Path.Combine(AppContext.BaseDirectory, "Shaders");
            _shader = new ShaderProgram(
                Path.Combine(shaderDir, "shader.vert"),
                Path.Combine(shaderDir, "shader.frag"));

            _shader.SetMatrix4("uProjection",
                Matrix4.CreateOrthographicOffCenter(0f, WorldWidth, 0f, WorldHeight, -1f, 1f));
            _shader.SetMatrix4("uView", Matrix4.Identity);

            UpdateViewport();

            _background = new Background();
            _clouds = new Clouds();
            _ferrisWheel = new FerrisWheel();
            _festivalLights = new FestivalLights();
            _flag = new Flag();
            _balloons = new Balloons();
            _carousel = new Carousel();
            _fireworks = new Fireworks();

            _imgui = new ImGuiController();
        }

        protected override void OnTextInput(TextInputEventArgs e)
        {
            base.OnTextInput(e);
            _imgui?.AddChar(e.Unicode);
        }

        protected override void OnUpdateFrame(FrameEventArgs args)
        {
            base.OnUpdateFrame(args);

            if (KeyboardState.IsKeyDown(Keys.Escape))
                Close();

            // لا نلتقط الاختصارات أثناء الكتابة داخل حقل في اللوحة
            bool typing = _imgui?.WantTextInput ?? false;

            if (!typing)
            {
                // Pause and Resume (العجلة)
                if (KeyboardState.IsKeyPressed(Keys.Space))
                    _panel.PlayWheel = !_panel.PlayWheel;

                // Increase Speed: سهم لأعلى أو +
                if (KeyboardState.IsKeyPressed(Keys.Up) ||
                    KeyboardState.IsKeyPressed(Keys.Equal) ||
                    KeyboardState.IsKeyPressed(Keys.KeyPadAdd))
                    _ferrisWheel?.IncreaseSpeed();

                // Decrease Speed: سهم لأسفل أو -
                if (KeyboardState.IsKeyPressed(Keys.Down) ||
                    KeyboardState.IsKeyPressed(Keys.Minus) ||
                    KeyboardState.IsKeyPressed(Keys.KeyPadSubtract))
                    _ferrisWheel?.DecreaseSpeed();

                if (KeyboardState.IsKeyPressed(Keys.R))
                    ResetAnimations();

                // إظهار/إخفاء اللوحة
                if (KeyboardState.IsKeyPressed(Keys.F1))
                    _panel.IsVisible = !_panel.IsVisible;

                // Day / Night
                if (KeyboardState.IsKeyPressed(Keys.D))
                    _panel.IsNight = !_panel.IsNight;
            }

            if (_panel.ResetAnimationsRequested)
            {
                _panel.ResetAnimationsRequested = false;
                ResetAnimations();
            }

            if (_panel.ResetAllRequested)
            {
                _panel.ResetAllRequested = false;
                ResetAnimations();
                _panel.RestoreAllDefaults();
            }

            float dt = (float)args.Time;

            _clouds?.Update(Step(dt, _panel.PlayClouds, _panel.SpeedClouds));
            _ferrisWheel?.Update(Step(dt, _panel.PlayWheel, _panel.SpeedWheel));
            _festivalLights?.Update(Step(dt, _panel.PlayLights, _panel.SpeedLights));
            _flag?.Update(Step(dt, _panel.PlayFlag, _panel.SpeedFlag));
            _balloons?.Update(Step(dt, _panel.PlayBalloons, _panel.SpeedBalloons));
            _carousel?.Update(Step(dt, _panel.PlayCarousel, _panel.SpeedCarousel));
            _fireworks?.Update(Step(dt, _panel.PlayFireworks, _panel.SpeedFireworks));
        }

        private float Step(float dt, bool play, float speed) =>
            (_panel.PauseAll || !play) ? 0f : dt * speed;

        private void ResetAnimations()
        {
            _ferrisWheel?.ResetSpeed();
            _flag?.Reset();
            _balloons?.Reset();
            _clouds?.Reset();
            _carousel?.Reset();
            _panel.RestoreAnimationDefaults();
        }

        protected override void OnRenderFrame(FrameEventArgs args)
        {
            base.OnRenderFrame(args);

            if (ClientSize.X <= 0 || ClientSize.Y <= 0)
                return;

            GL.Clear(ClearBufferMask.ColorBufferBit);

            // 1) بناء إطار الواجهة (يغيّر قيم اللوحة فقط)
            _imgui?.BeginFrame(this, (float)args.Time);
            _panel.Draw(ClientSize.X, ClientSize.Y);

            // 2) المشهد في منطقة العرض الخاصة به (يسار الشريط الجانبي)
            UpdateViewport();

            ShaderProgram shader = _shader!;
            shader.Use();

            bool night = _panel.IsNight;

            // الترتيب من الخلف إلى الأمام (كما كان)
            _background?.Draw(shader, night);

            if (_panel.ShowClouds)
                _clouds?.Draw(shader, night);

            if (_panel.ShowWheel)
                _ferrisWheel?.DrawStructure(shader);
            if (night && _panel.ShowLights)
                _festivalLights?.Draw(shader);
            if (_panel.ShowWheel)
                _ferrisWheel?.DrawCabins(shader);

            if (_panel.ShowFlag)
                _flag?.Draw(shader);
            if (_panel.ShowBalloons)
                _balloons?.Draw(shader);
            if (_panel.ShowCarousel)
                _carousel?.Draw(shader);

            if (night && _panel.ShowFireworks)
                _fireworks?.Draw(shader);

            // 3) الواجهة فوق كل شيء بمنفذ عرض كامل النافذة
            _imgui?.Render(ClientSize.X, ClientSize.Y);

            SwapBuffers();
        }

        protected override void OnResize(ResizeEventArgs e)
        {
            base.OnResize(e);
            UpdateViewport();
        }

        // يحافظ على نسبة 4:3 حتى لا تتحول الدائرة إلى قطع ناقص عند تغيير حجم النافذة.
        // المشهد يُوضع في المساحة المتبقية على يسار الشريط الجانبي، ولا يتغير شيء داخله.
        private void UpdateViewport()
        {
            int availableWidth = Math.Max(1, ClientSize.X - (int)_panel.ReservedWidth);
            int availableHeight = Math.Max(1, ClientSize.Y);

            float scale = MathF.Min(availableWidth / WorldWidth, availableHeight / WorldHeight);
            int width = Math.Max(1, (int)(WorldWidth * scale));
            int height = Math.Max(1, (int)(WorldHeight * scale));
            GL.Viewport((availableWidth - width) / 2, (availableHeight - height) / 2, width, height);
        }

        // OnUnload يُستدعى وسياق OpenGL ما زال فعالاً، لذلك نحرر الموارد هنا
        protected override void OnUnload()
        {
            _imgui?.Dispose();
            _fireworks?.Dispose();
            _carousel?.Dispose();
            _balloons?.Dispose();
            _flag?.Dispose();
            _festivalLights?.Dispose();
            _ferrisWheel?.Dispose();
            _clouds?.Dispose();
            _background?.Dispose();
            _shader?.Dispose();

            base.OnUnload();
        }
    }
}

