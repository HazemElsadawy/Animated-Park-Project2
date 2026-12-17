
using System.Runtime.InteropServices;
using ImGuiNET;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;
using Vector2 = System.Numerics.Vector2;

namespace Animated_Park_Project.Core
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
            // ملاحظة: لا نلمس io.IniFilename (خاصية غير قابلة للإسناد في ImGui.NET)؛
            // نافذة اللوحة تستخدم NoSavedSettings فلا يُحفظ موضعها أو حجمها.

            LoadFonts(io);
            CreateDeviceResources();
            ApplyTheme();
        }

        /// <summary>خط الواجهة العادي (أول خط يُضاف يصبح الافتراضي).</summary>
        public ImFontPtr BodyFont { get; private set; }
        public ImFontPtr BoldFont { get; private set; }
        public ImFontPtr TitleFont { get; private set; }
        public ImFontPtr ButtonFont { get; private set; }

        private static string? FindFont(params string[] candidates)
        {
            foreach (string path in candidates)
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                    return path;
            }
            return null;
        }

        // يحاول تحميل خط نظام حديث (Segoe UI / DejaVu / Arial). إن لم يوجد يبقى الخط الافتراضي لـ ImGui.
        // يجب أن يتم قبل بناء نسيج الخط في CreateDeviceResources.
        private void LoadFonts(ImGuiIOPtr io)
        {
            string winFonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);

            string? regular = FindFont(
                Path.Combine(winFonts, "segoeui.ttf"),
                "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
                "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf",
                "/System/Library/Fonts/Supplemental/Arial.ttf");
            string? bold = FindFont(
                Path.Combine(winFonts, "segoeuib.ttf"),
                "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
                "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf",
                "/System/Library/Fonts/Supplemental/Arial Bold.ttf");

            if (regular == null)
            {
                // لا خطوط نظام: نستخدم خط ImGui الافتراضي (الأحجام الأكبر تُرسم بتكبير الخط الافتراضي)
                BodyFont = io.Fonts.AddFontDefault();
                BoldFont = BodyFont;
                TitleFont = BodyFont;
                ButtonFont = BodyFont;
                UiTheme.HasFonts = false;
            }
            else
            {
                // الأحجام مطابقة لثوابت UiTheme حتى يُرسم النص بحجمه الأصلي دون تمويه
                BodyFont = io.Fonts.AddFontFromFileTTF(regular, UiTheme.BodySize);
                BoldFont = bold != null ? io.Fonts.AddFontFromFileTTF(bold, UiTheme.HeaderSize) : BodyFont;
                TitleFont = bold != null ? io.Fonts.AddFontFromFileTTF(bold, UiTheme.TitleSize) : BodyFont;
                ButtonFont = bold != null ? io.Fonts.AddFontFromFileTTF(bold, UiTheme.ButtonSize) : BodyFont;
                UiTheme.HasFonts = true;
            }

            UiTheme.Body = BodyFont;
            UiTheme.Header = BoldFont;
            UiTheme.Title = TitleFont;
            UiTheme.ButtonFont = ButtonFont;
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

        /// <summary>
        /// الثيم الداكن الموحد: ألوان، حشوات، تباعد، تدوير. يُطبّق مرة واحدة على ImGuiStyle العام
        /// فلا تحتاج اللوحة إلى PushStyleColor/PushStyleVar في كل إطار.
        /// </summary>
        private static void ApplyTheme()
        {
            ImGui.StyleColorsDark();
            ImGuiStylePtr s = ImGui.GetStyle();

            s.WindowPadding = new Vector2(UiTheme.Pad, UiTheme.Pad);
            s.FramePadding = new Vector2(10f, 6f);
            s.ItemSpacing = new Vector2(10f, 10f);
            s.ItemInnerSpacing = new Vector2(6f, 6f);
            s.WindowBorderSize = 0f;
            s.ChildBorderSize = 0f;
            s.FrameBorderSize = 0f;
            s.WindowRounding = 0f;
            s.ChildRounding = UiTheme.CardRound;
            s.FrameRounding = 8f;
            s.PopupRounding = 8f;
            s.GrabRounding = 8f;
            s.ScrollbarSize = 10f;
            s.ScrollbarRounding = 5f;

            SetColor(s, ImGuiCol.WindowBg, UiTheme.Bg);
            SetColor(s, ImGuiCol.ChildBg, UiTheme.Card);
            SetColor(s, ImGuiCol.PopupBg, UiTheme.Card);
            SetColor(s, ImGuiCol.Border, UiTheme.CardBorder);
            SetColor(s, ImGuiCol.Text, UiTheme.Text);
            SetColor(s, ImGuiCol.TextDisabled, UiTheme.TextDim);
            SetColor(s, ImGuiCol.FrameBg, UiTheme.Row);
            SetColor(s, ImGuiCol.FrameBgHovered, UiTheme.RowBorder);
            SetColor(s, ImGuiCol.FrameBgActive, UiTheme.RowBorderHover);
            SetColor(s, ImGuiCol.Button, UiTheme.Off);
            SetColor(s, ImGuiCol.ButtonHovered, UiTheme.Mix(UiTheme.Off, UiTheme.White, 0.14f));
            SetColor(s, ImGuiCol.ButtonActive, UiTheme.Accent);
            SetColor(s, ImGuiCol.SliderGrab, UiTheme.Accent);
            SetColor(s, ImGuiCol.SliderGrabActive, UiTheme.AccentLight);
            SetColor(s, ImGuiCol.CheckMark, UiTheme.On);
            SetColor(s, ImGuiCol.Separator, UiTheme.Separator);
            SetColor(s, ImGuiCol.ScrollbarBg, 0u);
            SetColor(s, ImGuiCol.ScrollbarGrab, UiTheme.RowBorder);
            SetColor(s, ImGuiCol.ScrollbarGrabHovered, UiTheme.RowBorderHover);
            SetColor(s, ImGuiCol.ScrollbarGrabActive, UiTheme.Accent);
        }

        private static void SetColor(ImGuiStylePtr style, ImGuiCol slot, uint abgr)
        {
            style.Colors[(int)slot] = new System.Numerics.Vector4(
                (abgr & 0xFF) / 255f,
                ((abgr >> 8) & 0xFF) / 255f,
                ((abgr >> 16) & 0xFF) / 255f,
                ((abgr >> 24) & 0xFF) / 255f);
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
            UiTheme.HasFonts = false;
            ImGui.DestroyContext();
            _disposed = true;
        }
    }
}

namespace Animated_Park_Project.Core
{
    /// <summary>
    /// مصدر واحد للألوان والقياسات والخطوط لكل مكوّنات الواجهة (ControlPanel / Button / Slider / ToggleSwitch).
    /// الألوان بصيغة ImGui الرقمية (ABGR) لتُمرَّر مباشرة إلى ImDrawList.
    /// </summary>
    public static class UiTheme
    {
        // ---- أحجام الخطوط (بالبكسل) — الخطوط تُحمَّل بهذه الأحجام في ImGuiController
        public const float BodySize = 17f;
        public const float HeaderSize = 19f;
        public const float TitleSize = 24f;
        public const float ButtonSize = 20f;

        public static ImFontPtr Body, Header, Title, ButtonFont;
        public static bool HasFonts;

        // ---- قياسات
        public const float MinPanelWidth = 360f;
        public const float MaxPanelWidth = 460f;
        public const float Pad = 16f;
        public const float CardRound = 14f;
        public const float RowRound = 10f;
        public const float GlobalRowH = 52f;
        public const float AnimCardWideH = 64f;      // slider في نفس السطر (كما في المرجع)
        public const float AnimCardCompactH = 88f;   // slider أسفل الاسم عندما يضيق العرض
        public const float Gap = 8f;
        public const float Inner = 14f;
        public const float ToggleW = 46f, ToggleH = 26f;
        public const float MiniToggleW = 38f, MiniToggleH = 22f;

        public static uint Rgba(int r, int g, int b, int a = 255) =>
            unchecked((uint)((a << 24) | (b << 16) | (g << 8) | r));

        /// <summary>مزج لوني خطي بين لونين (t = 0..1).</summary>
        public static uint Mix(uint from, uint to, float t)
        {
            static int Ch(uint c, int shift) => (int)((c >> shift) & 0xFF);
            int r = (int)(Ch(from, 0) + (Ch(to, 0) - Ch(from, 0)) * t);
            int g = (int)(Ch(from, 8) + (Ch(to, 8) - Ch(from, 8)) * t);
            int b = (int)(Ch(from, 16) + (Ch(to, 16) - Ch(from, 16)) * t);
            return Rgba(r, g, b, Ch(from, 24));
        }

        /// <summary>نفس اللون بشفافية مختلفة (0..255).</summary>
        public static uint WithAlpha(uint c, int alpha) => (c & 0x00FFFFFFu) | ((uint)alpha << 24);

        /// <summary>ارتفاع السطر الفعلي للخط: الحجم المطلوب إن كانت الخطوط محمّلة وإلا حجم الخط الافتراضي.</summary>
        public static float FontPx(float size) => HasFonts ? size : ImGui.GetFontSize();

        public static float TextWidth(ImFontPtr font, string text)
        {
            if (!HasFonts)
                return ImGui.CalcTextSize(text).X;
            ImGui.PushFont(font);
            float w = ImGui.CalcTextSize(text).X;
            ImGui.PopFont();
            return w;
        }

        public static void DrawText(ImDrawListPtr dl, ImFontPtr font, float size, Vector2 pos, uint col, string text)
        {
            if (HasFonts)
                dl.AddText(font, size, pos, col, text);
            else
                dl.AddText(pos, col, text);
        }

        // ---- ألوان (هوية المرجع: كحلي داكن + أزرق + أخضر)
        public static readonly uint Bg = Rgba(12, 17, 29);
        public static readonly uint Card = Rgba(19, 27, 43);
        public static readonly uint CardBorder = Rgba(40, 56, 86);
        public static readonly uint SubCard = Rgba(15, 22, 36);
        public static readonly uint Row = Rgba(16, 23, 37);
        public static readonly uint RowBorder = Rgba(42, 58, 88);
        public static readonly uint RowBorderHover = Rgba(80, 112, 168);
        public static readonly uint Separator = Rgba(36, 50, 76);
        public static readonly uint IconTile = Rgba(11, 16, 27);

        public static readonly uint Text = Rgba(241, 245, 251);
        public static readonly uint TextDim = Rgba(160, 174, 197);

        public static readonly uint Accent = Rgba(30, 144, 255);
        public static readonly uint AccentLight = Rgba(92, 176, 255);
        public static readonly uint ButtonBlue = Rgba(16, 122, 228);
        public static readonly uint ButtonRed = Rgba(238, 66, 72);
        public static readonly uint On = Rgba(34, 204, 96);
        public static readonly uint Off = Rgba(62, 72, 92);
        public static readonly uint Knob = Rgba(255, 255, 255);
        public static readonly uint Track = Rgba(40, 53, 78);
        public static readonly uint White = Rgba(255, 255, 255);
        public static readonly uint Black = Rgba(0, 0, 0);
    }
}
