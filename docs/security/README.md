# Backend Security

Authentication establishes who the caller is; authorization decides what that caller may do. A valid JWT does not imply permission to access every resource.

## OAuth 2.0 and OpenID Connect
- OAuth 2.0 is an authorization framework.
- OpenID Connect adds an identity layer.
- Validate issuer, audience, signature, expiry and allowed algorithms.
- Use authorization code with PKCE for interactive public clients.
- Keep client secrets on trusted server-side components.

## API checklist
- [ ] Enforce HTTPS.
- [ ] Validate tokens against trusted issuer metadata and signing keys.
- [ ] Check resource-level authorization (prevent IDOR).
- [ ] Validate and constrain user input.
- [ ] Rate-limit sensitive and expensive operations.
- [ ] Store secrets outside source control.
- [ ] Never log tokens, passwords or sensitive personal data.
- [ ] Use least-privilege database and service identities.

References: [OWASP API Security](https://owasp.org/API-Security/) and [ASP.NET Core security](https://learn.microsoft.com/aspnet/core/security/).
