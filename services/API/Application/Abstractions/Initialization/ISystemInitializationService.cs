using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AqLife.Application.Abstractions.Initialization
{
    public interface ISystemInitializationService
    {
        Task<bool> InitializeAsync(CancellationToken ct = default);
        Task<bool> VoidSystemKeyAsync(string systemKey,CancellationToken ct = default);
        Task<string?> GetSystemKeyAsync(CancellationToken ct = default);
        Task<bool> ValidateSystemKeyAsync(string systemKey, CancellationToken ct = default);
    }
}
