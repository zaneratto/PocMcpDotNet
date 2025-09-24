using System.Text.Json;
using System.Text.Json.Serialization;

namespace Pedagio.Mcp.Server.Models
{
    public class JsonRpcRequest
    {
        [JsonPropertyName("jsonrpc")]
        public string Jsonrpc { get; set; } = "2.0";

        [JsonPropertyName("method")]
        public string Method { get; set; } = string.Empty;

        // o params do JSON vem como objeto dinâmico; mantemos como JsonElement
        [JsonPropertyName("params")]
        public JsonElement Params { get; set; }

        [JsonPropertyName("id")]
        public string? Id { get; set; }
    }

    public class JsonRpcResponse
    {
        [JsonPropertyName("jsonrpc")]
        public string Jsonrpc { get; set; } = "2.0";

        // O resultado é um objeto arbitrário, então JsonElement também funciona
        [JsonPropertyName("result")]
        public JsonElement? Result { get; set; }

        [JsonPropertyName("error")]
        public JsonElement? Error { get; set; }

        [JsonPropertyName("id")]
        public string? Id { get; set; }
    }
}
