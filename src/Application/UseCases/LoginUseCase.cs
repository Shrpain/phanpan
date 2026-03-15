using System;
using PanbotWin.Domain.Entities;
using PanbotWin.Domain.Interfaces;

namespace PanbotWin.Application.UseCases
{
    /// <summary>
    /// Use case thực hiện đăng nhập người dùng.
    /// Tổng hợp validation và gọi dịch vụ xác thực.
    /// </summary>
    public class LoginUseCase
    {
        private readonly IAuthenticationService _authService;
        private readonly ILogger _logger;

        public LoginUseCase(IAuthenticationService authService, ILogger logger)
        {
            _authService = authService ?? throw new ArgumentNullException(nameof(authService));
            _logger      = logger      ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Thực hiện đăng nhập với thông tin đầu vào.
        /// </summary>
        /// <param name="credentials">Thông tin đăng nhập bao gồm username, password, captcha</param>
        /// <returns>Kết quả đăng nhập với trạng thái và thông báo lỗi nếu có</returns>
        public LoginResult Execute(UserCredentials credentials)
        {
            if (credentials == null)
            {
                _logger.LogError("Đăng nhập thất bại: thông tin đăng nhập là null");
                return Fail("Thông tin đăng nhập không hợp lệ");
            }

            if (string.IsNullOrWhiteSpace(credentials.Username))
                return Fail("Vui lòng nhập tên đăng nhập");

            if (string.IsNullOrWhiteSpace(credentials.Password))
                return Fail("Vui lòng nhập mật khẩu");

            if (string.IsNullOrWhiteSpace(credentials.Captcha))
                return Fail("Vui lòng nhập mã xác nhận (captcha)");

            var success = _authService.Authenticate(
                credentials.Username,
                credentials.Password,
                credentials.Captcha);

            if (success)
            {
                _logger.LogInfo($"LoginUseCase: đăng nhập thành công cho '{credentials.Username}'");
                return new LoginResult { Success = true };
            }

            _logger.LogWarning($"LoginUseCase: đăng nhập thất bại cho '{credentials.Username}'");
            return Fail("Đăng nhập thất bại — thông tin không hợp lệ");
        }

        // ── Private Helpers ──────────────────────────────────────────────────────
        private static LoginResult Fail(string message) =>
            new LoginResult { Success = false, ErrorMessage = message };
    }
}
