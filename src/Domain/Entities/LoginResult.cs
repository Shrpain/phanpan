using System;

namespace PanbotWin.Domain.Entities
{
    /// <summary>
    /// Kết quả sau khi thực hiện đăng nhập
    /// </summary>
    public class LoginResult
    {
        /// <summary>Đăng nhập thành công hay không</summary>
        public bool Success { get; set; }

        /// <summary>Thông báo lỗi nếu thất bại (rỗng nếu thành công)</summary>
        public string ErrorMessage { get; set; } = string.Empty;

        /// <summary>Thời điểm thực hiện đăng nhập</summary>
        public DateTime Timestamp { get; set; } = DateTime.Now;
    }
}
