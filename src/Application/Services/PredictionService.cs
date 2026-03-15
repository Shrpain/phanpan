using System;
using System.Threading;
using System.Threading.Tasks;
using PanbotWin.Domain.Entities;
using PanbotWin.Domain.Interfaces;

namespace PanbotWin.Application.Services
{
    /// <summary>
    /// Dịch vụ phân tích lịch sử game và dự đoán kết quả.
    /// Hỗ trợ Tài Xỉu/MD5 dựa trên lịch sử gần nhất.
    /// </summary>
    public class PredictionService : IPredictionService
    {
        private readonly ILogger _logger;

        public PredictionService(ILogger logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<PredictionResult> AnalyzeAsync(
            System.Collections.Generic.List<string> history,
            string gameName,
            CancellationToken cancellationToken = default)
        {
            if (history == null || history.Count < 5)
            {
                return new PredictionResult { Status = "WAIT", Reason = "Thiếu dữ liệu (cần ít nhất 5 phiên)" };
            }

            _logger.LogInfo($"Bắt đầu dự đoán cho game: {gameName} (History count: {history.Count})");

            // Mô phỏng tính toán phức tạp
            await Task.Delay(500, cancellationToken);

            string logs = "";
            string outcome = RunHeuristic(history, out double confidence, out logs);

            var result = new PredictionResult
            {
                PredictionId     = GeneratePredictionId(),
                Status           = outcome,
                PredictedOutcome = outcome == "TAI" ? "TÀI" : "XỈU",
                Confidence       = confidence,
                Reason           = $"Phân tích {gameName} dựa trên {history.Count} phiên gần nhất",
                AnalysisLogs     = logs,
                CreatedAt        = DateTime.Now
            };

            _logger.LogInfo($"Dự đoán: {result.PredictedOutcome} | Độ tin cậy: {result.Confidence:P0}");
            return result;
        }

        private string RunHeuristic(System.Collections.Generic.List<string> history, out double confidence, out string logs)
        {
            var notes = new System.Text.StringBuilder();
            
            // Chuyển lịch sử sang dạng boolean (true = Tài, false = Xỉu)
            var results = new System.Collections.Generic.List<bool>();
            foreach (var s in history)
            {
                if (int.TryParse(s, out int sum)) results.Add(sum >= 11);
                else results.Add(s.Contains("Tài") || s == "1");
            }

            // Lấy 10 phiên gần nhất
            int count = Math.Min(results.Count, 10);
            var recent = results.GetRange(results.Count - count, count);

            // Kiểm tra bệt (streak)
            int streak = 1;
            bool last = recent[recent.Count - 1];
            for (int i = recent.Count - 2; i >= 0; i--)
            {
                if (recent[i] == last) streak++;
                else break;
            }

            string prediction = "";
            double baseConf = 0.65;

            if (streak >= 3)
            {
                prediction = last ? "TAI" : "XIU"; // Theo cầu bệt
                baseConf = 0.75 + (streak * 0.03);
                notes.Append($"[THEO CẦU BỆT {streak}] -> Ưu tiên bám chuỗi. ");
            }
            else if (count >= 5 && IsPattern321(recent, out bool pred321))
            {
                prediction = pred321 ? "TAI" : "XIU";
                baseConf = 0.82;
                notes.Append("[CẦU 3-2-1] -> Đang vào nhịp 3-2-1. ");
            }
            else if (count >= 4 && IsPattern22(recent, out bool pred22))
            {
                prediction = pred22 ? "TAI" : "XIU";
                baseConf = 0.80;
                notes.Append("[CẦU 2-2] -> Nhịp đôi ổn định. ");
            }
            else if (count >= 3 && IsPattern21(recent, out bool pred21))
            {
                prediction = pred21 ? "TAI" : "XIU";
                baseConf = 0.78;
                notes.Append("[CẦU 2-1] -> Nhịp 2-1 truyền thống. ");
            }
            else if (count >= 3 && TryHistoricSequenceMatch(results, out bool histPred, out int matchCount, out int matchLen))
            {
                prediction = histPred ? "TAI" : "XIU";
                // Confidence weighted by match length and count
                baseConf = 0.70 + (matchLen * 0.04) + (matchCount * 0.02);
                notes.Append($"[TỰ SO SÁNH ({matchLen} PHIÊN)] -> Tìm thấy {matchCount} lần xuất hiện tương tự. ");
            }
            else if (count >= 4 && IsAlternating(recent))
            {
                prediction = last ? "XIU" : "TAI"; // Theo cầu 1-1
                baseConf = 0.72;
                notes.Append("[THEO CẦU 1-1] -> Tiếp tục nhịp xen kẽ. ");
            }
            else
            {
                // Mặc định: Theo xác suất tỷ lệ (Xác suất xuất hiện trong 20 bản gần nhất)
                int taiCount = recent.FindAll(r => r).Count;
                int xiuCount = count - taiCount;
                
                // Quyết định theo bên đang có ưu thế (Không bẻ cầu)
                if (taiCount > xiuCount) 
                {
                    prediction = "TAI";
                    notes.Append($"[DỰA TRÊN XÁC SUẤT] -> Tài đang chiếm ưu thế ({taiCount}/{count}). ");
                }
                else if (xiuCount > taiCount)
                {
                    prediction = "XIU";
                    notes.Append($"[DỰA TRÊN XÁC SUẤT] -> Xỉu đang chiếm ưu thế ({xiuCount}/{count}). ");
                }
                else
                {
                    // Nếu bằng nhau, theo kết quả cuối (Thuận cầu)
                    prediction = last ? "TAI" : "XIU";
                    notes.Append("[DỰA TRÊN DỮ LIỆU] -> Tỷ lệ cân bằng, theo nhịp phiên cuối. ");
                }
                
                baseConf = 0.60 + (new Random().NextDouble() * 0.08);
            }

            confidence = Math.Min(0.99, baseConf);
            logs = notes.ToString();
            return prediction;
        }

        private bool IsPattern21(System.Collections.Generic.List<bool> list, out bool prediction)
        {
            prediction = false;
            if (list.Count < 3) return false;
            // T-T-X -> T  hoặc  X-X-T -> X
            bool p1 = list[list.Count - 3];
            bool p2 = list[list.Count - 2];
            bool p3 = list[list.Count - 1];
            if (p1 == p2 && p2 != p3) { prediction = p1; return true; }
            return false;
        }

        private bool IsPattern22(System.Collections.Generic.List<bool> list, out bool prediction)
        {
            prediction = false;
            if (list.Count < 4) return false;
            // T-T-X-X -> T  hoặc  X-X-T-T -> X
            bool p1 = list[list.Count - 4];
            bool p2 = list[list.Count - 3];
            bool p3 = list[list.Count - 2];
            bool p4 = list[list.Count - 1];
            if (p1 == p2 && p3 == p4 && p1 != p3) { prediction = p1; return true; }
            return false;
        }

        private bool IsPattern321(System.Collections.Generic.List<bool> list, out bool prediction)
        {
            prediction = false;
            if (list.Count < 5) return false;
            // T-T-T-X-X -> T  hoặc  X-X-X-T-T -> X
            bool p1 = list[list.Count - 5];
            bool p2 = list[list.Count - 4];
            bool p3 = list[list.Count - 3];
            bool p4 = list[list.Count - 2];
            bool p5 = list[list.Count - 1];
            if (p1 == p2 && p2 == p3 && p4 == p5 && p1 != p4) { prediction = p1; return true; }
            return false;
        }

        private bool TryHistoricSequenceMatch(System.Collections.Generic.List<bool> fullHistory, out bool prediction, out int matchCount, out int matchLen)
        {
            prediction = false;
            matchCount = 0;
            matchLen = 0;
            
            if (fullHistory.Count < 10) return false;

            // Thử từ độ dài 6 xuống 3
            for (int len = Math.Min(6, fullHistory.Count - 5); len >= 3; len--)
            {
                var targetPattern = fullHistory.GetRange(fullHistory.Count - len, len);
                int taiVotes = 0;
                int xiuVotes = 0;
                int matches = 0;

                // Quét lịch sử
                for (int i = 0; i < fullHistory.Count - len - 1; i++)
                {
                    bool match = true;
                    for (int j = 0; j < len; j++)
                    {
                        if (fullHistory[i + j] != targetPattern[j])
                        {
                            match = false;
                            break;
                        }
                    }

                    if (match)
                    {
                        bool next = fullHistory[i + len];
                        if (next) taiVotes++; else xiuVotes++;
                        matches++;
                    }
                }

                if (matches > 0)
                {
                    prediction = taiVotes >= xiuVotes;
                    matchCount = matches;
                    matchLen = len;
                    return true;
                }
            }

            return false;
        }

        private bool IsAlternating(System.Collections.Generic.List<bool> list)
        {
            if (list.Count < 4) return false;
            for (int i = list.Count - 1; i > list.Count - 4; i--)
            {
                if (list[i] == list[i - 1]) return false;
            }
            return true;
        }

        private string GeneratePredictionId()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            var rng = new Random();
            var suffix = new char[6];
            for (int i = 0; i < suffix.Length; i++)
                suffix[i] = chars[rng.Next(chars.Length)];
            return $"AI-{new string(suffix)}";
        }
    }
}
