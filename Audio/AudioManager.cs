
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

        private bool _disposed;

        public void PlayBackgroundMusic(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("Background music not found.", filePath);

            StopBackgroundMusic();

            _musicReader = new AudioFileReader(filePath);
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
