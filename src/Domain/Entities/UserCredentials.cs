using System;

namespace PanbotWin.Domain.Entities
{
    /// <summary>
    /// Represents user credentials for authentication
    /// </summary>
    public class UserCredentials
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Captcha { get; set; } = string.Empty;
    }
}
