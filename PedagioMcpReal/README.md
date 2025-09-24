Pedagio MCP - Real (JSON-RPC) - Demo
===================================

Conteúdo:
- Pedagio.Mcp.Server (ASP.NET Core) -> serve JSON-RPC over HTTP (/rpc) and WebSocket (/ws)
- Pedagio.Mcp.Client (Console) -> demo for HTTP RPC and WebSocket streaming

Requisitos:
- .NET 7 SDK

Como rodar (terminal):
1) Abra um terminal na pasta onde você extraiu este projeto.
2) Restaure pacotes: dotnet restore
3) Rode o servidor:
   dotnet run --project Pedagio.Mcp.Server
   - O servidor espera um API key default: 'changeme-123456'. Você pode alterar no Program.cs ou definir variável de ambiente ASPNETCORE_{} (use appsettings for produção).

4) Em outro terminal, rode o cliente:
   dotnet run --project Pedagio.Mcp.Client
   - Para demo WS: dotnet run --project Pedagio.Mcp.Client -- ws

Autenticação:
- Para todas as chamadas (HTTP e WS) passe header: Authorization: Bearer changeme-123456

Observações:
- Implementação de demonstração com heurísticas simples de NLP.
- Contexto em memória: ContextManager guarda mensagens por contextId.
- WebSocket implementa notificações parciais (method = 'response.partial') e envia resultado final com 'result' and 'id' fields.
- Este projeto foi preparado para rodar localmente e demonstrar um MCP-like server compatível com JSON-RPC 2.0 e streaming via WebSocket.
