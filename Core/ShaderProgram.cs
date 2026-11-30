using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Animated_Park_Project.Core
{
    /// <summary>
    /// يقرأ ملفي الشيدر، يترجمهما، يربطهما في برنامج واحد، ويمرر قيم الـ Uniforms.
    /// </summary>
    public sealed class ShaderProgram : IDisposable
    {
        private readonly int _handle;
        private readonly Dictionary<string, int> _uniforms = new();
        private bool _disposed;

        public ShaderProgram(string vertexPath, string fragmentPath)
        {
            int vertex = 0;
            int fragment = 0;
            try
            {
                vertex = Compile(ShaderType.VertexShader, vertexPath);
                fragment = Compile(ShaderType.FragmentShader, fragmentPath);
                _handle = Link(vertex, fragment);
            }
            finally
            {
                // بعد الربط لا نحتاج الشيدرات المنفردة (وحذف القيمة 0 يتجاهله OpenGL)
                GL.DeleteShader(vertex);
                GL.DeleteShader(fragment);
            }

            CacheUniformLocations();
        }

        private static int Compile(ShaderType type, string path)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException($"ملف الشيدر غير موجود: {path}", path);

            int shader = GL.CreateShader(type);
            GL.ShaderSource(shader, File.ReadAllText(path));
            GL.CompileShader(shader);

            GL.GetShader(shader, ShaderParameter.CompileStatus, out int ok);
            if (ok == 0)
            {
                string log = GL.GetShaderInfoLog(shader);
                GL.DeleteShader(shader);
                throw new InvalidOperationException($"{type} compile error in {path}:\n{log}");
            }
            return shader;
        }

        private static int Link(int vertex, int fragment)
        {
            int program = GL.CreateProgram();
            GL.AttachShader(program, vertex);
            GL.AttachShader(program, fragment);
            GL.LinkProgram(program);

            GL.GetProgram(program, GetProgramParameterName.LinkStatus, out int ok);
            string log = ok == 0 ? GL.GetProgramInfoLog(program) : string.Empty;

            GL.DetachShader(program, vertex);
            GL.DetachShader(program, fragment);

            if (ok == 0)
            {
                GL.DeleteProgram(program);
                throw new InvalidOperationException($"Shader link error:\n{log}");
            }
            return program;
        }

        // نخزن مواقع الـ Uniforms مرة واحدة بدلاً من الاستعلام عنها كل إطار
        private void CacheUniformLocations()
        {
            GL.GetProgram(_handle, GetProgramParameterName.ActiveUniforms, out int count);
            for (int i = 0; i < count; i++)
            {
                string name = GL.GetActiveUniform(_handle, i, out _, out _);
                _uniforms[name] = GL.GetUniformLocation(_handle, name);
            }
        }

        public void Use() => GL.UseProgram(_handle);

        public void SetMatrix4(string name, Matrix4 matrix)
        {
            Use();
            // transpose = false: مصفوفات OpenTK تصل بهذا الشكل جاهزة للترتيب
            // uProjection * uView * uModel * position داخل الشيدر
            GL.UniformMatrix4(Location(name), false, ref matrix);
        }

        public void SetFloat(string name, float value)
        {
            Use();
            GL.Uniform1(Location(name), value);
        }

        private int Location(string name) =>
            _uniforms.TryGetValue(name, out int location)
                ? location
                : throw new ArgumentException($"Uniform غير موجود أو غير مستخدم في الشيدر: {name}");

        public void Dispose()
        {
            if (_disposed) return;
            GL.DeleteProgram(_handle);
            _disposed = true;
        }
    }
}
