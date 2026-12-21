using HoangPhucITToolkit.Models;
using HoangPhucITToolkit.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Management;
using System.Media;
using System.Windows.Input;

namespace HoangPhucITToolkit.Services
{
    public class KeyboardTesterService : IKeyboardTesterService
    {
        public string GetConnectedKeyboardInfo()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT DeviceID, Description, Name FROM Win32_Keyboard");
                var list = new List<string>();
                foreach (ManagementObject obj in searcher.Get())
                {
                    string devId = obj["DeviceID"]?.ToString() ?? "";
                    string name = obj["Name"]?.ToString() ?? obj["Description"]?.ToString() ?? "Standard Keyboard";
                    
                    if (devId.Contains("VID_258A", StringComparison.OrdinalIgnoreCase))
                    {
                        return "DareU EK169 Mechanical Gaming Keyboard (VID_258A)";
                    }
                    if (!string.IsNullOrWhiteSpace(name))
                    {
                        list.Add(name);
                    }
                }

                if (list.Count > 0)
                {
                    return string.Join(" / ", list);
                }
            }
            catch
            {
                // Fallback
            }
            return "DareU EK169 / Bàn phím cơ HID tiêu chuẩn (104 phím)";
        }

        public List<List<KeyModel>> GetMainClusterRows()
        {
            var rows = new List<List<KeyModel>>();

            // Row 0: Function row
            rows.Add(new List<KeyModel>
            {
                new KeyModel { KeyCode = Key.Escape, KeyId = "Esc", DisplayName = "ESC", Width = 40, Height = 36 },
                new KeyModel { KeyCode = Key.F1, KeyId = "F1", DisplayName = "F1", Width = 40, Height = 36, LeftMargin = 20 },
                new KeyModel { KeyCode = Key.F2, KeyId = "F2", DisplayName = "F2", Width = 40, Height = 36 },
                new KeyModel { KeyCode = Key.F3, KeyId = "F3", DisplayName = "F3", Width = 40, Height = 36 },
                new KeyModel { KeyCode = Key.F4, KeyId = "F4", DisplayName = "F4", Width = 40, Height = 36 },
                new KeyModel { KeyCode = Key.F5, KeyId = "F5", DisplayName = "F5", Width = 40, Height = 36, LeftMargin = 16 },
                new KeyModel { KeyCode = Key.F6, KeyId = "F6", DisplayName = "F6", Width = 40, Height = 36 },
                new KeyModel { KeyCode = Key.F7, KeyId = "F7", DisplayName = "F7", Width = 40, Height = 36 },
                new KeyModel { KeyCode = Key.F8, KeyId = "F8", DisplayName = "F8", Width = 40, Height = 36 },
                new KeyModel { KeyCode = Key.F9, KeyId = "F9", DisplayName = "F9", Width = 40, Height = 36, LeftMargin = 16 },
                new KeyModel { KeyCode = Key.F10, KeyId = "F10", DisplayName = "F10", Width = 40, Height = 36 },
                new KeyModel { KeyCode = Key.F11, KeyId = "F11", DisplayName = "F11", Width = 40, Height = 36 },
                new KeyModel { KeyCode = Key.F12, KeyId = "F12", DisplayName = "F12", Width = 40, Height = 36 }
            });

            // Row 1: Number row
            rows.Add(new List<KeyModel>
            {
                new KeyModel { KeyCode = Key.OemTilde, KeyId = "OemTilde", DisplayName = "`", SubDisplayName = "~", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.D1, KeyId = "D1", DisplayName = "1", SubDisplayName = "!", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.D2, KeyId = "D2", DisplayName = "2", SubDisplayName = "@", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.D3, KeyId = "D3", DisplayName = "3", SubDisplayName = "#", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.D4, KeyId = "D4", DisplayName = "4", SubDisplayName = "$", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.D5, KeyId = "D5", DisplayName = "5", SubDisplayName = "%", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.D6, KeyId = "D6", DisplayName = "6", SubDisplayName = "^", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.D7, KeyId = "D7", DisplayName = "7", SubDisplayName = "&", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.D8, KeyId = "D8", DisplayName = "8", SubDisplayName = "*", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.D9, KeyId = "D9", DisplayName = "9", SubDisplayName = "(", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.D0, KeyId = "D0", DisplayName = "0", SubDisplayName = ")", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.OemMinus, KeyId = "OemMinus", DisplayName = "-", SubDisplayName = "_", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.OemPlus, KeyId = "OemPlus", DisplayName = "=", SubDisplayName = "+", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.Back, KeyId = "Back", DisplayName = "Backspace", Width = 84, Height = 40 }
            });

            // Row 2: QWERTY row
            rows.Add(new List<KeyModel>
            {
                new KeyModel { KeyCode = Key.Tab, KeyId = "Tab", DisplayName = "Tab", Width = 62, Height = 40 },
                new KeyModel { KeyCode = Key.Q, KeyId = "Q", DisplayName = "Q", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.W, KeyId = "W", DisplayName = "W", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.E, KeyId = "E", DisplayName = "E", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.R, KeyId = "R", DisplayName = "R", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.T, KeyId = "T", DisplayName = "T", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.Y, KeyId = "Y", DisplayName = "Y", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.U, KeyId = "U", DisplayName = "U", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.I, KeyId = "I", DisplayName = "I", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.O, KeyId = "O", DisplayName = "O", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.P, KeyId = "P", DisplayName = "P", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.OemOpenBrackets, KeyId = "OemOpenBrackets", DisplayName = "[", SubDisplayName = "{", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.OemCloseBrackets, KeyId = "OemCloseBrackets", DisplayName = "]", SubDisplayName = "}", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.OemPipe, KeyId = "OemPipe", DisplayName = "\\", SubDisplayName = "|", Width = 62, Height = 40 }
            });

            // Row 3: Home row
            rows.Add(new List<KeyModel>
            {
                new KeyModel { KeyCode = Key.Capital, KeyId = "Capital", DisplayName = "Caps Lock", Width = 74, Height = 40 },
                new KeyModel { KeyCode = Key.A, KeyId = "A", DisplayName = "A", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.S, KeyId = "S", DisplayName = "S", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.D, KeyId = "D", DisplayName = "D", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.F, KeyId = "F", DisplayName = "F", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.G, KeyId = "G", DisplayName = "G", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.H, KeyId = "H", DisplayName = "H", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.J, KeyId = "J", DisplayName = "J", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.K, KeyId = "K", DisplayName = "K", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.L, KeyId = "L", DisplayName = "L", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.OemSemicolon, KeyId = "OemSemicolon", DisplayName = ";", SubDisplayName = ":", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.OemQuotes, KeyId = "OemQuotes", DisplayName = "'", SubDisplayName = "\"", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.Return, KeyId = "Return", DisplayName = "Enter", Width = 92, Height = 40 }
            });

            // Row 4: Shift row
            rows.Add(new List<KeyModel>
            {
                new KeyModel { KeyCode = Key.LeftShift, KeyId = "LeftShift", DisplayName = "Shift", Width = 96, Height = 40 },
                new KeyModel { KeyCode = Key.Z, KeyId = "Z", DisplayName = "Z", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.X, KeyId = "X", DisplayName = "X", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.C, KeyId = "C", DisplayName = "C", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.V, KeyId = "V", DisplayName = "V", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.B, KeyId = "B", DisplayName = "B", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.N, KeyId = "N", DisplayName = "N", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.M, KeyId = "M", DisplayName = "M", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.OemComma, KeyId = "OemComma", DisplayName = ",", SubDisplayName = "<", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.OemPeriod, KeyId = "OemPeriod", DisplayName = ".", SubDisplayName = ">", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.OemQuestion, KeyId = "OemQuestion", DisplayName = "/", SubDisplayName = "?", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.RightShift, KeyId = "RightShift", DisplayName = "Shift", Width = 112, Height = 40 }
            });

            // Row 5: Modifier row
            rows.Add(new List<KeyModel>
            {
                new KeyModel { KeyCode = Key.LeftCtrl, KeyId = "LeftCtrl", DisplayName = "Ctrl", Width = 52, Height = 40 },
                new KeyModel { KeyCode = Key.LWin, KeyId = "LWin", DisplayName = "Win", Width = 50, Height = 40 },
                new KeyModel { KeyCode = Key.LeftAlt, KeyId = "LeftAlt", DisplayName = "Alt", Width = 52, Height = 40 },
                new KeyModel { KeyCode = Key.Space, KeyId = "Space", DisplayName = "Spacebar", Width = 256, Height = 40 },
                new KeyModel { KeyCode = Key.RightAlt, KeyId = "RightAlt", DisplayName = "Alt", Width = 52, Height = 40 },
                new KeyModel { KeyCode = Key.RWin, KeyId = "RWin", DisplayName = "Win", Width = 50, Height = 40 },
                new KeyModel { KeyCode = Key.Apps, KeyId = "Apps", DisplayName = "Fn/Menu", Width = 50, Height = 40 },
                new KeyModel { KeyCode = Key.RightCtrl, KeyId = "RightCtrl", DisplayName = "Ctrl", Width = 52, Height = 40 }
            });

            for (int r = 0; r < rows.Count; r++)
            {
                for (int c = 0; c < rows[r].Count; c++)
                {
                    var k = rows[r][c];
                    k.RowIndex = r;
                    if (k.KeyCode == Key.W || k.KeyCode == Key.A || k.KeyCode == Key.S || k.KeyCode == Key.D ||
                        k.KeyCode == Key.Space || k.KeyCode == Key.Return || k.KeyCode == Key.Escape)
                    {
                        k.IsGamerKey = true;
                    }
                    if (c >= rows[r].Count / 2)
                    {
                        k.IsRightSide = true;
                    }
                }
            }

            return rows;
        }

        public List<List<KeyModel>> GetNavClusterRows()
        {
            var rows = new List<List<KeyModel>>();

            // Row 0
            rows.Add(new List<KeyModel>
            {
                new KeyModel { KeyCode = Key.PrintScreen, KeyId = "PrintScreen", DisplayName = "PrtSc", Width = 40, Height = 36 },
                new KeyModel { KeyCode = Key.Scroll, KeyId = "Scroll", DisplayName = "ScrLk", Width = 40, Height = 36 },
                new KeyModel { KeyCode = Key.Pause, KeyId = "Pause", DisplayName = "Pause", Width = 40, Height = 36 }
            });

            // Row 1
            rows.Add(new List<KeyModel>
            {
                new KeyModel { KeyCode = Key.Insert, KeyId = "Insert", DisplayName = "Ins", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.Home, KeyId = "Home", DisplayName = "Home", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.PageUp, KeyId = "PageUp", DisplayName = "PgUp", Width = 40, Height = 40 }
            });

            // Row 2
            rows.Add(new List<KeyModel>
            {
                new KeyModel { KeyCode = Key.Delete, KeyId = "Delete", DisplayName = "Del", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.End, KeyId = "End", DisplayName = "End", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.PageDown, KeyId = "PageDown", DisplayName = "PgDn", Width = 40, Height = 40 }
            });

            // Row 3 (Empty gap)
            rows.Add(new List<KeyModel>());

            // Row 4
            rows.Add(new List<KeyModel>
            {
                new KeyModel { KeyCode = Key.Up, KeyId = "Up", DisplayName = "▲", Width = 40, Height = 40, LeftMargin = 42 }
            });

            // Row 5
            rows.Add(new List<KeyModel>
            {
                new KeyModel { KeyCode = Key.Left, KeyId = "Left", DisplayName = "◄", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.Down, KeyId = "Down", DisplayName = "▼", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.Right, KeyId = "Right", DisplayName = "►", Width = 40, Height = 40 }
            });

            for (int r = 0; r < rows.Count; r++)
            {
                for (int c = 0; c < rows[r].Count; c++)
                {
                    var k = rows[r][c];
                    k.RowIndex = r;
                    k.IsRightSide = true;
                    if (k.KeyCode == Key.Up || k.KeyCode == Key.Down || k.KeyCode == Key.Left || k.KeyCode == Key.Right)
                    {
                        k.IsGamerKey = true;
                    }
                }
            }

            return rows;
        }

        public List<List<KeyModel>> GetNumpadClusterRows()
        {
            var rows = new List<List<KeyModel>>();

            // Row 0: empty gap aligned with function row
            rows.Add(new List<KeyModel>());

            // Row 1: NumLock / * -
            rows.Add(new List<KeyModel>
            {
                new KeyModel { KeyCode = Key.NumLock, KeyId = "NumLock", DisplayName = "Num", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.Divide, KeyId = "Divide", DisplayName = "/", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.Multiply, KeyId = "Multiply", DisplayName = "*", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.Subtract, KeyId = "Subtract", DisplayName = "-", Width = 40, Height = 40 }
            });

            // Row 2: 7 8 9 +
            rows.Add(new List<KeyModel>
            {
                new KeyModel { KeyCode = Key.NumPad7, KeyId = "NumPad7", DisplayName = "7", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.NumPad8, KeyId = "NumPad8", DisplayName = "8", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.NumPad9, KeyId = "NumPad9", DisplayName = "9", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.Add, KeyId = "Add", DisplayName = "+", Width = 40, Height = 40 }
            });

            // Row 3: 4 5 6
            rows.Add(new List<KeyModel>
            {
                new KeyModel { KeyCode = Key.NumPad4, KeyId = "NumPad4", DisplayName = "4", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.NumPad5, KeyId = "NumPad5", DisplayName = "5", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.NumPad6, KeyId = "NumPad6", DisplayName = "6", Width = 40, Height = 40 }
            });

            // Row 4: 1 2 3
            rows.Add(new List<KeyModel>
            {
                new KeyModel { KeyCode = Key.NumPad1, KeyId = "NumPad1", DisplayName = "1", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.NumPad2, KeyId = "NumPad2", DisplayName = "2", Width = 40, Height = 40 },
                new KeyModel { KeyCode = Key.NumPad3, KeyId = "NumPad3", DisplayName = "3", Width = 40, Height = 40 }
            });

            // Row 5: 0 . Enter
            rows.Add(new List<KeyModel>
            {
                new KeyModel { KeyCode = Key.NumPad0, KeyId = "NumPad0", DisplayName = "0", Width = 82, Height = 40 },
                new KeyModel { KeyCode = Key.Decimal, KeyId = "Decimal", DisplayName = ".", Width = 40, Height = 40 }
            });

            for (int r = 0; r < rows.Count; r++)
            {
                for (int c = 0; c < rows[r].Count; c++)
                {
                    var k = rows[r][c];
                    k.RowIndex = r;
                    k.IsRightSide = true;
                }
            }

            return rows;
        }

        public List<KeyboardThemePreset> GetThemePresets()
        {
            return new List<KeyboardThemePreset>
            {
                new KeyboardThemePreset
                {
                    ThemeId = "rainbow",
                    Name = "DareU Rainbow Gaming",
                    Description = "Dải màu LED 6 tầng cầu vồng đặc trưng của DareU EK169",
                    UntestedBg = "#1E293B",
                    PressingBg = "#FBBF24",
                    TestedBg = "#10B981",
                    GlowColor = "#EC4899",
                    TextColor = "#FFFFFF",
                    BoardBg = "#0F172A",
                    RowColors = new List<string> { "#EF4444", "#F97316", "#10B981", "#06B6D4", "#A855F7", "#EC4899" },
                    PreviewColors = new List<string> { "#EF4444", "#F97316", "#10B981", "#06B6D4", "#A855F7", "#EC4899" }
                },
                new KeyboardThemePreset
                {
                    ThemeId = "cyberpunk",
                    Name = "Cyberpunk 2077",
                    Description = "Hồng Neon Cyber, Xanh Cyan & Tím tương lai rực rỡ",
                    UntestedBg = "#1E1B4B",
                    PressingBg = "#F43F5E",
                    TestedBg = "#06B6D4",
                    GlowColor = "#A855F7",
                    TextColor = "#F8FAFC",
                    BoardBg = "#09090B",
                    RowColors = new List<string> { "#8B5CF6", "#06B6D4", "#06B6D4", "#06B6D4", "#F43F5E", "#F43F5E" },
                    PreviewColors = new List<string> { "#F43F5E", "#06B6D4", "#8B5CF6", "#EAB308" }
                },
                new KeyboardThemePreset
                {
                    ThemeId = "emerald",
                    Name = "Hoàng Phúc Emerald",
                    Description = "Sắc xanh Ngọc Lục Bảo & Teal công nghệ cao cấp",
                    UntestedBg = "#064E3B",
                    PressingBg = "#34D399",
                    TestedBg = "#22C55E",
                    GlowColor = "#10B981",
                    TextColor = "#ECFDF5",
                    BoardBg = "#022C22",
                    RowColors = new List<string> { "#10B981", "#14B8A6", "#10B981", "#059669", "#047857", "#10B981" },
                    PreviewColors = new List<string> { "#10B981", "#14B8A6", "#059669", "#34D399" }
                },
                new KeyboardThemePreset
                {
                    ThemeId = "fire_ice",
                    Name = "Fire & Ice (Lửa & Băng)",
                    Description = "Tương phản: Nửa trái Lửa Đỏ, Nửa phải Băng Xanh",
                    UntestedBg = "#18181B",
                    PressingBg = "#F59E0B",
                    TestedBg = "#38BDF8",
                    GlowColor = "#F97316",
                    TextColor = "#FAFAFA",
                    BoardBg = "#0C0A09",
                    RowColors = new List<string> { "#EF4444", "#F97316", "#EF4444", "#0284C7", "#38BDF8", "#06B6D4" },
                    PreviewColors = new List<string> { "#EF4444", "#F97316", "#38BDF8", "#0284C7" }
                },
                new KeyboardThemePreset
                {
                    ThemeId = "monochrome",
                    Name = "Monochrome Stealth",
                    Description = "Tối giản hiện đại, phím Trắng Bạc & Xám Kim Loại",
                    UntestedBg = "#27272A",
                    PressingBg = "#FFFFFF",
                    TestedBg = "#64748B",
                    GlowColor = "#475569",
                    TextColor = "#FFFFFF",
                    BoardBg = "#09090B",
                    RowColors = new List<string> { "#475569", "#64748B", "#F8FAFC", "#F8FAFC", "#94A3B8", "#475569" },
                    PreviewColors = new List<string> { "#F8FAFC", "#94A3B8", "#64748B", "#334155" }
                }
            };
        }

        public void PlayClickSound()
        {
            try
            {
                SystemSounds.Asterisk.Play();
            }
            catch
            {
                // Ignore audio failure
            }
        }
    }
}

