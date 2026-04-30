# SmithStyleApp

Full-stack web application with ASP.NET Core 8 backend + React frontend.

## Technology Stack

### Backend
- **.NET 8.0** - Target framework
- **ASP.NET Core** - Web API
- **HTTPS** - Enforced secure connections

### Frontend
- **Vite** - Build tool
- **React 18** - UI framework
- **TypeScript** - Type-safe JavaScript
- **Tailwind CSS** - Utility-first CSS framework

## Architecture

```
SmithStyleApp/
├── Backend/
│   ├── SmithStyleApp.csproj
│   ├── Program.cs              # Entry point & DI
│   └── Models/                 # Domain models
├── Frontend/                  # Vite + React + TS
│   ├── src/
│   ├── index.html
│   ├── package.json
│   ├── tsconfig.json
│   ├── vite.config.ts
│   └── tailwind.config.js
└── wwwroot/                   # Static assets
```

## Getting Started

### Backend
```bash
dotnet restore
dotnet build
dotnet run
```

### Frontend
```bash
cd SmithStyleApp
npm install
npm run dev
```

Access at `https://localhost:7000` (backend) or Vite dev server port.

## API Configuration

Backend API endpoint configured in `Program.cs:8`:
```csharp
client.BaseAddress = new Uri("https://localhost:7073/api/");
```

## Environment

- Development: Exception handler enabled, HTTPS redirection active
- Production: Exception handler at `/Error`, HSTS enabled

## Key Patterns

- **SPA + API** - Separate frontend and backend
- **Proxy integration** - Vite proxy to backend API
- **HttpClient** - Named client pattern for API calls
- **Tailwind** - Utility-first styling with custom config