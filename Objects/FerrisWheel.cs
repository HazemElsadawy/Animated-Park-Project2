using Animated_Park_Project.Core;
using OpenTK.Mathematics;

namespace Animated_Park_Project.Objects
{
    /// <summary>Assembles and animates the Ferris wheel base and rim.</summary>
    public sealed class FerrisWheel : IDisposable
    {
        internal const float CenterX = 400f;
        internal const float CenterY = 393f;
        internal const float WheelRadius = 165f;

        private readonly FerrisWheel_Base _base;
        private readonly FerrisWheel_Rim _rim;
        private bool _disposed;
        private bool _isPaused;

        public FerrisWheel()
        {
            _base = new FerrisWheel_Base();
            _rim = new FerrisWheel_Rim();
        }
        public void IncreaseSpeed()
        {
            _rim.IncreaseSpeed();
        }

        public void DecreaseSpeed()
        {
            _rim.DecreaseSpeed();
        }

        public void ResetSpeed()
        {
            _rim.ResetSpeed();
        }

        public void Update(float deltaTime)
        {
            if (!_isPaused)
            {
                _rim.Update(deltaTime);
            }
        }
        public void TogglePause()
        {
            _isPaused = !_isPaused;
        }

        public void Draw(ShaderProgram shader)
        {
            _base.DrawSupports(shader);
            _base.DrawPlatform(shader);
            _rim.DrawFrame(shader);
            _rim.DrawCabinsAndHub(shader);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _rim.Dispose();
            _base.Dispose();
            _disposed = true;
        }
    }
}
