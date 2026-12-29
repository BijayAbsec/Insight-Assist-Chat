# Insight Assist - Conversation Branches

## What changed
- Editing a user message creates a new branch instead of deleting later messages.
- The original branch and its messages remain stored in SQL Server.
- The active branch is selected per conversation.
- The chat header displays Version N of M when multiple branches exist.
- Previous/next version controls switch the active branch and reload its messages.

## Database migration
Back up the database before applying any schema migration.

From the folder containing the backend solution/projects, run:

```bash
dotnet ef database update --project AIChatbot.Infrastructure --startup-project AIChatbot.API
```

The migration `20261229120000_AddConversationBranches` creates the branch table and assigns every existing conversation and message to an Original branch. It does not delete existing messages.

If EF tools are not installed:
```bash
dotnet tool install --global dotnet-ef --version 10.0.12
```

## API additions
- `GET /api/conversations/{id}/branches`
- `PUT /api/conversations/{id}/branches/{branchId}/activate`

Existing message retrieval returns messages from the active branch only.

## Important validation
The source changes were inspected and frontend JS/JSX syntax parsing passed. A full .NET build and end-to-end SQL Server/Ollama test could not be run in this environment because the .NET SDK and SQL Server are not available. Please build and test in Visual Studio before deploying.
