using HoangPhucITToolkit.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HoangPhucITToolkit.Services.Interfaces
{
    public interface ICrackAnalyzerService
    {
        Task<List<CrackCheckResultModel>> AnalyzeSystemAsync();
        Task CleanTracesAsync();
    }
}
