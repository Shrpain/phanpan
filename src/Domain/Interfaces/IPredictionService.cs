using System;
using System.Threading;
using System.Threading.Tasks;
using PanbotWin.Domain.Entities;

namespace PanbotWin.Domain.Interfaces
{
    /// <summary>
    /// Interface for prediction/analyzer service
    /// </summary>
    public interface IPredictionService
    {
        Task<PredictionResult> AnalyzeAsync(System.Collections.Generic.List<string> history, string gameName, CancellationToken cancellationToken = default);
    }
}
