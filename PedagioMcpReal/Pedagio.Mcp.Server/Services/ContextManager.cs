using System.Collections.Concurrent;

namespace Pedagio.Mcp.Server.Services
{
    public class ContextManager : IContextManager
    {
        private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, object>> _store = new();
        private readonly ConcurrentDictionary<string, List<string>> _messages = new();

        public string CreateContext()
        {
            var id = Guid.NewGuid().ToString("N");
            _store.TryAdd(id, new ConcurrentDictionary<string, object>());
            _messages.TryAdd(id, new List<string>());
            return id;
        }

        public void Set(string contextId, string key, object value)
        {
            if (!_store.ContainsKey(contextId)) _store.TryAdd(contextId, new ConcurrentDictionary<string, object>());
            _store[contextId][key] = value;
        }

        public T? Get<T>(string contextId, string key)
        {
            if (!_store.TryGetValue(contextId, out var dict)) return default;
            if (dict.TryGetValue(key, out var val) && val is T t) return t;
            return default;
        }

        public void AppendMessage(string contextId, string message)
        {
            if (!_messages.TryGetValue(contextId, out var list)) {
                list = new List<string>();
                _messages[contextId] = list;
            }
            list.Add(message);
        }

        public IEnumerable<string> GetMessages(string contextId)
        {
            if (!_messages.TryGetValue(contextId, out var list)) return Enumerable.Empty<string>();
            return list.ToList();
        }
    }
}
