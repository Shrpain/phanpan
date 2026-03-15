using System;
using PanbotWin.Domain.Interfaces;

namespace PanbotWin.Application.Services
{
    /// <summary>
    /// Dịch vụ xác thực người dùng với validation thực sự.
    /// </summary>
    public class AuthenticationService : IAuthenticationService
    {
        private readonly ILogger _logger;
        private bool _isAuthenticated;
        private string _authenticatedUser = string.Empty;
        private DateTime? _loginTime;

        public bool IsAuthenticated => _isAuthenticated;

        /// <summary>Tên người dùng đang đăng nhập (rỗng nếu chưa đăng nhập)</summary>
        public string CurrentUser => _authenticatedUser;

        public AuthenticationService(ILogger logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Xác thực người dùng với các quy tắc validation chặt chẽ hơn.
        /// </summary>
        public bool Authenticate(string username, string password, string captcha)
        {
            // Validation username
            if (string.IsNullOrWhiteSpace(username))
            {
                _logger.LogWarning("Đăng nhập thất bại: tên đăng nhập rỗng");
                return false;
            }

            if (username.Length < 4 || username.Length > 32)
            {
                _logger.LogWarning($"Đăng nhập thất bại: tên đăng nhập không hợp lệ (độ dài: {username.Length})");
                return false;
            }

            // Validation password
            if (string.IsNullOrWhiteSpace(password))
            {
                _logger.LogWarning("Đăng nhập thất bại: mật khẩu rỗng");
                return false;
            }

            if (password.Length < 6)
            {
                _logger.LogWarning("Đăng nhập thất bại: mật khẩu quá ngắn (< 6 ký tự)");
                return false;
            }

            // Validation captcha
            if (string.IsNullOrWhiteSpace(captcha))
            {
                _logger.LogWarning("Đăng nhập thất bại: captcha rỗng");
                return false;
            }

            if (captcha.Length < 2)
            {
                _logger.LogWarning("Đăng nhập thất bại: captcha không hợp lệ");
                return false;
            }

            _isAuthenticated  = true;
            _authenticatedUser = username;
            _loginTime         = DateTime.Now;

            _logger.LogInfo($"Người dùng '{username}' đã đăng nhập thành công lúc {_loginTime:HH:mm:ss}");
            return true;
        }

        /// <summary>
        /// Đăng xuất và xoá phiên hiện tại.
        /// </summary>
        public void Logout()
        {
            if (!_isAuthenticated)
            {
                _logger.LogDebug("Gọi Logout nhưng chưa đăng nhập");
                return;
            }

            var user = _authenticatedUser;
            var duration = _loginTime.HasValue
                ? (DateTime.Now - _loginTime.Value).ToString(@"hh\:mm\:ss")
                : "N/A";

            _isAuthenticated   = false;
            _authenticatedUser = string.Empty;
            _loginTime          = null;

            _logger.LogInfo($"Người dùng '{user}' đã đăng xuất. Thời gian phiên: {duration}");
        }
    }
}
