using System;

namespace HoangPhucITToolkit.Models
{
    public class CrackCheckResultModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsClean { get; set; } = true;
        public string Details { get; set; } = string.Empty;
        
        // For UI binding
        public string StatusIcon => IsClean ? "CheckBox" : "AlertBox";
        public string StatusColor => IsClean ? "#81C784" : "#EF5350"; // Softer Hacker style colors
    }
}
