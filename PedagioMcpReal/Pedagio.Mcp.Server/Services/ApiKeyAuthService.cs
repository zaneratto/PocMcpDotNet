namespace Pedagio.Mcp.Server.Services
{
    public class ApiKeyAuthService : IAuthService
    {
        private readonly IConfiguration _config;
        public ApiKeyAuthService(IConfiguration config)
        {
            _config = config;
        }

        public Task<bool> IsAuthorizedAsync(string? authHeader)
        {
            if (string.IsNullOrWhiteSpace(authHeader)) return Task.FromResult(false);
            // Expect header "Bearer {key}"
            var parts = authHeader.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2) return Task.FromResult(false);
            var key = parts[1];
            var configured = _config["Mcp:ApiKey"];
            return Task.FromResult(!string.IsNullOrEmpty(configured) && configured == key);
        }
    }
}
