
using Animated_Park_Project.Objects;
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
        public const float WorldWidth = 1000f;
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
        private bool _isNight = false;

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
        }

        protected override void OnUpdateFrame(FrameEventArgs args)
        {
            base.OnUpdateFrame(args);

            if (KeyboardState.IsKeyDown(Keys.Escape))
                Close();

            // Pause and Resume
            if (KeyboardState.IsKeyPressed(Keys.Space))
                _ferrisWheel?.TogglePause();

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

            // Reset: سرعة العجلة وحركة العلم والبالونات والغيوم والكاروسيل
            if (KeyboardState.IsKeyPressed(Keys.R))
            {
                _ferrisWheel?.ResetSpeed();
                _flag?.Reset();
                _balloons?.Reset();
                _clouds?.Reset();
                _carousel?.Reset();
            }

            // Day / Night
            if (KeyboardState.IsKeyPressed(Keys.D))
                _isNight = !_isNight;

            float deltaTime = (float)args.Time;

            _clouds?.Update(deltaTime);
            _ferrisWheel?.Update(deltaTime);
            _festivalLights?.Update(deltaTime);
            _flag?.Update(deltaTime);
            _balloons?.Update(deltaTime);
            _carousel?.Update(deltaTime);
            _fireworks?.Update(deltaTime);
        }

        protected override void OnRenderFrame(FrameEventArgs args)
        {
            base.OnRenderFrame(args);

            GL.Clear(ClearBufferMask.ColorBufferBit);

            ShaderProgram shader = _shader!;
            shader.Use();

            // الترتيب من الخلف إلى الأمام
            _background?.Draw(shader, _isNight);
            _clouds?.Draw(shader, _isNight);

            _ferrisWheel?.DrawStructure(shader);
            if (_isNight)
                _festivalLights?.Draw(shader);
            _ferrisWheel?.DrawCabins(shader);

            _flag?.Draw(shader);
            _balloons?.Draw(shader);
            _carousel?.Draw(shader);

            if (_isNight)
                _fireworks?.Draw(shader);

            SwapBuffers();
        }

        protected override void OnResize(ResizeEventArgs e)
        {
            base.OnResize(e);
            UpdateViewport();
        }

        // يحافظ على نسبة 4:3 حتى لا تتحول الدائرة إلى قطع ناقص عند تغيير حجم النافذة
        private void UpdateViewport()
        {
            float scale = MathF.Min(ClientSize.X / WorldWidth, ClientSize.Y / WorldHeight);
            int width = (int)(WorldWidth * scale);
            int height = (int)(WorldHeight * scale);
            GL.Viewport((ClientSize.X - width) / 2, (ClientSize.Y - height) / 2, width, height);
        }

        // OnUnload يُستدعى وسياق OpenGL ما زال فعالاً، لذلك نحرر الموارد هنا
        protected override void OnUnload()
        {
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
 