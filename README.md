# TaskFlow

TaskFlow is a Blazor Server kanban app built with .NET 10, ASP.NET Core Identity, EF Core, and SQL Server. It gives each signed-in user a private task board with simple authentication, task management, and a workflow organized by status.

## Overview

The app is designed as a small, practical starter project for authenticated task tracking. Users can register with an email and password, sign in, and manage their own tasks on a three-column board:

- Backlog
- In progress
- Done

Each task belongs to the currently signed-in user, so board data is isolated per account.

## Features

- Per-user kanban board for managing tasks
- Local account registration and sign-in with ASP.NET Core Identity
- Task creation, editing, deletion, and status changes
- Search and priority filtering
- Blazor Server interactive UI with a live authenticated experience
- EF Core persistence backed by SQL Server

## Tech Stack

- .NET 10
- Blazor Server
- ASP.NET Core Identity
- Entity Framework Core
- SQL Server
- Bootstrap 5

## Getting Started

### Prerequisites

- .NET 10 SDK
- SQL Server or SQL Server Express

### Configuration

The app uses the `DefaultConnection` connection string for `ApplicationDbContext`.

By default, the project reads configuration from:

- `TaskFlowApp/appsettings.json`
- `TaskFlowApp/appsettings.Development.json`
- user secrets for local development

Update the connection string in `TaskFlowApp/appsettings.json` or set it through user secrets so it points to a SQL Server instance available on your machine.

Example default connection string:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=TaskFlowDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
}
```

### Run Locally

From the repository root:

```bash
dotnet restore TaskFlow.slnx
dotnet build TaskFlow.slnx
dotnet run --project TaskFlowApp
```

Then open the local URL shown in the console output.

### First-Run Behavior

In development, the app applies EF Core migrations automatically on startup. That means if your database server is reachable and the connection string is valid, the app will create or update the schema when it starts.

## How It Works

- `TaskFlowApp/Components/Pages/Board.razor` renders the authenticated task board UI
- `TaskFlowApp/Services/TaskService.cs` contains task CRUD and filtering logic
- `TaskFlowApp/Data/ApplicationDbContext.cs` manages Identity and task persistence
- `TaskFlowApp/Program.cs` wires up Blazor Server, Identity, EF Core, and middleware

The board is only available to authenticated users. Anonymous users can access the landing page, then register or sign in to manage tasks.

## Project Structure

```text
TaskFlow/
|- TaskFlowApp/
|  |- Components/
|  |- Data/
|  |- Services/
|  |- wwwroot/
|  |- Program.cs
|  `- TaskFlowApp.csproj
|- ARCHITECTURE.md
`- README.md
```

Key places to explore:

- `ARCHITECTURE.md` for a deeper walkthrough of the app design
- `TaskFlowApp/Program.cs` for startup and middleware configuration
- `TaskFlowApp/Components/Pages/Board.razor` for the main board experience
- `TaskFlowApp/Services/TaskService.cs` for task behavior and ownership rules
- `TaskFlowApp/Data/` for the EF Core model and migrations

## Authentication Notes

- The app uses local accounts only
- New users can register and are signed in immediately after success
- Confirmed email is not required
- The development email sender is a no-op placeholder

## Development Notes

- The current setup is optimized for local development and learning
- Status code pages re-execute to `/not-found`
- Production uses the `/Error` page and HSTS
- The project includes EF Core migrations under `TaskFlowApp/Data/Migrations`

## Architecture Reference

For a more detailed breakdown of routing, rendering, services, data flow, and Identity behavior, see `ARCHITECTURE.md`.
