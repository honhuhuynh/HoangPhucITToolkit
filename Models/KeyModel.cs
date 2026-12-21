using Prism.Mvvm;
using System.Windows.Input;

namespace HoangPhucITToolkit.Models
{
    public enum KeyTestState
    {
        Untested,
        Pressing,
        Tested
    }

    public class KeyModel : BindableBase
    {
        public Key KeyCode { get; set; }
        public string KeyId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string? SubDisplayName { get; set; }
        public double Width { get; set; } = 42;
        public double Height { get; set; } = 42;
        public double LeftMargin { get; set; } = 2;
        public System.Windows.Thickness KeyMargin => new System.Windows.Thickness(LeftMargin, 2, 2, 2);
        
        public int RowIndex { get; set; } = 0;
        public bool IsGamerKey { get; set; } = false;
        public bool IsRightSide { get; set; } = false;
        public string ThemeColor { get; set; } = "#10B981";

        private KeyTestState _state = KeyTestState.Untested;
        public KeyTestState State
        {
            get => _state;
            set
            {
                if (SetProperty(ref _state, value))
                {
                    RaisePropertyChanged(nameof(IsPressing));
                    RaisePropertyChanged(nameof(IsTested));
                }
            }
        }

        public bool IsPressing => State == KeyTestState.Pressing;
        public bool IsTested => State == KeyTestState.Tested;

        private int _hitCount = 0;
        public int HitCount
        {
            get => _hitCount;
            set => SetProperty(ref _hitCount, value);
        }

        private string _backgroundColor = "#1E293B";
        public string BackgroundColor
        {
            get => _backgroundColor;
            set => SetProperty(ref _backgroundColor, value);
        }

        private string _foregroundColor = "#F8FAFC";
        public string ForegroundColor
        {
            get => _foregroundColor;
            set => SetProperty(ref _foregroundColor, value);
        }

        private string _borderColor = "#334155";
        public string BorderColor
        {
            get => _borderColor;
            set => SetProperty(ref _borderColor, value);
        }
    }

    public class KeyboardThemePreset
    {
        public string ThemeId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string UntestedBg { get; set; } = "#1E293B";
        public string PressingBg { get; set; } = "#F59E0B";
        public string TestedBg { get; set; } = "#10B981";
        public string GlowColor { get; set; } = "#00F5FF";
        public string TextColor { get; set; } = "#FFFFFF";
        public string BoardBg { get; set; } = "#0F172A";
        public List<string> RowColors { get; set; } = new();
        public List<string> PreviewColors { get; set; } = new();
    }
}

