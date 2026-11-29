# Cirreum.Runtime.Wasm.Msal

[![NuGet Version](https://img.shields.io/nuget/v/Cirreum.Runtime.Wasm.Msal.svg?style=flat-square&labelColor=1F1F1F&color=003D8F)](https://www.nuget.org/packages/Cirreum.Runtime.Wasm.Msal/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/Cirreum.Runtime.Wasm.Msal.svg?style=flat-square&labelColor=1F1F1F&color=003D8F)](https://www.nuget.org/packages/Cirreum.Runtime.Wasm.Msal/)
[![GitHub Release](https://img.shields.io/github/v/release/cirreum/Cirreum.Runtime.Wasm.Msal?style=flat-square&labelColor=1F1F1F&color=FF3B2E)](https://github.com/cirreum/Cirreum.Runtime.Wasm.Msal/releases)
[![License](https://img.shields.io/badge/license-MIT-F2F2F2?style=flat-square&labelColor=1F1F1F)](https://github.com/cirreum/Cirreum.Runtime.Wasm.Msal/blob/main/LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10.0-003D8F?style=flat-square&labelColor=1F1F1F)](https://dotnet.microsoft.com/)

**Seamless Azure Entra ID authentication for Blazor WebAssembly applications**

## Overview

**Cirreum.Runtime.Wasm.Msal** provides a fluent API for integrating Microsoft Authentication Library (MSAL) with Blazor WebAssembly applications in the Cirreum Framework. It simplifies Azure Entra ID authentication setup for both workforce (internal) and external identity (CIAM) scenarios, with optional Microsoft Graph integration for user profile enrichment.

## Features

- **Workforce & External Identity** - First-class support for Entra ID workforce tenants and Entra External ID (CIAM)
- **Dynamic Authentication** - Runtime tenant resolution for multi-tenant SaaS applications
- **Microsoft Graph Integration** - Profile enrichment with configurable depth (minimal, extended, or custom)
- **Fluent Builder API** - Chainable configuration methods with IntelliSense support
- **Session Monitoring** - Track user activity and API calls with configurable timeouts
- **Built-in `custom*` Claim Canonicalization** - Provisioned claims (`customRoles`, `customName`, ...) automatically alias to their native names during authentication — no extender required
- **Claims Extensibility** - Custom claims transformations via `IClaimsExtender` for advanced scenarios
- **Authorization Policies** - Pre-configured role-based policies with easy customization
- **WASM Optimized** - Source-generated logging for minimal bundle size

## Installation

```bash
dotnet add package Cirreum.Runtime.Wasm.Msal
```

## Quick Start

### Workforce Authentication

```csharp
var builder = DomainApplication.CreateBuilder(args);

builder.AddEntraAuth(
    tenantId: "your-tenant-id",  // or "common" for multi-tenant
    clientId: "your-client-id"
);

await builder.BuildAndRunAsync<App>();
```

### External Identity (CIAM)

```csharp
builder.AddEntraExternalAuth(
    domain: "your-tenant",       // e.g., "contoso" for contoso.ciamlogin.com
    clientId: "your-client-id"
);
```

## Microsoft Graph Integration

### Minimal Enrichment

Basic user profile data with `User.Read` scope only:

```csharp
builder.AddEntraAuth("tenant-id", "client-id")
    .AddGraphServices()
    .WithMinimalGraphEnrichment();
```

### Extended Enrichment

Comprehensive profile including mailbox settings, organization, and directory memberships:

```csharp
builder.AddEntraAuth("tenant-id", "client-id")
    .AddGraphServices()
    .WithExtendedGraphEnrichment();
```

### External Tenant Enrichment

Optimized for Entra External ID with limited Graph API access:

```csharp
builder.AddEntraExternalAuth("domain", "client-id")
    .AddGraphServices()
    .WithGraphEnrichment();
```

### Custom Graph Scopes

```csharp
builder.AddEntraAuth("tenant-id", "client-id")
    .AddGraphServices()
    .WithExtendedGraphEnrichment(graphScopes: [
        "User.Read",
        "MailboxSettings.Read",
        "Directory.Read.All"
    ]);
```

## Advanced Configuration

### Custom Authorization Policies

Default policies (`Standard`, `StandardInternal`, `StandardAgent`, `StandardManager`, `StandardAdmin`) are included automatically. Add custom policies:

```csharp
builder.AddEntraAuth("tenant-id", "client-id", authorization: options =>
{
    options.AddPolicy("Engineering", policy =>
        policy.RequireClaim("department", "Engineering"));
});
```

### Session Monitoring

```csharp
builder.AddEntraAuth("tenant-id", "client-id")
    .AddSessionMonitoring(options =>
    {
        options.Idle = new() { Timeout = TimeSpan.FromMinutes(30), Warning = TimeSpan.FromMinutes(3) };
        options.Absolute = new() { Timeout = TimeSpan.FromHours(8) };
    });
```

Place `<SessionExpirationDialog />` in the app's root component to show the warning and expiry
prompts.

### Sign-in Scope

By default a sign-in belongs to the tab it happened in: a second tab signs in again. To share
one sign-in across every tab and window of the application:

```csharp
builder.AddEntraAuth("tenant-id", "client-id")
    .WithSignInScope(SessionScope.Browser)
    .AddSessionMonitoring();
```

| Scope | Where the sign-in is held | Reach |
|-------|---------------------------|-------|
| `SessionScope.Tab` (default) | The tab's session storage | One tab; gone when the tab closes |
| `SessionScope.Browser` | Local storage | Every tab and window of the application |

- **Call it before `AddSessionMonitoring`.** With a shared sign-in, session monitoring added
  through the same builder shares its session too: `SessionOptions.Scope` defaults to
  `SessionScope.Browser`, and setting it to `SessionScope.Tab` is rejected at registration.
  Signing out ends the sign-in for every tab, so one tab's idle timeout must not be able to
  sign out a tab that is in use.
- **Tokens in local storage are encrypted.** MSAL encrypts what it stores there with a key held
  in a session cookie, so the stored tokens cannot be read once the browser's session cookies
  are gone. A browser set to restore its previous session can keep that cookie across a restart.
- Available on both `AddEntraAuth` and `AddEntraExternalAuth`, and inside the
  `configureWorkforce` / `configureExternal` callbacks of `AddDynamicAuth`.

### Provisioned `custom*` Claims (Built-in)

Claims minted by a Cirreum Identity provisioner arrive in the token under a `custom*` namespace
(`customRoles`, `customName`, `customTenant`, ...). The authentication pipeline canonicalizes them
automatically, before the `ClaimsPrincipal` is built:

- Each `custom*` claim gains a native-named alias — `customRoles` → the configured role claim,
  `customName` → the configured name claim, `customTenant` → `tenant` — so `IsInRole`,
  `AuthorizeView`, and `UserProfile` just work.
- A JSON-array value (`["admin","user"]`) is split into individual claims.
- The step is additive and idempotent: nothing is removed, and the original `custom*` claims
  remain visible.

**No `IClaimsExtender` is needed for this.** Write one only for judgment calls the framework
deliberately leaves to the application — e.g., resolving precedence when a token carries both a
native claim and its minted `custom*` counterpart, or parsing an app-specific claim shape.

### Custom Claims Extender

For those advanced transformations, extenders run after the built-in canonicalization with full
visibility of every claim:

```csharp
builder.AddEntraAuth("tenant-id", "client-id")
    .AddClaimsExtender<MyClaimsExtender>();
```

### Application User Integration

Register your application-user type and the base URI of your Cirreum server; the framework
fetches the caller's own record from the server's bootstrap endpoint during initialization —
no client-side resolver to write:

```csharp
builder.AddEntraAuth("tenant-id", "client-id")
    .AddApplicationUser<AppUser>(new Uri("https://api.example.com/"));
```

### Dynamic Multi-Tenant Authentication

For SaaS applications where tenant configuration is resolved at runtime:

```csharp
builder.AddDynamicAuth(
    configureWorkforce: auth => auth
        .AddGraphServices()
        .WithExtendedGraphEnrichment(),
    configureExternal: auth => auth
        .AddGraphServices()
        .WithGraphEnrichment()
);
```

Dynamic auth reads configuration from `window.tenantAuthConfig`, which is populated by the loader when `auth-type="dynamic"` and `auth-type-url` are set on the loader script. Custom scopes are specified in the tenant configuration endpoint response, not in code.

### Custom OAuth Scopes

```csharp
builder.AddEntraAuth(
    tenantId: "tenant-id",
    clientId: "client-id",
    defaultScopes: ["api://my-api/read", "api://my-api/write"]
);
```

## Default OAuth Scopes

The following scopes are included by default:
- `openid`
- `profile`
- `email`
- `offline_access`
- `User.Read`

Additional scopes passed via `defaultScopes` are merged with these defaults.

## Architecture

```
Cirreum.Runtime.Wasm.Msal
├── HostingExtensions           # Entry points: AddEntraAuth, AddEntraExternalAuth, AddDynamicAuth
├── Authentication/
│   ├── Builders/               # Fluent builder implementations
│   ├── Enrichment/             # Graph profile enrichers (Minimal, Extended, External)
│   ├── Providers/              # GraphServiceClient provider
│   ├── EntraUserAccount        # User account with roles support
│   └── MsalClaimsPrincipalFactory
└── Extensions                  # Claims, Graph, Session configuration
```

## Requirements

- .NET 10.0+
- Blazor WebAssembly
- Azure Entra ID tenant (workforce or external)

## Dependencies

- `Microsoft.Authentication.WebAssembly.Msal`
- `Cirreum.Runtime.Wasm`
- `Cirreum.Graph.Provider`

## License

MIT License - see [LICENSE](LICENSE) for details.

---

**Cirreum Foundation Framework**
*Layered simplicity for modern .NET*
