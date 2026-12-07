# ASP.NET Core JWT and OpenID Connect

This is a configuration guide, not an authentication provider bundled into the TaskFlow demo. In a real application, use a trusted identity provider such as Keycloak and validate access tokens in the API.

## Authentication setup

For a .NET 8 API, add the compatible `Microsoft.AspNetCore.Authentication.JwtBearer` 8.0.x package and configure authority and audience from environment-specific configuration:

~~~csharp
builder.Services
    .AddAuthentication("Bearer")
    .AddJwtBearer("Bearer", options =>
    {
        options.Authority = builder.Configuration["Authentication:Authority"];
        options.Audience = builder.Configuration["Authentication:Audience"];
        options.RequireHttpsMetadata = true;
    });

builder.Services.AddAuthorization();
~~~

Then place authentication and authorization middleware before mapped endpoints:

~~~csharp
app.UseAuthentication();
app.UseAuthorization();
~~~

Protect endpoints using `RequireAuthorization` or policies.

## What must be validated

- Issuer and audience match the intended API.
- Signature is validated using trusted issuer metadata and signing keys.
- Token lifetime is enforced.
- The API accepts only configured algorithms and expected token types.
- Authorization checks the required scope, role or resource ownership.

## Resource-level authorization

Do not rely only on checking that a caller is authenticated. Verify that the caller may access the specific order, tenant or account identified by the route. This prevents insecure direct object reference (IDOR) vulnerabilities.

## Keycloak notes

- Configure a dedicated confidential or public client according to the calling application.
- Use authorization code with PKCE for interactive public clients.
- Request API-specific audience and scopes.
- Keep client secrets on trusted server components only.
- Rotate signing keys through issuer metadata; do not pin a short-lived key in source code.

References: [ASP.NET Core authentication](https://learn.microsoft.com/aspnet/core/security/authentication/) and [OWASP API Security](https://owasp.org/API-Security/).
