
using System.Runtime.InteropServices;
using ImGuiNET;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;
using Vector2 = System.Numerics.Vector2;

namespace Animated_Park_Project.UI
{
    /// <summary>
    /// ربط ImGui.NET بـ OpenTK (OpenGL 3.3). طبقة واجهة منفصلة تماماً عن المشهد:
    /// تستخدم برنامج شيدر وVAO وبنافر خاصة بها، وتعيد حالة OpenGL كما وجدتها بعد الرسم.
    /// </summary>
    public sealed class ImGuiController : IDisposable
    {
        private int _vao, _vbo, _ebo, _program, _fontTexture;
        private int _vboSize, _eboSize;
        private int _locProjection, _locTexture;
        private bool _disposed;

        private static readonly (Keys Key, ImGuiKey ImKey)[] KeyMap =
        {
            (Keys.Tab, ImGuiKey.Tab), (Keys.Left, ImGuiKey.LeftArrow), (Keys.Right, ImGuiKey.RightArrow),
            (Keys.Home, ImGuiKey.Home), (Keys.End, ImGuiKey.End), (Keys.Delete, ImGuiKey.Delete),
            (Keys.Backspace, ImGuiKey.Backspace), (Keys.Enter, ImGuiKey.Enter),
            (Keys.KeyPadEnter, ImGuiKey.KeypadEnter), (Keys.A, ImGuiKey.A),
        };

        public bool WantCaptureMouse => ImGui.GetIO().WantCaptureMouse;
        public bool WantTextInput => ImGui.GetIO().WantTextInput;

        public ImGuiController()
        {
            ImGui.SetCurrentContext(ImGui.CreateContext());
            ImGuiIOPtr io = ImGui.GetIO();
            io.BackendFlags |= ImGuiBackendFlags.RendererHasVtxOffset;
            io.ConfigFlags |= ImGuiConfigFlags.NavEnableKeyboard;
            // .IniFilename = null; 

            io.Fonts.AddFontDefault();
            CreateDeviceResources();
            ImGui.StyleColorsDark();
        }

        private void CreateDeviceResources()
        {
            _vao = GL.GenVertexArray();
            _vbo = GL.GenBuffer();
            _ebo = GL.GenBuffer();

            const string vertex = @"#version 330 core
uniform mat4 projection_matrix;
layout(location = 0) in vec2 in_position;
layout(location = 1) in vec2 in_texCoord;
layout(location = 2) in vec4 in_color;
out vec4 color;
out vec2 texCoord;
void main()
{
    gl_Position = projection_matrix * vec4(in_position, 0, 1);
    color = in_color;
    texCoord = in_texCoord;
}";
            const string fragment = @"#version 330 core
uniform sampler2D in_fontTexture;
in vec4 color;
in vec2 texCoord;
out vec4 outputColor;
void main()
{
    outputColor = color * texture(in_fontTexture, texCoord);
}";
            int vs = Compile(ShaderType.VertexShader, vertex);
            int fs = Compile(ShaderType.FragmentShader, fragment);
            _program = GL.CreateProgram();
            GL.AttachShader(_program, vs);
            GL.AttachShader(_program, fs);
            GL.LinkProgram(_program);
            GL.GetProgram(_program, GetProgramParameterName.LinkStatus, out int ok);
            if (ok == 0)
                throw new InvalidOperationException("ImGui shader link error:\n" + GL.GetProgramInfoLog(_program));
            GL.DetachShader(_program, vs);
            GL.DetachShader(_program, fs);
            GL.DeleteShader(vs);
            GL.DeleteShader(fs);

            _locProjection = GL.GetUniformLocation(_program, "projection_matrix");
            _locTexture = GL.GetUniformLocation(_program, "in_fontTexture");

            GL.BindVertexArray(_vao);
            GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
            GL.BindBuffer(BufferTarget.ElementArrayBuffer, _ebo);
            int stride = Marshal.SizeOf<ImDrawVert>();
            GL.EnableVertexAttribArray(0);
            GL.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, stride, 0);
            GL.EnableVertexAttribArray(1);
            GL.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, stride, 8);
            GL.EnableVertexAttribArray(2);
            GL.VertexAttribPointer(2, 4, VertexAttribPointerType.UnsignedByte, true, stride, 16);
            GL.BindVertexArray(0);
            GL.BindBuffer(BufferTarget.ArrayBuffer, 0);

            // خريطة الخط
            ImGuiIOPtr io = ImGui.GetIO();
            io.Fonts.GetTexDataAsRGBA32(out IntPtr pixels, out int width, out int height, out _);
            _fontTexture = GL.GenTexture();
            GL.BindTexture(TextureTarget.Texture2D, _fontTexture);
            GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba, width, height, 0,
                PixelFormat.Rgba, PixelType.UnsignedByte, pixels);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Linear);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);
            GL.BindTexture(TextureTarget.Texture2D, 0);
            io.Fonts.SetTexID((IntPtr)_fontTexture);
            io.Fonts.ClearTexData();
        }

        private static int Compile(ShaderType type, string source)
        {
            int shader = GL.CreateShader(type);
            GL.ShaderSource(shader, source);
            GL.CompileShader(shader);
            GL.GetShader(shader, ShaderParameter.CompileStatus, out int ok);
            if (ok == 0)
                throw new InvalidOperationException($"ImGui {type} compile error:\n{GL.GetShaderInfoLog(shader)}");
            return shader;
        }

        public void AddChar(int unicode)
        {
            if (unicode > 0 && unicode < 0x10000)
                ImGui.GetIO().AddInputCharacter((uint)unicode);
        }

        /// <summary>تجهيز إطار ImGui جديد: الحجم والزمن والفأرة والمفاتيح.</summary>
        public void BeginFrame(GameWindow window, float deltaTime)
        {
            ImGuiIOPtr io = ImGui.GetIO();
            io.DisplaySize = new Vector2(window.ClientSize.X, window.ClientSize.Y);
            io.DisplayFramebufferScale = new Vector2(1f, 1f);
            io.DeltaTime = deltaTime > 0f ? deltaTime : 1f / 60f;

            var mouse = window.MouseState;
            io.AddMousePosEvent(mouse.Position.X, mouse.Position.Y);
            io.AddMouseButtonEvent(0, mouse.IsButtonDown(MouseButton.Left));
            io.AddMouseButtonEvent(1, mouse.IsButtonDown(MouseButton.Right));
            io.AddMouseButtonEvent(2, mouse.IsButtonDown(MouseButton.Middle));
            io.AddMouseWheelEvent(mouse.ScrollDelta.X, mouse.ScrollDelta.Y);

            var keyboard = window.KeyboardState;
            foreach (var (key, imKey) in KeyMap)
                io.AddKeyEvent(imKey, keyboard.IsKeyDown(key));
            io.AddKeyEvent(ImGuiKey.ModCtrl,
                keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl));
            io.AddKeyEvent(ImGuiKey.ModShift,
                keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift));

            ImGui.NewFrame();
        }

        /// <summary>يرسم واجهة ImGui فوق كل شيء ثم يعيد حالة OpenGL (Viewport يُضبط من الخارج).</summary>
        public void Render(int framebufferWidth, int framebufferHeight)
        {
            ImGui.Render();
            ImDrawDataPtr drawData = ImGui.GetDrawData();
            if (drawData.CmdListsCount == 0 || framebufferWidth <= 0 || framebufferHeight <= 0)
                return;

            GL.Viewport(0, 0, framebufferWidth, framebufferHeight);

            GL.Enable(EnableCap.Blend);
            GL.BlendEquation(BlendEquationMode.FuncAdd);
            GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
            GL.Disable(EnableCap.CullFace);
            GL.Disable(EnableCap.DepthTest);
            GL.Enable(EnableCap.ScissorTest);

            float l = drawData.DisplayPos.X, r = drawData.DisplayPos.X + drawData.DisplaySize.X;
            float t = drawData.DisplayPos.Y, b = drawData.DisplayPos.Y + drawData.DisplaySize.Y;
            float[] ortho =
            {
                2f / (r - l), 0f, 0f, 0f,
                0f, 2f / (t - b), 0f, 0f,
                0f, 0f, -1f, 0f,
                (r + l) / (l - r), (t + b) / (b - t), 0f, 1f,
            };

            GL.UseProgram(_program);
            GL.UniformMatrix4(_locProjection, 1, false, ortho);
            GL.Uniform1(_locTexture, 0);
            GL.BindVertexArray(_vao);
            GL.ActiveTexture(TextureUnit.Texture0);

            for (int n = 0; n < drawData.CmdListsCount; n++)
            {
                ImDrawListPtr cmdList = drawData.CmdLists[n];

                int vertexBytes = cmdList.VtxBuffer.Size * Marshal.SizeOf<ImDrawVert>();
                GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
                if (vertexBytes > _vboSize)
                {
                    _vboSize = (int)(vertexBytes * 1.5f);
                    GL.BufferData(BufferTarget.ArrayBuffer, _vboSize, IntPtr.Zero, BufferUsageHint.DynamicDraw);
                }
                GL.BufferSubData(BufferTarget.ArrayBuffer, IntPtr.Zero, vertexBytes, cmdList.VtxBuffer.Data);

                int indexBytes = cmdList.IdxBuffer.Size * sizeof(ushort);
                GL.BindBuffer(BufferTarget.ElementArrayBuffer, _ebo);
                if (indexBytes > _eboSize)
                {
                    _eboSize = (int)(indexBytes * 1.5f);
                    GL.BufferData(BufferTarget.ElementArrayBuffer, _eboSize, IntPtr.Zero, BufferUsageHint.DynamicDraw);
                }
                GL.BufferSubData(BufferTarget.ElementArrayBuffer, IntPtr.Zero, indexBytes, cmdList.IdxBuffer.Data);

                for (int i = 0; i < cmdList.CmdBuffer.Size; i++)
                {
                    ImDrawCmdPtr cmd = cmdList.CmdBuffer[i];
                    if (cmd.UserCallback != IntPtr.Zero)
                        throw new NotSupportedException("ImGui user callbacks غير مدعومة.");

                    GL.BindTexture(TextureTarget.Texture2D, (int)cmd.TextureId);

                    var clip = cmd.ClipRect;
                    GL.Scissor((int)clip.X, framebufferHeight - (int)clip.W,
                        (int)(clip.Z - clip.X), (int)(clip.W - clip.Y));

                    GL.DrawElementsBaseVertex(PrimitiveType.Triangles, (int)cmd.ElemCount,
                        DrawElementsType.UnsignedShort, (IntPtr)(cmd.IdxOffset * sizeof(ushort)),
                        unchecked((int)cmd.VtxOffset));
                }
            }

            // إعادة الحالة كما كانت قبل رسم الواجهة حتى لا يتأثر رسم المشهد
            GL.Disable(EnableCap.ScissorTest);
            GL.Disable(EnableCap.Blend);
            GL.BindTexture(TextureTarget.Texture2D, 0);
            GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
            GL.BindVertexArray(0);
            GL.UseProgram(0);
        }

        public void Dispose()
        {
            if (_disposed) return;
            GL.DeleteVertexArray(_vao);
            GL.DeleteBuffer(_vbo);
            GL.DeleteBuffer(_ebo);
            GL.DeleteTexture(_fontTexture);
            GL.DeleteProgram(_program);
            ImGui.DestroyContext();
            _disposed = true;
        }
    }
}
