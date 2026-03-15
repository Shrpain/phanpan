using System;
using System.Threading;
using System.Threading.Tasks;
using PanbotWin.Domain.Entities;
using PanbotWin.Domain.Interfaces;

namespace PanbotWin.Application.UseCases
{
    /// <summary>
    /// Use case cho phân tích lịch sử game
    /// </summary>
    public class AnalyzeGameHistoryUseCase
    {
        private readonly IPredictionService _predictionService;
        private readonly ILogger _logger;

        public AnalyzeGameHistoryUseCase(IPredictionService predictionService, ILogger logger)
        {
            _predictionService = predictionService;
            _logger = logger;
        }

        public async Task<PredictionResult> ExecuteAsync(
            System.Collections.Generic.List<string> history, 
            string gameName, 
            CancellationToken cancellationToken = default)
        {
            if (history == null || history.Count == 0)
            {
                _logger.LogWarning("Analysis skipped: History is empty");
                return new PredictionResult { Status = "WAIT", Reason = "Chưa có dữ liệu lịch sử" };
            }

            _logger.LogInfo($"Starting game history analysis for {gameName} ({history.Count} sessions)");
            var result = await _predictionService.AnalyzeAsync(history, gameName, cancellationToken);
            return result;
        }
    }
}
