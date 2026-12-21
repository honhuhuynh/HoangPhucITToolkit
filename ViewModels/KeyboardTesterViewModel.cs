using HoangPhucITToolkit.Models;
using HoangPhucITToolkit.Services.Interfaces;
using Prism.Commands;
using Prism.Mvvm;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;

namespace HoangPhucITToolkit.ViewModels
{
    public class KeyboardTesterViewModel : BindableBase
    {
        private readonly IKeyboardTesterService _keyboardService;
        private readonly Dictionary<Key, List<KeyModel>> _keyMap = new();

        public ObservableCollection<ObservableCollection<KeyModel>> MainClusterRows { get; } = new();
        public ObservableCollection<ObservableCollection<KeyModel>> NavClusterRows { get; } = new();
        public ObservableCollection<ObservableCollection<KeyModel>> NumpadClusterRows { get; } = new();
        public ObservableCollection<KeyboardThemePreset> Themes { get; } = new();

        private string _detectedKeyboard = "Đang phát hiện...";
        public string DetectedKeyboard
        {
            get => _detectedKeyboard;
            set => SetProperty(ref _detectedKeyboard, value);
        }

        private int _testedCount = 0;
        public int TestedCount
        {
            get => _testedCount;
            set
            {
                if (SetProperty(ref _testedCount, value))
                {
                    RaisePropertyChanged(nameof(ProgressPercentage));
                }
            }
        }

        public int TotalKeys => 104;
        public double ProgressPercentage => TotalKeys > 0 ? (double)TestedCount / TotalKeys * 100 : 0;

        private long _totalHits = 0;
        public long TotalHits
        {
            get => _totalHits;
            set => SetProperty(ref _totalHits, value);
        }

        private string _lastKeyName = "Chưa có";
        public string LastKeyName
        {
            get => _lastKeyName;
            set => SetProperty(ref _lastKeyName, value);
        }

        private string _lastKeyCode = "--";
        public string LastKeyCode
        {
            get => _lastKeyCode;
            set => SetProperty(ref _lastKeyCode, value);
        }

        private string _lastKeyState = "Chờ tín hiệu";
        public string LastKeyState
        {
            get => _lastKeyState;
            set => SetProperty(ref _lastKeyState, value);
        }

        private bool _isSoundEnabled = true;
        public bool IsSoundEnabled
        {
            get => _isSoundEnabled;
            set => SetProperty(ref _isSoundEnabled, value);
        }

        private bool _isFullLedMode = true;
        public bool IsFullLedMode
        {
            get => _isFullLedMode;
            set
            {
                if (SetProperty(ref _isFullLedMode, value))
                {
                    RefreshKeyVisuals();
                }
            }
        }

        private KeyboardThemePreset? _selectedTheme;
        public KeyboardThemePreset? SelectedTheme
        {
            get => _selectedTheme;
            set
            {
                if (SetProperty(ref _selectedTheme, value) && value != null)
                {
                    ApplyTheme(value);
                }
            }
        }

        private string _untestedColor = "#1E293B";
        public string UntestedColor
        {
            get => _untestedColor;
            set
            {
                if (SetProperty(ref _untestedColor, value))
                {
                    RefreshKeyVisuals();
                }
            }
        }

        private string _pressingColor = "#FBBF24";
        public string PressingColor
        {
            get => _pressingColor;
            set
            {
                if (SetProperty(ref _pressingColor, value))
                {
                    RefreshKeyVisuals();
                }
            }
        }

        private string _testedColor = "#10B981";
        public string TestedColor
        {
            get => _testedColor;
            set
            {
                if (SetProperty(ref _testedColor, value))
                {
                    RefreshKeyVisuals();
                }
            }
        }

        private string _glowColor = "#EC4899";
        public string GlowColor
        {
            get => _glowColor;
            set
            {
                if (SetProperty(ref _glowColor, value))
                {
                    RaisePropertyChanged(nameof(GlowMediaColor));
                    RefreshKeyVisuals();
                }
            }
        }

        public System.Windows.Media.Color GlowMediaColor
        {
            get
            {
                try
                {
                    return (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(_glowColor);
                }
                catch
                {
                    return System.Windows.Media.Color.FromRgb(236, 72, 153);
                }
            }
        }

        private string _boardBackground = "#0F172A";
        public string BoardBackground
        {
            get => _boardBackground;
            set => SetProperty(ref _boardBackground, value);
        }

        public DelegateCommand ResetTestCommand { get; }
        public DelegateCommand ToggleSoundCommand { get; }
        public DelegateCommand ToggleLedModeCommand { get; }
        public DelegateCommand<KeyboardThemePreset> SelectThemeCommand { get; }
        public DelegateCommand<string> SetPressingColorCommand { get; }
        public DelegateCommand<string> SetTestedColorCommand { get; }
        public DelegateCommand<string> SetGlowColorCommand { get; }

        public KeyboardTesterViewModel(IKeyboardTesterService keyboardService)
        {
            _keyboardService = keyboardService;

            ResetTestCommand = new DelegateCommand(ResetTest);
            ToggleSoundCommand = new DelegateCommand(() => IsSoundEnabled = !IsSoundEnabled);
            ToggleLedModeCommand = new DelegateCommand(() => IsFullLedMode = !IsFullLedMode);
            SelectThemeCommand = new DelegateCommand<KeyboardThemePreset>(theme =>
            {
                if (theme != null)
                {
                    SelectedTheme = theme;
                }
            });
            SetPressingColorCommand = new DelegateCommand<string>(color =>
            {
                if (!string.IsNullOrEmpty(color))
                {
                    PressingColor = color;
                }
            });
            SetTestedColorCommand = new DelegateCommand<string>(color =>
            {
                if (!string.IsNullOrEmpty(color))
                {
                    TestedColor = color;
                    foreach (var list in _keyMap.Values)
                    {
                        foreach (var k in list)
                        {
                            k.ThemeColor = color;
                        }
                    }
                    RefreshKeyVisuals();
                }
            });
            SetGlowColorCommand = new DelegateCommand<string>(color =>
            {
                if (!string.IsNullOrEmpty(color))
                {
                    GlowColor = color;
                }
            });

            InitializeKeyboard();
        }

        private void InitializeKeyboard()
        {
            DetectedKeyboard = _keyboardService.GetConnectedKeyboardInfo();

            // Load Themes
            Themes.Clear();
            foreach (var t in _keyboardService.GetThemePresets())
            {
                Themes.Add(t);
            }
            _selectedTheme = Themes.FirstOrDefault();

            // Build Main Cluster
            MainClusterRows.Clear();
            foreach (var row in _keyboardService.GetMainClusterRows())
            {
                var obsRow = new ObservableCollection<KeyModel>();
                foreach (var k in row)
                {
                    RegisterKey(k);
                    obsRow.Add(k);
                }
                MainClusterRows.Add(obsRow);
            }

            // Build Nav Cluster
            NavClusterRows.Clear();
            foreach (var row in _keyboardService.GetNavClusterRows())
            {
                var obsRow = new ObservableCollection<KeyModel>();
                foreach (var k in row)
                {
                    RegisterKey(k);
                    obsRow.Add(k);
                }
                NavClusterRows.Add(obsRow);
            }

            // Build Numpad Cluster
            NumpadClusterRows.Clear();
            foreach (var row in _keyboardService.GetNumpadClusterRows())
            {
                var obsRow = new ObservableCollection<KeyModel>();
                foreach (var k in row)
                {
                    RegisterKey(k);
                    obsRow.Add(k);
                }
                NumpadClusterRows.Add(obsRow);
            }

            if (_selectedTheme != null)
            {
                ApplyTheme(_selectedTheme);
            }
        }

        private void RegisterKey(KeyModel key)
        {
            if (!_keyMap.ContainsKey(key.KeyCode))
            {
                _keyMap[key.KeyCode] = new List<KeyModel>();
            }
            _keyMap[key.KeyCode].Add(key);
        }

        public void HandleKeyDown(Key key, int scanCode = 0)
        {
            // Normalize system keys (Alt, F10)
            Key actualKey = key;
            LastKeyName = actualKey.ToString();
            LastKeyCode = $"0x{(int)actualKey:X2} ({(int)actualKey})";
            LastKeyState = "Đang nhấn (KeyDown)";
            TotalHits++;

            if (IsSoundEnabled)
            {
                _keyboardService.PlayClickSound();
            }

            if (_keyMap.TryGetValue(actualKey, out var keys))
            {
                foreach (var k in keys)
                {
                    k.State = KeyTestState.Pressing;
                    k.HitCount++;
                    k.BackgroundColor = PressingColor;
                    k.BorderColor = "#FFFFFF";
                    k.ForegroundColor = "#000000";
                }
            }
        }

        public void HandleKeyUp(Key key, int scanCode = 0)
        {
            Key actualKey = key;
            LastKeyState = "Đã nhả (KeyUp)";

            if (_keyMap.TryGetValue(actualKey, out var keys))
            {
                foreach (var k in keys)
                {
                    k.State = KeyTestState.Tested;
                    k.BackgroundColor = k.ThemeColor;
                    k.BorderColor = GlowColor;
                    k.ForegroundColor = (SelectedTheme?.ThemeId == "monochrome" && (k.ThemeColor == "#FFFFFF" || k.ThemeColor == "#F8FAFC")) ? "#0F172A" : "#FFFFFF";
                }
            }

            // Update tested count
            TestedCount = _keyMap.Values.SelectMany(v => v).Count(k => k.State == KeyTestState.Tested);
        }

        private void ResetTest()
        {
            TestedCount = 0;
            TotalHits = 0;
            LastKeyName = "Chưa có";
            LastKeyCode = "--";
            LastKeyState = "Đã đặt lại (Reset)";

            foreach (var keyList in _keyMap.Values)
            {
                foreach (var k in keyList)
                {
                    k.State = KeyTestState.Untested;
                    k.HitCount = 0;
                }
            }

            RefreshKeyVisuals();
        }

        private void ApplyTheme(KeyboardThemePreset theme)
        {
            _untestedColor = theme.UntestedBg;
            _pressingColor = theme.PressingBg;
            _testedColor = theme.TestedBg;
            _glowColor = theme.GlowColor;
            _boardBackground = theme.BoardBg;

            RaisePropertyChanged(nameof(UntestedColor));
            RaisePropertyChanged(nameof(PressingColor));
            RaisePropertyChanged(nameof(TestedColor));
            RaisePropertyChanged(nameof(GlowColor));
            RaisePropertyChanged(nameof(GlowMediaColor));
            RaisePropertyChanged(nameof(BoardBackground));

            // Map theme color to each key
            foreach (var keyList in _keyMap.Values)
            {
                foreach (var k in keyList)
                {
                    k.ThemeColor = CalculateKeyThemeColor(k, theme);
                }
            }

            RefreshKeyVisuals();
        }

        private string CalculateKeyThemeColor(KeyModel k, KeyboardThemePreset theme)
        {
            if (theme.ThemeId == "rainbow" || theme.Name.Contains("Rainbow", System.StringComparison.OrdinalIgnoreCase))
            {
                // 6 rows rainbow matching DareU EK169
                int r = System.Math.Clamp(k.RowIndex, 0, 5);
                if (theme.RowColors != null && theme.RowColors.Count > r)
                    return theme.RowColors[r];
                string[] rainbow = { "#EF4444", "#F97316", "#10B981", "#06B6D4", "#A855F7", "#EC4899" };
                return rainbow[r];
            }

            if (theme.ThemeId == "cyberpunk" || theme.Name.Contains("Cyberpunk", System.StringComparison.OrdinalIgnoreCase))
            {
                if (k.IsGamerKey) return "#F43F5E";
                if (k.RowIndex == 0) return "#8B5CF6";
                if (k.KeyCode >= Key.NumPad0 && k.KeyCode <= Key.NumPad9) return "#EAB308";
                return "#06B6D4";
            }

            if (theme.ThemeId == "fire_ice" || theme.Name.Contains("Fire", System.StringComparison.OrdinalIgnoreCase))
            {
                if (k.IsRightSide)
                    return k.RowIndex % 2 == 0 ? "#06B6D4" : "#38BDF8";
                else
                    return k.RowIndex % 2 == 0 ? "#EF4444" : "#F97316";
            }

            if (theme.ThemeId == "emerald" || theme.Name.Contains("Emerald", System.StringComparison.OrdinalIgnoreCase))
            {
                if (k.IsGamerKey) return "#34D399";
                return k.RowIndex % 2 == 0 ? "#10B981" : "#14B8A6";
            }

            if (theme.ThemeId == "monochrome" || theme.Name.Contains("Monochrome", System.StringComparison.OrdinalIgnoreCase))
            {
                if (k.IsGamerKey) return "#FFFFFF";
                return k.RowIndex == 0 ? "#64748B" : (k.IsRightSide ? "#94A3B8" : "#F8FAFC");
            }

            return theme.TestedBg;
        }

        private void RefreshKeyVisuals()
        {
            bool isMono = SelectedTheme?.ThemeId == "monochrome" || SelectedTheme?.Name.Contains("Monochrome", System.StringComparison.OrdinalIgnoreCase) == true;

            foreach (var keyList in _keyMap.Values)
            {
                foreach (var k in keyList)
                {
                    if (k.State == KeyTestState.Pressing)
                    {
                        k.BackgroundColor = PressingColor;
                        k.BorderColor = "#FFFFFF";
                        k.ForegroundColor = "#000000";
                    }
                    else if (k.State == KeyTestState.Tested || IsFullLedMode)
                    {
                        k.BackgroundColor = k.ThemeColor;
                        k.BorderColor = GlowColor;
                        k.ForegroundColor = (isMono && (k.ThemeColor == "#FFFFFF" || k.ThemeColor == "#F8FAFC")) ? "#0F172A" : "#FFFFFF";
                    }
                    else
                    {
                        k.BackgroundColor = UntestedColor;
                        k.BorderColor = "#334155";
                        k.ForegroundColor = "#94A3B8";
                    }
                }
            }
        }
    }
}

