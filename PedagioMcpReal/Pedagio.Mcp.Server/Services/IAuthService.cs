namespace Pedagio.Mcp.Server.Services
{
    public interface IAuthService
    {
        Task<bool> IsAuthorizedAsync(string? authHeader);
    }
}
