using System;
using PanbotWin.Domain.Entities;

namespace PanbotWin.Domain.Interfaces
{
    /// <summary>
    /// Interface for logging operations
    /// </summary>
    public interface ILogger
    {
        void LogInfo(string message);
        void LogWarning(string message);
        void LogError(string message, Exception exception = null);
        void LogDebug(string message);
    }
}
