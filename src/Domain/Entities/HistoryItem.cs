using System;

namespace PanbotWin.Domain.Entities
{
    /// <summary>
    /// Represents an analysis history entry
    /// </summary>
    public class HistoryItem
    {
        public DateTime Timestamp { get; set; }
        public string Message { get; set; } = string.Empty;
        public HistoryItemType Type { get; set; }
    }

    public enum HistoryItemType
    {
        Info,
        Success,
        Warning,
        Error
    }
}
