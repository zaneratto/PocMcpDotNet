using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

using Pedagio.Mcp.Server.Services;

namespace Pedagio.Mcp.Server.Utils
{
    public class WebSocketJsonRpcHandler
    {
        private readonly WebSocket _webSocket;
        private readonly IServiceProvider _services;
        private readonly ITollService _tollService;
        private readonly IContextManager _ctx;
        private readonly CancellationToken _ct = CancellationToken.None;

        public WebSocketJsonRpcHandler(WebSocket webSocket, IServiceProvider services)
        {
            _webSocket = webSocket;
            _services = services;
            _tollService = services.GetRequiredService<ITollService>();
            _ctx = services.GetRequiredService<IContextManager>();
        }

        public async Task ProcessMessagesAsync()
        {
            var buffer = new byte[8192];
            while (_webSocket.State == WebSocketState.Open)
            {
                var result = await _webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), _ct);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    await _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "closing", _ct);
                    break;
                }

                var count = result.Count;
                while (!result.EndOfMessage)
                {
                    if (count >= buffer.Length) break;
                    result = await _webSocket.ReceiveAsync(new ArraySegment<byte>(buffer, count, buffer.Length - count), _ct);
                    count += result.Count;
                }

                var msg = Encoding.UTF8.GetString(buffer, 0, count);
                try
                {
                    var doc = JsonSerializer.Deserialize<JsonDocument>(msg);
                    if (doc == null) continue;

                    var root = doc.RootElement;
                    if (!root.TryGetProperty("method", out var methodEl)) continue;
                    if (methodEl.GetString() != "mcp.query") continue;

                    var id = root.TryGetProperty("id", out var idEl) ? idEl : default;
                    var @params = root.TryGetProperty("params", out var p) ? p : default;

                    var text = @params.ValueKind == JsonValueKind.Object && @params.TryGetProperty("text", out var t)
                        ? t.GetString() ?? ""
                        : "";

                    var contextId = @params.ValueKind == JsonValueKind.Object && @params.TryGetProperty("contextId", out var c)
                        ? c.GetString()
                        : null;

                    if (string.IsNullOrWhiteSpace(contextId))
                        contextId = _ctx.CreateContext();

                    _ctx.AppendMessage(contextId, text);

                    // Step 1: acknowledgment
                    await SendAsync(new { jsonrpc = "2.0", method = "response.partial", @params = new { stage = 1, message = "processando...", contextId } });
                    await Task.Delay(300);

                    // Step 2: detect intent
                    var lower = text.ToLowerInvariant();
                    var intent = "Unknown";
                    if (lower.Contains("listar") || lower.Contains("quais") || lower.Contains("existem")) intent = "ListTolls";
                    if (lower.Contains("valor") || lower.Contains("preço") || lower.Contains("quanto")) intent = "GetPrice";

                    await SendAsync(new { jsonrpc = "2.0", method = "response.partial", @params = new { stage = 2, intent, contextId } });
                    await Task.Delay(300);

                    var responseObj = new Dictionary<string, object?>();

                    if (intent == "ListTolls")
                    {
                        responseObj["intent"] = "ListTolls";
                        string? road = null;
                        foreach (var part in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                            if (part.StartsWith("BR-", StringComparison.InvariantCultureIgnoreCase))
                                road = part.ToUpperInvariant();

                        IEnumerable<object> results = !string.IsNullOrEmpty(road)
                            ? _tollService.GetByRoad(road).Select(t => new { t.Id, t.Name, t.Road, t.Location, t.Price })
                            : _tollService.GetAll().Select(t => new { t.Id, t.Name, t.Road, t.Location, t.Price });

                        responseObj["result"] = results;
                        responseObj["rawAnswer"] = !string.IsNullOrEmpty(road)
                            ? $"Encontrei {results.Count()} pedágio(s) na {road}."
                            : $"Encontrei {results.Count()} pedágio(s).";

                        if (!string.IsNullOrEmpty(road))
                            responseObj["detectedEntities"] = new Dictionary<string, string> { { "road", road } };
                    }
                    else if (intent == "GetPrice")
                    {
                        responseObj["intent"] = "GetPrice";
                        var tolls = _tollService.GetAll();
                        var matches = tolls.Where(t => text.Contains(t.Name, StringComparison.InvariantCultureIgnoreCase)
                                                      || text.Contains(t.Road, StringComparison.InvariantCultureIgnoreCase))
                                           .ToList();

                        if (matches.Any())
                        {
                            responseObj["detectedEntities"] = new Dictionary<string, string> { { "toll", matches.First().Name } };
                            responseObj["result"] = matches.Select(m => new { m.Id, m.Name, m.Price });
                            responseObj["rawAnswer"] = $"O preço do pedágio {matches.First().Name} é R$ {matches.First().Price:0.00}.";
                        }
                        else
                        {
                            responseObj["rawAnswer"] = "Não consegui identificar qual pedágio você quer — tente citar o nome ou a rodovia (ex: BR-101).";
                            responseObj["result"] = Array.Empty<object>();
                        }
                    }
                    else
                    {
                        responseObj["intent"] = "Unknown";
                        responseObj["rawAnswer"] = "Desculpe — não entendi a sua pergunta.";
                        responseObj["result"] = Array.Empty<object>();
                    }

                    await SendAsync(new { jsonrpc = "2.0", result = responseObj, id });
                }
                catch
                {
                    // ignore malformed messages
                }
            }
        }

        private async Task SendAsync(object obj)
        {
            var json = JsonSerializer.Serialize(obj);
            var bytes = Encoding.UTF8.GetBytes(json);
            await _webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, _ct);
        }
    }
}
