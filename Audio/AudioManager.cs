

using System;
using System.IO;
using NAudio.Wave;

namespace Animated_Park_Project.Audio
{
    public sealed class AudioManager : IDisposable
    {
        private WaveOutEvent? _musicOutput;
        private AudioFileReader? _musicReader;

        private WaveOutEvent? _fireworksOutput;
        private AudioFileReader? _fireworksReader;

        private bool _muted;
        private bool _disposed;

        public bool IsMuted => _muted;

        /// <summary>كتم/إلغاء كتم الموسيقى والمؤثرات. آمن للاستدعاء كل إطار (لا يفعل شيئاً إن لم تتغير الحالة).</summary>
        public void SetMuted(bool muted)
        {
            if (_muted == muted) return;
            _muted = muted;

            float volume = muted ? 0f : 1f;
            if (_musicReader != null) _musicReader.Volume = volume;
            if (_fireworksReader != null) _fireworksReader.Volume = volume;
        }

        public void PlayBackgroundMusic(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("Background music not found.", filePath);

            StopBackgroundMusic();

            _musicReader = new AudioFileReader(filePath) { Volume = _muted ? 0f : 1f };
            _musicOutput = new WaveOutEvent();

            _musicOutput.Init(_musicReader);

            // إعادة الموسيقى من البداية عند انتهائها
            _musicOutput.PlaybackStopped += (sender, e) =>
            {
                if (!_disposed && _musicReader != null)
                {
                    _musicReader.Position = 0;
                    _musicOutput?.Play();
                }
            };

            _musicOutput.Play();
        }

        public void PlayFireworksSound(string filePath)
        {
            // أثناء الكتم لا نشغّل المؤثر أصلاً
            if (_muted) return;

            if (!File.Exists(filePath))
                throw new FileNotFoundException("Fireworks sound not found.", filePath);

            _fireworksOutput?.Stop();
            _fireworksOutput?.Dispose();
            _fireworksReader?.Dispose();

            _fireworksReader = new AudioFileReader(filePath);
            _fireworksOutput = new WaveOutEvent();

            _fireworksOutput.Init(_fireworksReader);
            _fireworksOutput.Play();
        }

        public void StopBackgroundMusic()
        {
            _musicOutput?.Stop();
            _musicOutput?.Dispose();
            _musicReader?.Dispose();

            _musicOutput = null;
            _musicReader = null;
        }

        public void Dispose()
        {
            if (_disposed) return;

            _disposed = true;

            StopBackgroundMusic();

            _fireworksOutput?.Stop();
            _fireworksOutput?.Dispose();
            _fireworksReader?.Dispose();

            _fireworksOutput = null;
            _fireworksReader = null;
        }
    }
}
