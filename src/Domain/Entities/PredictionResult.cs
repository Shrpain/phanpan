using System;

namespace PanbotWin.Domain.Entities
{
    /// <summary>
    /// Represents a prediction result
    /// </summary>
    public class PredictionResult
    {
        public string PredictionId { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;       // "TAI", "XIU", "WAIT"
        public string PredictedOutcome { get; set; } = string.Empty;
        public double Confidence { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public string Reason { get; set; } = string.Empty;
        public string AnalysisLogs { get; set; } = string.Empty;
    }
}
