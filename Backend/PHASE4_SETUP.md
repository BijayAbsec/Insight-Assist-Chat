# Phase 4 - Local Ollama Chat Integration

This phase adds authenticated chat endpoints backed by the locally running Ollama model `phi3:mini`. User and assistant messages are stored in SQL Server using the existing Repository and Unit of Work.

## Prerequisites

- .NET 10 SDK
- SQL Server database with the Phase 1/2 migrations already applied
- Ollama running locally
- Model installed: `ollama pull phi3:mini`

## Configuration

`AIChatbot.API/appsettings.json` contains the local Ollama defaults:

```json
"Ollama": {
  "BaseUrl": "http://localhost:11434/",
  "Model": "phi3:mini",
  "TimeoutSeconds": 180
}
```

No cloud API key is used. If the API runs in a container or on another machine, change `BaseUrl` to an address reachable from that runtime.

## Run and verify Ollama

```powershell
ollama --version
ollama list
ollama run phi3:mini
```

Verify the local HTTP endpoint:

```powershell
Invoke-RestMethod http://localhost:11434/api/tags
```

## Run the API

From the `Backend` folder:

```powershell
dotnet restore AIChatbot.slnx
dotnet build AIChatbot.slnx
dotnet run --project AIChatbot.API
```

Authenticate through `POST /api/auth/login`, then click Swagger's **Authorize** control and provide the returned bearer token. The user must first create a conversation with `POST /api/conversations`.

## Chat endpoints

### Non-streaming chat

`POST /api/chat/conversations/{conversationId}/messages`

```json
{
  "content": "Explain dependency injection in ASP.NET Core."
}
```

The response contains the persisted user message and assistant message.

### Streaming chat (Server-Sent Events)

`POST /api/chat/conversations/{conversationId}/messages/stream`

Send the same JSON body. Each token is emitted as an SSE `data:` line containing a JSON string. The stream ends with `data: [DONE]`. An error is emitted as an `event: error` event.

## Conversation history

The latest 20 user/assistant messages in the selected conversation are sent to Ollama, in chronological order, along with a system instruction. The conversation must belong to the authenticated user. The user message is saved before generation; the assistant message is saved only after generation completes. If a streamed request is cancelled before completion, no partial assistant message is saved.

## Troubleshooting

- **Connection refused:** Start Ollama and confirm `http://localhost:11434/api/tags` responds.
- **Model not found:** Run `ollama pull phi3:mini` and verify with `ollama list`.
- **Slow response/timeout:** Increase `Ollama:TimeoutSeconds` (maximum accepted by this configuration is 600).
- **401:** Login and provide the JWT bearer token.
- **404:** Confirm the conversation exists and belongs to the logged-in user.

The container used to prepare this source package does not have the .NET SDK, so run the build command locally in Visual Studio or a .NET 10 terminal to confirm compilation in your environment.
