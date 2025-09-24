using Microsoft.AspNetCore.Mvc;

using Pedagio.Mcp.Server.Models;
using Pedagio.Mcp.Server.Services;

using System.Text.Json;

[ApiController]
[Route("rpc")]
public class McpController : ControllerBase
{
    private readonly IContextManager _ctx;
    private readonly ITollService _tollService;

    public McpController(IContextManager ctx, ITollService tollService)
    {
        _ctx = ctx;
        _tollService = tollService;
    }

    [HttpPost]
    public IActionResult Post([FromBody] JsonRpcRequest req)
    {
        if (req == null)
            return BadRequest("Invalid JSON-RPC request");

        if (!string.Equals(req.Method, "mcp.query", StringComparison.OrdinalIgnoreCase))
            return BadRequest("method not supported");

        // Extrai parâmetros
        string text = string.Empty;
        string? contextId = null;

        if (req.Params.ValueKind == JsonValueKind.Object)
        {
            if (req.Params.TryGetProperty("text", out var t))
                text = t.GetString() ?? "";

            if (req.Params.TryGetProperty("contextId", out var c))
                contextId = c.GetString();
        }

        if (string.IsNullOrWhiteSpace(contextId))
            contextId = _ctx.CreateContext();

        _ctx.AppendMessage(contextId, text);

        // Resposta
        var lower = text.ToLowerInvariant();
        var responseObj = new Dictionary<string, object?>();

        if (lower.Contains("listar") || lower.Contains("quais") || lower.Contains("existem"))
        {
            responseObj["intent"] = "ListTolls";
            string? road = null;

            foreach (var part in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                if (part.StartsWith("BR-", StringComparison.InvariantCultureIgnoreCase))
                    road = part.ToUpperInvariant();

            var results = !string.IsNullOrEmpty(road)
                ? _tollService.GetByRoad(road).Select(t => new { t.Id, t.Name, t.Road, t.Location, t.Price })
                : _tollService.GetAll().Select(t => new { t.Id, t.Name, t.Road, t.Location, t.Price });

            responseObj["result"] = results;
            responseObj["rawAnswer"] = !string.IsNullOrEmpty(road)
                ? $"Encontrei {results.Count()} pedágio(s) na {road}."
                : $"Encontrei {results.Count()} pedágio(s).";

            if (!string.IsNullOrEmpty(road))
                responseObj["detectedEntities"] = new Dictionary<string, string> { { "road", road } };
        }
        else if (lower.Contains("valor") || lower.Contains("preço") || lower.Contains("quanto"))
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

        var resultNode = JsonSerializer.SerializeToElement(responseObj);

        var res = new JsonRpcResponse
        {
            Jsonrpc = "2.0",
            Result = resultNode,
            Id = req.Id
        };

        return Ok(res);
    }
}
