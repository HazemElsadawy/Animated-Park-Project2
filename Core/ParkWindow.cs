using Animated_Park_Project.Objects;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;
using Animated_Park_Project.Audio;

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
        private AudioManager? _audio;
        private bool _isNight = false;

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

            _festivalLights = new FestivalLights();

            _fireworks = new Fireworks();

            _audio = new AudioManager();

            _fireworks.BurstStarted += () =>
            {
                if (_isNight)
                {
                    string fireworksPath = Path.Combine(
                        AppContext.BaseDirectory,
                        "Sounds",
                        "fireworks.wav"
                    );

                    _audio?.PlayFireworksSound(fireworksPath);
                }
            };

            string soundsDir = Path.Combine(AppContext.BaseDirectory, "Sounds");

            string musicPath = Path.Combine(soundsDir, "background.wav");

            _audio.PlayBackgroundMusic(musicPath);

            UpdateViewport();
        }

        protected override void OnUpdateFrame(FrameEventArgs args)
        {
            base.OnUpdateFrame(args);

            if (KeyboardState.IsKeyDown(Keys.Escape))
                Close();

            // Pause and Resume
            if (KeyboardState.IsKeyPressed(Keys.Space))
                _ferrisWheel?.TogglePause();

            // Increase Speed
            if (KeyboardState.IsKeyPressed(Keys.Up))
                _ferrisWheel?.IncreaseSpeed();

            // Decrease Speed
            if (KeyboardState.IsKeyPressed(Keys.Down))
                _ferrisWheel?.DecreaseSpeed();

            // Reset Speed
            if (KeyboardState.IsKeyPressed(Keys.R))
                _ferrisWheel?.ResetSpeed();

            if (KeyboardState.IsKeyPressed(Keys.D))
            {
                _isNight = !_isNight;

                if (_isNight)
                {
                    GL.ClearColor(0.04f, 0.06f, 0.16f, 1f);
                }
                else
                {
                    GL.ClearColor(0.98f, 0.98f, 0.97f, 1f);
                }
            }

            _ferrisWheel?.Update((float)args.Time);

            _festivalLights?.Update((float)args.Time);

            _fireworks?.Update((float)args.Time);

        }

        protected override void OnRenderFrame(FrameEventArgs args)
        {
            base.OnRenderFrame(args);

            GL.Clear(ClearBufferMask.ColorBufferBit);

            ShaderProgram shader = _shader!;
            shader.Use();

            _ferrisWheel?.Draw(shader);

            if (_isNight)
            {
                _festivalLights?.Draw(shader);

                _fireworks?.Draw(shader);
            }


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
            // Stop and release audio resources
            _audio?.Dispose();
            _audio = null;

            _ferrisWheel?.Dispose();
            _shader?.Dispose();
            _festivalLights?.Dispose();
            _fireworks?.Dispose();

            base.OnUnload();
        }
    }
}
