using System.ComponentModel;
using System.Windows;

namespace LiteMD.Models
{
    public class TocItem : INotifyPropertyChanged
    {
        private string _title = string.Empty;
        private int _level;
        private string _anchor = string.Empty;

        public string Title
        {
            get => _title;
            set
            {
                if (_title != value)
                {
                    _title = value;
                    OnPropertyChanged();
                }
            }
        }

        public int Level
        {
            get => _level;
            set
            {
                if (_level != value)
                {
                    _level = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(FontSize));
                    OnPropertyChanged(nameof(Margin));
                }
            }
        }

        public string Anchor
        {
            get => _anchor;
            set
            {
                if (_anchor != value)
                {
                    _anchor = value;
                    OnPropertyChanged();
                }
            }
        }

        public double FontSize => Level switch
        {
            1 => 14,
            2 => 13,
            3 => 12,
            _ => 11
        };

        public Thickness Margin => new Thickness(Level * 12, 2, 0, 2);

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}