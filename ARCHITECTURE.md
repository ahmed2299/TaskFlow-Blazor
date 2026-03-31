# TaskFlow architecture

TaskFlow is a **Blazor Server** app (.NET 10) that combines **ASP.NET Core Identity** (local email/password accounts) with a **per-user kanban board** backed by **EF Core** and **SQL Server**.

## High-level diagram

```mermaid
flowchart LR
  subgraph host [Host]
    Program[Program.cs]
    App[App.razor]
    Routes[Routes.razor]
  end
  subgraph feature [Features]
    Board[Board.razor]
    AccountPages[Account pages]
  end
  subgraph backend [Backend]
    TaskSvc[TaskService]
    DbCtx[ApplicationDbContext]
    Identity[Identity]
  end
  Program --> App
  App --> Routes
  Routes --> Board
  Routes --> AccountPages
  Board --> TaskSvc
  TaskSvc --> DbCtx
  Program --> Identity
  AccountPages --> Identity
```

## Startup and HTTP pipeline

[`Program.cs`](TaskFlowApp/Program.cs) configures:

| Area | What runs |
|------|-----------|
| Razor Components | `AddRazorComponents()` + `AddInteractiveServerComponents()` |
| Auth UI | `AddCascadingAuthenticationState()`, `IdentityRedirectManager`, `IdentityRevalidatingAuthenticationStateProvider` |
| Authentication | Cookie auth via `AddAuthentication` / `AddIdentityCookies` |
| Database | `ApplicationDbContext` with SQL Server; `AddDatabaseDeveloperPageExceptionFilter()` |
| Identity | `AddIdentityCore<ApplicationUser>` with EF stores, `SignInManager`, default tokens |
| Email | `IdentityNoOpEmailSender` (no real email in dev) |
| Tasks | `ITaskService` → `TaskService` (scoped) |

Pipeline:

- **Development:** `UseMigrationsEndPoint()` for EF migrations UI.
- **Production:** exception handler → `/Error`, HSTS.
- **All:** status-code pages re-execute `/not-found`, HTTPS redirection, antiforgery.
- **Endpoints:** `MapStaticAssets()`, `MapRazorComponents<App>()` with interactive server render mode, `MapAdditionalIdentityEndpoints()` (see below).

## Rendering model and static assets

[`Components/App.razor`](TaskFlowApp/Components/App.razor) is the root HTML document. It loads:

- **Bootstrap 5** from a public CDN (stylesheet). Layout and account forms use Bootstrap utility and component classes.
- **App styles:** `app.css` and the scoped bundle `TaskFlowApp.styles.css` via the static asset pipeline.
- **Blazor:** `_framework/blazor.web.js`.

`PageRenderMode` is **Interactive Server** when `HttpContext.AcceptsInteractiveRouting()` is true; otherwise pages that do not require interactivity can render without a circuit.

[`Components/Routes.razor`](TaskFlowApp/Components/Routes.razor) hosts the Blazor `Router`. Matched routes render inside [`MainLayout.razor`](TaskFlowApp/Components/Layout/MainLayout.razor) by default.

## Routing and authorization

- **`AuthorizeRouteView`** wraps routed content. If the user is not authorized, [`RedirectToLogin.razor`](TaskFlowApp/Components/Account/Shared/RedirectToLogin.razor) performs a full navigation to `Account/Login` with `returnUrl` set to the current URI.
- **Anonymous** marketing-style pages (for example `/`) have no `[Authorize]` attribute.
- **Board** [`Board.razor`](TaskFlowApp/Components/Pages/Board.razor) uses `[Authorize]` and `@rendermode InteractiveServer` so task editing uses a live circuit.

## Layout

| Component | Role |
|-----------|------|
| [`MainLayout.razor`](TaskFlowApp/Components/Layout/MainLayout.razor) | Sidebar + main content; global Blazor error UI. |
| [`NavMenu.razor`](TaskFlowApp/Components/Layout/NavMenu.razor) | Home, Board; when signed in, user name and Logout; when not, Register/Login via `AuthorizeView`. |
| [`ReconnectModal.razor`](TaskFlowApp/Components/Layout/ReconnectModal.razor) | Shown when the SignalR circuit drops (Blazor Server). |

## Data layer

| Piece | Purpose |
|-------|---------|
| [`ApplicationUser`](TaskFlowApp/Data/ApplicationUser.cs) | Identity user type. |
| [`TaskItem`](TaskFlowApp/Data/TaskItem.cs) | Task entity: title, description, status, priority, owner id, timestamps. |
| [`WorkItemStatus`](TaskFlowApp/Data/WorkItemStatus.cs), [`TaskPriority`](TaskFlowApp/Data/TaskPriority.cs) | Enums for columns and badges. |
| [`ApplicationDbContext`](TaskFlowApp/Data/ApplicationDbContext.cs) | `IdentityDbContext<ApplicationUser>` + `DbSet<TaskItem>` and Fluent configuration. |
| `Data/Migrations/` | EF Core migrations. **Note:** older migrations may still define Identity tables for features removed from the UI (for example passkeys). Do not rewrite past migrations; optional future migrations can drop unused tables if you want a leaner schema. |

## Task feature

[`TaskService`](TaskFlowApp/Services/TaskService.cs) implements [`ITaskService`](TaskFlowApp/Services/ITaskService.cs):

- All operations are scoped by **`OwnerUserId`** (the signed-in user’s id).
- **List** supports optional search (title/description) and priority filter.
- **Create / update / delete** enforce ownership; updates refresh `UpdatedUtc`.

[`Board.razor`](TaskFlowApp/Components/Pages/Board.razor) obtains the user id from `AuthenticationStateProvider` (`ClaimTypes.NameIdentifier`), calls `ITaskService`, and renders three columns (Backlog, In progress, Done). It uses forms and modals for create/edit and inline status changes.

## Identity (minimal starter)

The app uses **local accounts only** (email + password): sign in, register, and sign out—enough for per-user tasks on the board. Account management (profile, email, password change), password reset, and email confirmation **pages** were removed for a smaller starter; [`IdentityNoOpEmailSender`](TaskFlowApp/Components/Account/IdentityNoOpEmailSender.cs) remains registered if you add real email later.

### Extra HTTP endpoint

[`IdentityComponentsEndpointRouteBuilderExtensions.cs`](TaskFlowApp/Components/Account/IdentityComponentsEndpointRouteBuilderExtensions.cs) maps:

- **`POST /Account/Logout`** — signs out and redirects to the posted `returnUrl` (used by the logout form in the nav).

Login and register are ordinary Razor pages that call `SignInManager` / `UserManager` in `@code`; they do not need extra mapped endpoints beyond logout.

### Authentication state

[`IdentityRevalidatingAuthenticationStateProvider.cs`](TaskFlowApp/Components/Account/IdentityRevalidatingAuthenticationStateProvider.cs) extends `RevalidatingServerAuthenticationStateProvider` to revalidate the user’s security stamp on a timer while an interactive circuit is connected.

### Account routes (Razor `@page`)

| Route | Purpose |
|-------|---------|
| `/Account/Login` | Sign in (password). |
| `/Account/Register` | Create account; signs in immediately after success (no confirmation email flow). |
| `/Account/Logout` | Form POST target; handler is `POST /Account/Logout` above. |
| `/Account/Lockout` | Shown when login detects a locked-out account. |
| `/Account/AccessDenied` | Typical `[Authorize]` failure page. |

Shared pieces under `Components/Account/Shared` include [`RedirectToLogin.razor`](TaskFlowApp/Components/Account/Shared/RedirectToLogin.razor) and [`StatusMessage.razor`](TaskFlowApp/Components/Account/Shared/StatusMessage.razor).

## Supporting pages

| Page | Route | Role |
|------|-------|------|
| [`Home.razor`](TaskFlowApp/Components/Pages/Home.razor) | `/` | Landing; links to register and board. |
| [`NotFound.razor`](TaskFlowApp/Components/Pages/NotFound.razor) | `/not-found` | 404 content (also used by status-code middleware). |
| [`Error.razor`](TaskFlowApp/Components/Pages/Error.razor) | `/Error` | Error boundary / production error page. |

## Configuration

Connection string **`DefaultConnection`** in `appsettings.json` / user secrets points at the SQL Server instance used by `ApplicationDbContext`.
