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
        public const float WorldWidth = 800f;
        public const float WorldHeight = 600f;

        private ShaderProgram? _shader;
        private FerrisWheel? _ferrisWheel;
        private Carousel? _carousel;
        private ParkEnvironment? _environment;

        public ParkWindow(GameWindowSettings gameSettings, NativeWindowSettings nativeSettings)
            : base(gameSettings, nativeSettings)
        {
        }

        protected override void OnLoad()
        {
            base.OnLoad();

            GL.ClearColor(0.98f, 0.98f, 0.97f, 1.0f);

            string shaderDir = Path.Combine(AppContext.BaseDirectory, "Shaders");
            _shader = new ShaderProgram(
                Path.Combine(shaderDir, "shader.vert"),
                Path.Combine(shaderDir, "shader.frag"));

            _shader.SetMatrix4("uProjection",
                Matrix4.CreateOrthographicOffCenter(0f, WorldWidth, 0f, WorldHeight, -1f, 1f));
            _shader.SetMatrix4("uView", Matrix4.Identity);

            _ferrisWheel = new FerrisWheel();
            _carousel = new Carousel();
            _environment = new ParkEnvironment();

            UpdateViewport();
        }

        protected override void OnUpdateFrame(FrameEventArgs args)
        {
            base.OnUpdateFrame(args);

            if (KeyboardState.IsKeyDown(Keys.Escape))
                Close();

            _ferrisWheel?.Update((float)args.Time);
            _carousel?.Update((float)args.Time);
            _environment?.Update((float)args.Time);
        }

        protected override void OnRenderFrame(FrameEventArgs args)
        {
            base.OnRenderFrame(args);

            GL.Clear(ClearBufferMask.ColorBufferBit);

            ShaderProgram shader = _shader!;
            shader.Use();

            _environment?.Draw(shader);
            _ferrisWheel?.Draw(shader);
            _carousel?.Draw(shader);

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
            _ferrisWheel?.Dispose();
            _carousel?.Dispose();
            _environment?.Dispose();

            _shader?.Dispose();

            base.OnUnload();
        }
    }
}