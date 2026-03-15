using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace PanbotWin.Infrastructure.Logging
{
    /// <summary>
    /// Logger ghi file với hỗ trợ log rotation (tự động xoay file khi vượt kích thước).
    /// Thread-safe thông qua lock object.
    /// </summary>
    public class FileLogger : Domain.Interfaces.ILogger
    {
        private readonly string _logFilePath;
        private readonly long _maxFileSizeBytes;
        private readonly int _maxRotatedFiles;
        private readonly object _lock = new object();

        /// <summary>
        /// Khởi tạo FileLogger.
        /// </summary>
        /// <param name="logFilePath">Đường dẫn file log</param>
        /// <param name="maxFileSizeMb">Kích thước tối đa (MB) trước khi rotate. Mặc định 5MB.</param>
        /// <param name="maxRotatedFiles">Số file backup tối đa. Mặc định 3.</param>
        public FileLogger(string logFilePath, double maxFileSizeMb = 5.0, int maxRotatedFiles = 3)
        {
            // If caller did not provide a log file path, use a sensible default under LocalApplicationData
            if (string.IsNullOrWhiteSpace(logFilePath))
            {
                var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                var dir = Path.Combine(appData, "PanbotWin", "Logs");
                _logFilePath = Path.Combine(dir, "panbot.log");
            }
            else
            {
                _logFilePath = logFilePath;
            }
            _maxFileSizeBytes = (long)(maxFileSizeMb * 1024 * 1024);
            _maxRotatedFiles  = maxRotatedFiles;
            EnsureLogDirectoryExists();
        }

        // ── Public API ───────────────────────────────────────────────────────────
        public void LogInfo(string message)    => WriteLog("INFO ", message);
        public void LogWarning(string message) => WriteLog("WARN ", message);
        public void LogDebug(string message)   => WriteLog("DEBUG", message);

        public void LogError(string message, Exception exception = null)
        {
            if (exception == null)
            {
                WriteLog("ERROR", message);
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine(message);
            sb.Append("  Exception : ").AppendLine(exception.GetType().FullName);
            sb.Append("  Message   : ").AppendLine(exception.Message);

            var inner = exception.InnerException;
            while (inner != null)
            {
                sb.Append("  InnerEx   : ").AppendLine(inner.Message);
                inner = inner.InnerException;
            }

            if (!string.IsNullOrEmpty(exception.StackTrace))
            {
                sb.AppendLine("  StackTrace:");
                foreach (var line in exception.StackTrace.Split('\n'))
                    sb.Append("    ").AppendLine(line.TrimEnd());
            }

            WriteLog("ERROR", sb.ToString().TrimEnd());
        }

        // ── Private Helpers ──────────────────────────────────────────────────────
        private void WriteLog(string level, string message)
        {
            var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            var logEntry  = $"[{timestamp}] [{level}] {message}";

            lock (_lock)
            {
                try
                {
                    RotateIfNeeded();
                    File.AppendAllText(_logFilePath, logEntry + Environment.NewLine, Encoding.UTF8);
                }
                catch (Exception ex)
                {
                    // Fallback: không để lỗi log làm crash app
                    Debug.WriteLine($"[FileLogger] Không thể ghi log: {ex.Message}");
                    Debug.WriteLine(logEntry);
                }
            }
        }

        /// <summary>
        /// Xoay (rotate) file log nếu vượt quá kích thước cho phép.
        /// File cũ → .log.1, .log.1 → .log.2, … tới maxRotatedFiles.
        /// </summary>
        private void RotateIfNeeded()
        {
            if (!File.Exists(_logFilePath)) return;

            var info = new FileInfo(_logFilePath);
            if (info.Length < _maxFileSizeBytes) return;

            // Xoá file backup cũ nhất nếu đã đủ số lượng
            var oldest = $"{_logFilePath}.{_maxRotatedFiles}";
            if (File.Exists(oldest)) File.Delete(oldest);

            // Shift: .2 → .3, .1 → .2
            for (int i = _maxRotatedFiles - 1; i >= 1; i--)
            {
                var src  = $"{_logFilePath}.{i}";
                var dest = $"{_logFilePath}.{i + 1}";
                if (File.Exists(src)) File.Move(src, dest);
            }

            // Hiện tại → .1
            File.Move(_logFilePath, $"{_logFilePath}.1");
        }

        private void EnsureLogDirectoryExists()
        {
            var directory = Path.GetDirectoryName(_logFilePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                Directory.CreateDirectory(directory);
        }
    }
}
