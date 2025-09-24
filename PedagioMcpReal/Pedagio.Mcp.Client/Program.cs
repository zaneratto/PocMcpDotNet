    using System.Net.Http.Headers;
    using System.Net.Http.Json;
    using System.Net.WebSockets;
    using System.Text;
    using System.Text.Json;

    var apiKey = "changeme-123456";
    var httpBase = "http://localhost:52101/";

    Console.WriteLine("Digite sua pergunta:");
    var input = Console.ReadLine() ?? "Quais pedágios existem na BR-101?";

    // HTTP JSON-RPC
    using (var http = new HttpClient { BaseAddress = new Uri(httpBase) })
    {
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        var payload = new
        {
            jsonrpc = "2.0",
            method = "mcp.query",
            @params = new { text = input, contextId = (string?)null, stream = false },
            id = Guid.NewGuid().ToString()
        };

        var res = await http.PostAsJsonAsync("rpc", payload);

        if (!res.IsSuccessStatusCode)
        {
            Console.WriteLine($"HTTP Error: {res.StatusCode}");
            Console.WriteLine(await res.Content.ReadAsStringAsync());
        }
        else
        {
            var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
            Console.WriteLine("HTTP Response:\n" + JsonSerializer.Serialize(doc, new JsonSerializerOptions { WriteIndented = true }));
        }
    }

    // WebSocket streaming
    using (var ws = new ClientWebSocket())
    {
        ws.Options.SetRequestHeader("Authorization", $"Bearer {apiKey}");
        await ws.ConnectAsync(new Uri("ws://localhost:52101/ws"), CancellationToken.None);

        var req = new
        {
            jsonrpc = "2.0",
            method = "mcp.query",
            @params = new { text = input, contextId = (string?)null },
            id = Guid.NewGuid().ToString()
        };

        var msg = JsonSerializer.Serialize(req);
        await ws.SendAsync(Encoding.UTF8.GetBytes(msg), WebSocketMessageType.Text, true, CancellationToken.None);

        var buffer = new byte[8192];
        while (ws.State == WebSocketState.Open)
        {
            var res = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
            if (res.MessageType == WebSocketMessageType.Close) break;

            var text = Encoding.UTF8.GetString(buffer, 0, res.Count);
            Console.WriteLine("[WS] " + text);
        }
    }
