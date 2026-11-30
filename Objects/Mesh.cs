using OpenTK.Graphics.OpenGL4;

namespace Animated_Park_Project.Objects
{
    /// <summary>
    /// يرفع بيانات شكل (ShapeData) إلى كرت الشاشة عبر VAO/VBO/EBO ثم يرسمه.
    /// </summary>
    public sealed class Mesh : IDisposable
    {
        private readonly int _vao;
        private readonly int _vbo;
        private readonly int _ebo;
        private readonly int _indexCount;
        private readonly PrimitiveType _drawMode;
        private bool _disposed;

        public Mesh(ShapeData data)
        {
            _indexCount = data.Indices.Length;
            _drawMode = data.DrawMode;

            _vao = GL.GenVertexArray();
            _vbo = GL.GenBuffer();
            _ebo = GL.GenBuffer();

            GL.BindVertexArray(_vao);

            GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
            GL.BufferData(BufferTarget.ArrayBuffer, data.Vertices.Length * sizeof(float),
                          data.Vertices, BufferUsageHint.StaticDraw);

            // ربط الـ EBO يُحفظ داخل الـ VAO المربوط حالياً
            GL.BindBuffer(BufferTarget.ElementArrayBuffer, _ebo);
            GL.BufferData(BufferTarget.ElementArrayBuffer, data.Indices.Length * sizeof(uint),
                          data.Indices, BufferUsageHint.StaticDraw);

            int stride = Shapes.FloatsPerVertex * sizeof(float);

            // location 0 = الموضع (x, y, z)
            GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, stride, 0);
            GL.EnableVertexAttribArray(0);

            // location 1 = اللون (r, g, b) ويبدأ بعد 3 أعداد
            GL.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, stride, 3 * sizeof(float));
            GL.EnableVertexAttribArray(1);

            // نفك الـ VAO أولاً حتى لا يتغير الـ EBO المحفوظ فيه
            GL.BindVertexArray(0);
        }

        public void Draw()
        {
            GL.BindVertexArray(_vao);
            GL.DrawElements(_drawMode, _indexCount, DrawElementsType.UnsignedInt, 0);
        }

        public void Dispose()
        {
            if (_disposed) return;
            GL.DeleteVertexArray(_vao);
            GL.DeleteBuffer(_vbo);
            GL.DeleteBuffer(_ebo);
            _disposed = true;
        }
    }
}
