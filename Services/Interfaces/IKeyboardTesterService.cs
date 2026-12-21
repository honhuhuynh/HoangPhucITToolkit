using HoangPhucITToolkit.Models;
using System.Collections.Generic;

namespace HoangPhucITToolkit.Services.Interfaces
{
    public interface IKeyboardTesterService
    {
        string GetConnectedKeyboardInfo();
        List<List<KeyModel>> GetMainClusterRows();
        List<List<KeyModel>> GetNavClusterRows();
        List<List<KeyModel>> GetNumpadClusterRows();
        List<KeyboardThemePreset> GetThemePresets();
        void PlayClickSound();
    }
}

