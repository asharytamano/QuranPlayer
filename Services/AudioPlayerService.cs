using System;
using NAudio.Wave;

namespace QuranPlayer.Services
{
    public sealed class AudioPlayerService : IDisposable
    {
        public bool IsLoaded => _reader != null;

        private IWavePlayer? _output;
        private AudioFileReader? _reader;

        public bool IsPlaying { get; private set; }

        public TimeSpan Position => _reader?.CurrentTime ?? TimeSpan.Zero;
        public TimeSpan Duration => _reader?.TotalTime ?? TimeSpan.Zero;

        public float Volume
        {
            get => _reader?.Volume ?? 1f;
            set
            {
                if (_reader != null)
                    _reader.Volume = Math.Clamp(value, 0f, 1f);
            }
        }

        public void Load(string filePath)
        {
            DisposeInternal();

            _reader = new AudioFileReader(filePath);
            _output = new WaveOutEvent();
            _output.Init(_reader);
            IsPlaying = false;
        }

        public void Play()
        {
            if (_output == null) return;
            _output.Play();
            IsPlaying = true;
        }

        public void Pause()
        {
            if (_output == null) return;
            _output.Pause();
            IsPlaying = false;
        }

        public void Stop()
        {
            if (_output == null || _reader == null) return;
            _output.Stop();
            _reader.CurrentTime = TimeSpan.Zero;
            IsPlaying = false;
        }

        public void Seek(TimeSpan position)
        {
            if (_reader == null) return;

            if (position < TimeSpan.Zero)
                position = TimeSpan.Zero;
            else if (position > _reader.TotalTime)
                position = _reader.TotalTime;

            _reader.CurrentTime = position;
        }

        // 🔑 REQUIRED BY IDisposable
        public void Dispose()
        {
            DisposeInternal();
            GC.SuppressFinalize(this);
        }

        private void DisposeInternal()
        {
            _output?.Dispose();
            _reader?.Dispose();
            _output = null;
            _reader = null;
            IsPlaying = false;
        }
    }
}
