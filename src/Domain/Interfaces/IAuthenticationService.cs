namespace PanbotWin.Domain.Interfaces
{
    /// <summary>
    /// Interface for authentication service
    /// </summary>
    public interface IAuthenticationService
    {
        bool Authenticate(string username, string password, string captcha);
        bool IsAuthenticated { get; }
        void Logout();
    }
}
