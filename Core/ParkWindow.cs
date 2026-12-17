
using Animated_Park_Project.Objects;
//using Animated_Park_Project.UI;
using Animated_Park_Project.Audio;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Animated_Park_Project.Core
{
    /// <summary>
    /// Main rendering window for the Animated Park project.
    /// </summary>
    public sealed class ParkWindow : GameWindow
    {
        // Logical world dimensions
        public const float WorldWidth = 800f;
        public const float WorldHeight = 600f;

        private ShaderProgram? _shader;

        private FerrisWheel? _ferrisWheel;
        private FestivalLights? _festivalLights;
        private Fireworks? _fireworks;
        private SkyWelcomeMessage? _skyWelcomeMessage;

        private Background? _background;
        private Clouds? _clouds;
        private Flag? _flag;
        private Balloons? _balloons;
        private Carousel? _carousel;

        // ImGui control panel
        private ImGuiController? _imgui;
        private readonly ControlPanel _panel = new();

        // Audio system
        private AudioManager? _audio;

        public ParkWindow(
            GameWindowSettings gameSettings,
            NativeWindowSettings nativeSettings)
            : base(gameSettings, nativeSettings)
        {
        }

        protected override void OnLoad()
        {
            base.OnLoad();

            GL.ClearColor(0f, 0f, 0f, 1f);

            // Load shaders
            string shaderDir = Path.Combine(
                AppContext.BaseDirectory,
                "Shaders");

            _shader = new ShaderProgram(
                Path.Combine(shaderDir, "shader.vert"),
                Path.Combine(shaderDir, "shader.frag"));

            _shader.SetMatrix4(
                "uProjection",
                Matrix4.CreateOrthographicOffCenter(
                    0f, WorldWidth,
                    0f, WorldHeight,
                    -1f, 1f));

            _shader.SetMatrix4("uView", Matrix4.Identity);

            // Initialize scene objects
            _background = new Background();
            _clouds = new Clouds();
            _ferrisWheel = new FerrisWheel();
            _festivalLights = new FestivalLights();
            _flag = new Flag();
            _balloons = new Balloons();
            _carousel = new Carousel();
            _fireworks = new Fireworks();
            _skyWelcomeMessage = new SkyWelcomeMessage
            {
                ReplayOnNextBurst = true
            };

            // Initialize ImGui
            _imgui = new ImGuiController();

            // Initialize audio system
            _audio = new AudioManager();
            _audio.SetMuted(_panel.AudioMuted);

            // Play background music
            string soundsDir = Path.Combine(
                AppContext.BaseDirectory,
                "Sounds");

            string musicPath = Path.Combine(
                soundsDir,
                "background.wav");

            _audio.PlayBackgroundMusic(musicPath);

            // Play fireworks sound and trigger sky welcome message when a burst starts at night
            _fireworks.BurstStarted += () =>
            {
                if (_panel.IsNight)
                {
                    string fireworksPath = Path.Combine(
                        soundsDir,
                        "fireworks.wav");

                    _audio?.PlayFireworksSound(fireworksPath);
                    _skyWelcomeMessage?.Trigger();
                }
            };

            UpdateViewport();
        }

        protected override void OnTextInput(TextInputEventArgs e)
        {
            base.OnTextInput(e);

            // Forward keyboard text input to ImGui
            _imgui?.AddChar(e.Unicode);
        }

        protected override void OnUpdateFrame(FrameEventArgs args)
        {
            base.OnUpdateFrame(args);

            if (KeyboardState.IsKeyDown(Keys.Escape))
            {
                Close();
                return;
            }

            // Do not process shortcuts while typing in ImGui
            bool typing = _imgui?.WantTextInput ?? false;

            if (!typing)
            {
                // Pause / Resume Ferris Wheel
                if (KeyboardState.IsKeyPressed(Keys.Space))
                    _panel.PlayWheel = !_panel.PlayWheel;

                // Increase speed
                if (KeyboardState.IsKeyPressed(Keys.Up) ||
                    KeyboardState.IsKeyPressed(Keys.Equal) ||
                    KeyboardState.IsKeyPressed(Keys.KeyPadAdd))
                {
                    _ferrisWheel?.IncreaseSpeed();
                }

                // Decrease speed
                if (KeyboardState.IsKeyPressed(Keys.Down) ||
                    KeyboardState.IsKeyPressed(Keys.Minus) ||
                    KeyboardState.IsKeyPressed(Keys.KeyPadSubtract))
                {
                    _ferrisWheel?.DecreaseSpeed();
                }

                // Reset animations
                if (KeyboardState.IsKeyPressed(Keys.R))
                    ResetAnimations();

                // Show / Hide control panel
                if (KeyboardState.IsKeyPressed(Keys.F1))
                    _panel.Visible = !_panel.Visible;

                // Toggle Day / Night
                if (KeyboardState.IsKeyPressed(Keys.D))
                    _panel.IsNight = !_panel.IsNight;

                // Mute / Unmute audio
                if (KeyboardState.IsKeyPressed(Keys.M))
                    _panel.AudioMuted = !_panel.AudioMuted;
            }

            // Reset animations request from dashboard
            if (_panel.ResetAnimationsRequested)
            {
                _panel.ResetAnimationsRequested = false;
                ResetAnimations();
            }

            // Reset all settings
            if (_panel.ResetAllRequested)
            {
                _panel.ResetAllRequested = false;

                ResetAnimations();
                _panel.RestoreAllDefaults();
            }

            // Apply mute state from the panel (no-op when unchanged)
            _audio?.SetMuted(_panel.AudioMuted);

            float dt = (float)args.Time;

            // Update scene animations
            _clouds?.Update(
                Step(dt, _panel.PlayClouds, _panel.SpeedClouds));

            _ferrisWheel?.Update(
                Step(dt, _panel.PlayWheel, _panel.SpeedWheel));

            _festivalLights?.Update(
                Step(dt, _panel.PlayLights, _panel.SpeedLights));

            _flag?.Update(
                Step(dt, _panel.PlayFlag, _panel.SpeedFlag));

            _balloons?.Update(
                Step(dt, _panel.PlayBalloons, _panel.SpeedBalloons));

            _carousel?.Update(
                Step(dt, _panel.PlayCarousel, _panel.SpeedCarousel));

            float fireworksStep = Step(dt, _panel.PlayFireworks, _panel.SpeedFireworks);
            _fireworks?.Update(fireworksStep);
            _skyWelcomeMessage?.Update(fireworksStep);
        }

        private float Step(float dt, bool play, float speed)
        {
            return (_panel.PauseAll || !play)
                ? 0f
                : dt * speed;
        }

        private void ResetAnimations()
        {
            _ferrisWheel?.ResetSpeed();
            _flag?.Reset();
            _balloons?.Reset();
            _clouds?.Reset();
            _carousel?.Reset();
            _skyWelcomeMessage?.Reset();

            _panel.RestoreAnimationDefaults();
        }

        protected override void OnRenderFrame(FrameEventArgs args)
        {
            base.OnRenderFrame(args);

            if (ClientSize.X <= 0 || ClientSize.Y <= 0)
                return;

            GL.Clear(ClearBufferMask.ColorBufferBit);

            // 1. Draw ImGui interface
            _imgui?.BeginFrame(this, (float)args.Time);

            _panel.Draw(ClientSize.X, ClientSize.Y);

            // 2. Render park scene
            UpdateViewport();

            ShaderProgram shader = _shader!;

            shader.Use();

            bool night = _panel.IsNight;

            // Background
            _background?.Draw(shader, night);

            // Clouds
            if (_panel.ShowClouds)
                _clouds?.Draw(shader, night);

            // Ferris Wheel
            if (_panel.ShowWheel)
                _ferrisWheel?.DrawStructure(shader);

            // Festival lights (Ferris wheel)
            if (night && _panel.ShowLights)
                _festivalLights?.Draw(shader);

            if (_panel.ShowWheel)
                _ferrisWheel?.DrawCabins(shader);

            // Flag
            if (_panel.ShowFlag)
                _flag?.Draw(shader);

            // Balloons
            if (_panel.ShowBalloons)
                _balloons?.Draw(shader);

            // Carousel and its festival lights
            if (_panel.ShowCarousel)
            {
                _carousel?.Draw(shader);

                if (night && _panel.ShowLights)
                    _festivalLights?.DrawCarouselLights(shader);
            }

            // Fireworks and golden sky message
            if (night && _panel.ShowFireworks)
            {
                _fireworks?.Draw(shader);
                _skyWelcomeMessage?.Draw(shader);
            }

            // 3. Render ImGui over the scene
            _imgui?.Render(ClientSize.X, ClientSize.Y);

            SwapBuffers();
        }

        protected override void OnResize(ResizeEventArgs e)
        {
            base.OnResize(e);

            UpdateViewport();
        }

        // Maintain 4:3 aspect ratio
        // The scene remains on the left side of the control panel
        private void UpdateViewport()
        {
            int availableWidth = Math.Max(
                1,
                ClientSize.X - (int)_panel.CurrentWidth);

            int availableHeight = Math.Max(
                1,
                ClientSize.Y);

            float scale = MathF.Min(
                availableWidth / WorldWidth,
                availableHeight / WorldHeight);

            int width = Math.Max(
                1,
                (int)(WorldWidth * scale));

            int height = Math.Max(
                1,
                (int)(WorldHeight * scale));

            GL.Viewport(
                (availableWidth - width) / 2,
                (availableHeight - height) / 2,
                width,
                height);
        }

        protected override void OnUnload()
        {
            // Release ImGui resources
            _imgui?.Dispose();
            _imgui = null;

            // Stop and release audio resources
            _audio?.Dispose();
            _audio = null;

            // Release scene resources
            _skyWelcomeMessage?.Dispose();
            _skyWelcomeMessage = null;

            _fireworks?.Dispose();
            _fireworks = null;

            _carousel?.Dispose();
            _carousel = null;

            _balloons?.Dispose();
            _balloons = null;

            _flag?.Dispose();
            _flag = null;

            _festivalLights?.Dispose();
            _festivalLights = null;

            _ferrisWheel?.Dispose();
            _ferrisWheel = null;

            _clouds?.Dispose();
            _clouds = null;

            _background?.Dispose();
            _background = null;

            // Release shader resources
            _shader?.Dispose();
            _shader = null;

            base.OnUnload();
        }
    }
}