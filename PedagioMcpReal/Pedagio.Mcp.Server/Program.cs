using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Pedagio.Mcp.Server.Services;
using Pedagio.Mcp.Server.Utils;

using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Definir porta explicitamente para 52101
builder.WebHost.UseUrls("http://localhost:52101");

// Chave de API
var apiKey = "changeme-123456";

// Registrar serviços
builder.Services.AddSingleton<ITollService, TollService>();
builder.Services.AddSingleton<IContextManager, ContextManager>();

// Criar implementação direta de IAuthService apenas no program.cs
builder.Services.AddSingleton<IAuthService>(sp => new AuthServiceInline(apiKey));

builder.Services.AddControllers().AddJsonOptions(opt =>
{
    opt.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    opt.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();
app.UseWebSockets();

// Middleware HTTP para autenticação API key
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/rpc"))
    {
        var authHeader = context.Request.Headers["Authorization"].ToString();
        var authSvc = context.RequestServices.GetRequiredService<IAuthService>();

        if (!await authSvc.IsAuthorizedAsync(authHeader))
        {
            context.Response.StatusCode = 401;
            await context.Response.WriteAsync("Unauthorized - invalid API key");
            return;
        }
    }
    await next();
});

app.MapControllers();

// WebSocket endpoint
app.Map("/ws", async context =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = 400;
        await context.Response.WriteAsync("WebSocket connections only.");
        return;
    }

    var authHeader = context.Request.Headers["Authorization"].ToString();
    var authSvc = context.RequestServices.GetRequiredService<IAuthService>();
    if (!await authSvc.IsAuthorizedAsync(authHeader))
    {
        context.Response.StatusCode = 401;
        await context.Response.WriteAsync("Unauthorized - invalid API key");
        return;
    }

    var ws = await context.WebSockets.AcceptWebSocketAsync();
    var wsHandler = new WebSocketJsonRpcHandler(ws, context.RequestServices);
    await wsHandler.ProcessMessagesAsync();
});

app.Run();

// Implementação inline simples de IAuthService
internal class AuthServiceInline : IAuthService
{
    private readonly string _apiKey;

    public AuthServiceInline(string apiKey) => _apiKey = apiKey;

    public Task<bool> IsAuthorizedAsync(string authHeader)
    {
        if (authHeader.StartsWith("Bearer ")) authHeader = authHeader.Substring(7).Trim();
        return Task.FromResult(authHeader == _apiKey);
    }
}
