using System.ComponentModel;

namespace LiteMD.Models
{
    public class ApplicationSettings : INotifyPropertyChanged
    {
        private bool _isDarkTheme;
        private int _fontSize = 14;
        private double _zoomLevel = 1.0;
        private bool _isTocVisible = true;
        private List<string> _recentFiles = new();

        public bool IsDarkTheme
        {
            get => _isDarkTheme;
            set
            {
                if (_isDarkTheme != value)
                {
                    _isDarkTheme = value;
                    OnPropertyChanged();
                }
            }
        }

        public int FontSize
        {
            get => _fontSize;
            set
            {
                if (_fontSize != value)
                {
                    _fontSize = value;
                    OnPropertyChanged();
                }
            }
        }

        public double ZoomLevel
        {
            get => _zoomLevel;
            set
            {
                if (Math.Abs(_zoomLevel - value) > 0.001)
                {
                    _zoomLevel = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(ZoomPercentage));
                }
            }
        }

        public string ZoomPercentage => $"{(int)(ZoomLevel * 100)}%";

        public bool IsTocVisible
        {
            get => _isTocVisible;
            set
            {
                if (_isTocVisible != value)
                {
                    _isTocVisible = value;
                    OnPropertyChanged();
                }
            }
        }

        public List<string> RecentFiles
        {
            get => _recentFiles;
            set
            {
                if (_recentFiles != value)
                {
                    _recentFiles = value;
                    OnPropertyChanged();
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}