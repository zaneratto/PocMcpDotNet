namespace Pedagio.Mcp.Server.Services
{
    public interface IContextManager
    {
        string CreateContext();
        void Set(string contextId, string key, object value);
        T? Get<T>(string contextId, string key);
        void AppendMessage(string contextId, string message);
        IEnumerable<string> GetMessages(string contextId);
    }
}
