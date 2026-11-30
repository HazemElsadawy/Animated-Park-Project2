using Animated_Park_Project.Objects;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Animated_Park_Project.Core
{
    /// <summary>
    /// النافذة ومحرك العرض. لإضافة عنصر جديد استدعِ AddShape داخل OnLoad.
    /// </summary>
    public sealed class ParkWindow : GameWindow
    {
        // أبعاد العالم المنطقي: كل إحداثيات الأشكال تُكتب بهذه الوحدات
        public const float WorldWidth = 800f;
        public const float WorldHeight = 600f;

        private readonly List<(Mesh Mesh, Matrix4 Model)> _objects = new();
        private ShaderProgram? _shader;

        public ParkWindow(GameWindowSettings gameSettings, NativeWindowSettings nativeSettings)
            : base(gameSettings, nativeSettings)
        {
        }

        protected override void OnLoad()
        {
            base.OnLoad();

            GL.ClearColor(0.10f, 0.12f, 0.16f, 1.0f);

            string shaderDir = Path.Combine(AppContext.BaseDirectory, "Shaders");
            _shader = new ShaderProgram(
                Path.Combine(shaderDir, "shader.vert"),
                Path.Combine(shaderDir, "shader.frag"));

            _shader.SetMatrix4("uProjection",
                Matrix4.CreateOrthographicOffCenter(0f, WorldWidth, 0f, WorldHeight, -1f, 1f));
            _shader.SetMatrix4("uView", Matrix4.Identity);

            foreach (ShapeData shape in ColorTestScene.Create())
                AddShape(shape);

            UpdateViewport();
        }

        private void AddShape(ShapeData shape, Matrix4? model = null)
        {
            _objects.Add((new Mesh(shape), model ?? Matrix4.Identity));
        }

        protected override void OnUpdateFrame(FrameEventArgs args)
        {
            base.OnUpdateFrame(args);

            if (KeyboardState.IsKeyDown(Keys.Escape))
                Close();
        }

        protected override void OnRenderFrame(FrameEventArgs args)
        {
            base.OnRenderFrame(args);

            GL.Clear(ClearBufferMask.ColorBufferBit);

            ShaderProgram shader = _shader!;
            shader.Use();

            // الترتيب مهم: ما يُرسم لاحقاً يظهر فوق ما قبله
            foreach (var (mesh, model) in _objects)
            {
                shader.SetMatrix4("uModel", model);
                mesh.Draw();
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
            foreach (var (mesh, _) in _objects)
                mesh.Dispose();
            _objects.Clear();

            _shader?.Dispose();

            base.OnUnload();
        }
    }
}
