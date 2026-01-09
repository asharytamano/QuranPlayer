using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows.Threading;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using QuranPlayer.Helpers;
using QuranPlayer.Services;
using QuranPlayer.Models;

namespace QuranPlayer.ViewModels
{
    public sealed class MainViewModel : INotifyPropertyChanged, IDisposable
    {
        // ===== Fields =====
        private readonly AudioPlayerService _player = new();
        private readonly SurahIndexService _indexService = new();

        private string _audioBasePath = "";
        private string? _currentFile;

        private readonly DispatcherTimer _timer;
        private bool _isUserDragging;
        private double _seekValue;

        // ===== Constructor =====
        public MainViewModel()
        {
            // Commands
            _playCmd = new RelayCommand(Play, CanPlay);
            _pauseCmd = new RelayCommand(Pause, CanPause);
            _stopCmd = new RelayCommand(Stop, CanStop);
            _toggleMuteCmd = new RelayCommand(() => IsMuted = !IsMuted);

            PlayCommand = _playCmd;
            PauseCommand = _pauseCmd;
            StopCommand = _stopCmd;
            ToggleMuteCommand = _toggleMuteCmd;

            // Timer to update seek/time while playing
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            _timer.Tick += (_, _) =>
            {
                if (!_player.IsLoaded) return;
                if (_player.Duration.TotalSeconds <= 0) return;
                if (_isUserDragging) return;

                _seekValue = _player.Position.TotalSeconds;

                OnPropertyChanged(nameof(SeekValue));
                OnPropertyChanged(nameof(SeekMaximum));
                OnPropertyChanged(nameof(ElapsedTime));
                OnPropertyChanged(nameof(RemainingTime));
            };
            _timer.Start();

            // Initialize data (avoid running in designer)
            if (!DesignerProperties.GetIsInDesignMode(new DependencyObject()))
            {
                LoadSurahIndex();
                UpdateNowPlayingDisplay();

                // Initialize player volume from slider (explicit float cast)
                _player.Volume = (float)(_volume / 100.0);
            }
        }

        // ===== Surah index & selection =====
        private void LoadSurahIndex()
        {
            var idx = _indexService.LoadFromOutputFolder();

            _audioBasePath = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                idx.AudioBasePath.Replace("/", Path.DirectorySeparatorChar.ToString())
                                 .Replace("\\", Path.DirectorySeparatorChar.ToString()));

            Surahs.Clear();
            foreach (var s in idx.Surahs.OrderBy(x => x.Surah))
                Surahs.Add(s);
        }

        public ObservableCollection<SurahAudioItem> Surahs { get; } = new();

        private SurahAudioItem? _selectedSurah;
        public SurahAudioItem? SelectedSurah
        {
            get => _selectedSurah;
            set
            {
                _selectedSurah = value;
                OnPropertyChanged();
                UpdateNowPlayingDisplay();

                if (_selectedSurah != null)
                    LoadAndAutoplay(_selectedSurah.File);
            }
        }

        // ===== Friendly "Now Playing" display =====
        private string _nowPlayingDisplay = "Click a Surah to start playing.";
        public string NowPlayingDisplay
        {
            get => _nowPlayingDisplay;
            private set
            {
                if (_nowPlayingDisplay == value) return;
                _nowPlayingDisplay = value;
                OnPropertyChanged();
            }
        }

        private void UpdateNowPlayingDisplay()
        {
            if (SelectedSurah == null)
            {
                NowPlayingDisplay = "Click a Surah to start playing.";
                return;
            }

            NowPlayingDisplay = $"Now Playing: {SelectedSurah.Surah} — {SelectedSurah.Name} ({SelectedSurah.Meaning})";
        }

        // ===== Seek & time =====
        public double SeekValue
        {
            get => _seekValue;
            set
            {
                _seekValue = value;
                OnPropertyChanged();

                if (_isUserDragging)
                {
                    OnPropertyChanged(nameof(ElapsedTime));
                    OnPropertyChanged(nameof(RemainingTime));
                }
            }
        }

        public double SeekMaximum => _player.Duration.TotalSeconds;
        public string ElapsedTime => FormatTime(_player.Position);
        public string RemainingTime => "-" + FormatTime(_player.Duration - _player.Position);

        public void BeginSeek() => _isUserDragging = true;

        public void EndSeek()
        {
            _isUserDragging = false;
            _player.Seek(TimeSpan.FromSeconds(_seekValue));
            OnPropertyChanged(nameof(ElapsedTime));
            OnPropertyChanged(nameof(RemainingTime));
        }

        // ===== Playback control =====
        public bool IsPlaying => _player.IsPlaying;

        public void LoadAndAutoplay(string fileName)
        {
            if (string.IsNullOrWhiteSpace(_audioBasePath))
                _audioBasePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Audio");

            var fullPath = Path.Combine(_audioBasePath, fileName);

            if (!File.Exists(fullPath))
                throw new FileNotFoundException($"Audio file not found: {fullPath}");

            _player.Load(fullPath);
            _currentFile = fullPath;

            _player.Play();

            _seekValue = 0;
            OnPropertyChanged(nameof(IsPlaying));
            OnPropertyChanged(nameof(SeekMaximum));
            OnPropertyChanged(nameof(SeekValue));
            OnPropertyChanged(nameof(ElapsedTime));
            OnPropertyChanged(nameof(RemainingTime));
            RefreshButtons();
        }

        private void Play()
        {
            if (_currentFile == null) return;
            _player.Play();
            OnPropertyChanged(nameof(IsPlaying));
            RefreshButtons();
        }

        private void Pause()
        {
            _player.Pause();
            OnPropertyChanged(nameof(IsPlaying));
            RefreshButtons();
        }

        private void Stop()
        {
            _player.Stop();
            _seekValue = 0;

            OnPropertyChanged(nameof(IsPlaying));
            OnPropertyChanged(nameof(SeekValue));
            OnPropertyChanged(nameof(ElapsedTime));
            OnPropertyChanged(nameof(RemainingTime));
            RefreshButtons();
        }

        private bool CanPlay() => _currentFile != null && !_player.IsPlaying;
        private bool CanPause() => _currentFile != null && _player.IsPlaying;
        private bool CanStop() => _currentFile != null;

        private void RefreshButtons()
        {
            _playCmd.RaiseCanExecuteChanged();
            _pauseCmd.RaiseCanExecuteChanged();
            _stopCmd.RaiseCanExecuteChanged();
        }

        // ===== Volume + mute (explicit float casts) =====
        private double _volume = 80; // UI scale 0–100
        private bool _isMuted;

        public double Volume
        {
            get => _volume;
            set
            {
                var clamped = Clamp(value, 0.0, 100.0);
                if (Math.Abs(_volume - clamped) < 0.001) return;
                _volume = clamped;
                OnPropertyChanged();

                var linear = _isMuted ? 0.0 : (_volume / 100.0);
                _player.Volume = (float)linear; // explicit cast to float
            }
        }

        public bool IsMuted
        {
            get => _isMuted;
            set
            {
                if (_isMuted == value) return;
                _isMuted = value;
                OnPropertyChanged();

                var linear = _isMuted ? 0.0 : (_volume / 100.0);
                _player.Volume = (float)linear; // explicit cast to float
            }
        }

        public ICommand ToggleMuteCommand { get; }
        private readonly RelayCommand _toggleMuteCmd;

        // ===== Commands =====
        public ICommand PlayCommand { get; }
        public ICommand PauseCommand { get; }
        public ICommand StopCommand { get; }

        private readonly RelayCommand _playCmd;
        private readonly RelayCommand _pauseCmd;
        private readonly RelayCommand _stopCmd;

        // ===== Utilities =====
        private static string FormatTime(TimeSpan time)
        {
            if (time < TimeSpan.Zero) time = TimeSpan.Zero;
            return time.Hours > 0 ? time.ToString(@"h\:mm\:ss") : time.ToString(@"mm\:ss");
        }

        private static double Clamp(double value, double min, double max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        // ===== IDisposable =====
        public void Dispose()
        {
            _timer.Stop();
            _player.Dispose();
        }

        // ===== INotifyPropertyChanged =====
        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
