# Insight Assist™ Chat

A full-stack AI chat application built with **React + JavaScript**, **ASP.NET Core Web API (.NET 10)**, **SQL Server**, and **Ollama**. The application supports authenticated conversations, AI-generated responses, and conversation branching so users can edit an earlier message and continue on a new branch without overwriting the original conversation path.

## Technology stack

| Area | Technology |
|---|---|
| Frontend | React 19, JavaScript, Vite, React Router, Axios, Lucide React |
| Backend | ASP.NET Core Web API, .NET 10, C# |
| Data | SQL Server, Entity Framework Core 10 |
| Authentication | JWT bearer authentication |
| Local AI inference | Ollama (`phi3:mini` by default) |

## Repository layout

```text
Insight-Assist-Chat/
├── frontend/                 # React + Vite application
│   ├── public/
│   ├── src/
│   ├── .env.example
│   └── package.json
├── backend/                  # .NET solution
│   ├── AIChatbot.API/
│   ├── AIChatbot.Application/
│   ├── AIChatbot.Domain/
│   ├── AIChatbot.Infrastructure/
│   └── AIChatbot.slnx
├── .gitignore
└── README.md
```

## Prerequisites

Install the following before running the application:

- .NET 10 SDK
- Node.js (LTS) and npm
- SQL Server or SQL Server LocalDB
- Ollama
- Git

## 1. Configure Ollama

Start Ollama and download the configured model:

```bash
ollama pull phi3:mini
```

The backend configuration defaults to `http://localhost:11434/` and model `phi3:mini`. Update the `Ollama` section in `backend/AIChatbot.API/appsettings.json` if your Ollama host or model differs.

## 2. Configure the backend

Open a terminal in the repository root.

Configure a JWT signing key using .NET User Secrets. Use a randomly generated secret with at least 32 bytes; do not commit it to source control.

```bash
cd backend/AIChatbot.API
dotnet user-secrets init
dotnet user-secrets set "Jwt:Key" "REPLACE_WITH_A_LONG_RANDOM_SECRET_OF_AT_LEAST_32_BYTES"
```

Check the SQL Server connection string in `backend/AIChatbot.API/appsettings.json`. The included development default uses SQL Server LocalDB:

```text
Server=(localdb)\mssqllocaldb;Database=AIChatbotDb;Trusted_Connection=True;MultipleActiveResultSets=True;TrustServerCertificate=True
```

Change `ConnectionStrings:DefaultConnection` for a different SQL Server instance. Keep production credentials and secrets in a secure configuration provider, not in committed JSON files.

Restore and build the solution:

```bash
cd ../
dotnet restore
dotnet build
```

Apply the EF Core migrations to the configured database:

```bash
dotnet ef database update --project AIChatbot.Infrastructure --startup-project AIChatbot.API
```

If the EF CLI is not installed, install a version compatible with EF Core 10:

```bash
dotnet tool install --global dotnet-ef --version 10.0.12
```

Run the API:

```bash
dotnet run --project AIChatbot.API --launch-profile https
```

The checked-in launch profile is configured for:

- HTTPS: `https://localhost:7148`
- HTTP: `http://localhost:5231`

## 3. Configure and run the frontend

In a second terminal:

```bash
cd frontend
npm install
```

Create a local `.env` file from the example:

**Windows PowerShell**

```powershell
Copy-Item .env.example .env
```

**macOS / Linux**

```bash
cp .env.example .env
```

The default API URL is:

```env
VITE_API_BASE_URL=https://localhost:7148/api
```

Start the Vite development server:

```bash
npm run dev
```

Use the local URL printed by Vite in the terminal.

## Useful commands

### Frontend

```bash
npm run dev       # Start development server
npm run build     # Create production build in dist/
npm run preview   # Preview production build
npm run lint      # Run ESLint
```

### Backend

```bash
dotnet restore
dotnet build
dotnet run --project AIChatbot.API --launch-profile https
```

## Conversation branching

When a user edits an earlier message, the application creates a new conversation branch. The original branch remains available, and the user can navigate between available versions. The backend persists branch information through the `ConversationBranches` table, `Conversations.ActiveBranchId`, and `Messages.BranchId`.

## Security and configuration notes

- Never commit `.env`, JWT signing keys, database passwords, API keys, or other credentials.
- `.env.example` is a template only; create a local `.env` for development.
- Use HTTPS and secure secret storage outside local development.
- Review dependency vulnerability warnings and update affected packages to patched compatible versions.
- Back up the database before applying schema migrations to an existing environment.

## Troubleshooting

- **Frontend cannot reach the API:** confirm the API is running and `VITE_API_BASE_URL` matches the API URL and port.
- **HTTPS certificate warning:** trust the local ASP.NET Core development certificate with `dotnet dev-certs https --trust`.
- **JWT configuration error:** confirm `Jwt:Key` is set in User Secrets and is at least 32 bytes.
- **Ollama connection/model error:** confirm Ollama is running and `phi3:mini` is available using `ollama list`.
- **Database connection error:** verify SQL Server is running and the configured connection string points to the intended database.

## License

Add the appropriate license and ownership details before making this repository public.
