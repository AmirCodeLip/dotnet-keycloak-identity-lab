# .NET Keycloak Identity Lab

A hands-on identity and API security lab using ASP.NET Core 10, Keycloak (OAuth 2.0 / OpenID Connect), PostgreSQL, Entity Framework Core, Docker Compose, and role-based authorization.

## Architecture

- **Keycloak** is the OpenID Connect Provider. It authenticates users and issues access tokens.
- **ASP.NET Core API** is an OAuth 2.0 resource server. It validates access-token signature, issuer, audience, and expiry.
- **PostgreSQL** stores application data. User passwords remain in Keycloak; this API never stores credentials.
- **Realm roles** are mapped into ASP.NET Core role claims by a claims transformation.

## Requirements

- Docker Desktop / Docker Engine with Compose
- .NET 10 SDK (only needed to run/test outside Docker)

## Run locally

```bash
docker compose up --build
```

Services:
- API: http://localhost:5000
- Swagger: http://localhost:5000/swagger
- Keycloak: http://localhost:8080
- PostgreSQL: localhost:5432

Keycloak is imported with realm `identity-lab`. Development users:
- `alice` / `Alice123!` — realm role `user`
- `admin` / `Admin123!` — realm roles `user`, `admin`

These are disposable local-development credentials. Change them before any shared or deployed environment.

## Get an access token

The imported realm has a public CLI client `identity-lab-cli` with Direct Access Grants enabled for this local learning exercise. Do not use the password grant in production; use Authorization Code with PKCE for interactive public clients.

```bash
curl -X POST http://localhost:8080/realms/identity-lab/protocol/openid-connect/token \
  -H "Content-Type: application/x-www-form-urlencoded" \
  -d "client_id=identity-lab-cli" \
  -d "grant_type=password" \
  -d "username=alice" \
  -d "password=Alice123!"
```

Copy `access_token` from the response:

```bash
curl http://localhost:5000/api/me -H "Authorization: Bearer <ACCESS_TOKEN>"
curl http://localhost:5000/api/products -H "Authorization: Bearer <ACCESS_TOKEN>"
```

Admin-only endpoint:

```bash
curl -X POST http://localhost:5000/api/products \
  -H "Authorization: Bearer <ADMIN_ACCESS_TOKEN>" \
  -H "Content-Type: application/json" \
  -d '{"name":"Mechanical Keyboard","price":89.90}'
```

Try the same request with Alice's token: the API should return **403 Forbidden**. An absent/invalid token should produce **401 Unauthorized**.

## Configuration

The API reads configuration from environment variables (double underscore maps to nested configuration):

- `Authentication__Authority`
- `Authentication__Audience`
- `ConnectionStrings__DefaultConnection`

The compose file configures internal service URLs. The API validates tokens using Keycloak's OIDC discovery metadata and JWKS public keys; it does not need the Keycloak client secret.

## Security concepts demonstrated

1. Authentication vs authorization.
2. OAuth 2.0 access tokens vs OIDC ID tokens.
3. Issuer (`iss`), audience (`aud`), expiry (`exp`), signature and JWKS validation.
4. Realm roles and ASP.NET Core `[Authorize(Roles = "admin")]`.
5. Why APIs validate access tokens rather than trusting decoded JWT payloads.
6. Separation of identity data (Keycloak) from business data (PostgreSQL).

## Production hardening

- Use HTTPS and secure, externally managed secrets.
- Disable Direct Access Grants; use Authorization Code + PKCE.
- Use a confidential client only for server-side applications, and keep its secret in a secret manager.
- Configure backups, health checks, database migrations, logging, rate limits, and monitoring.
- Restrict CORS, validate scopes/permissions, and use least-privilege roles.
- Consider opaque-token introspection if required by your security architecture.

## Run tests

```bash
dotnet test tests/IdentityLab.Api.Tests/IdentityLab.Api.Tests.csproj
```

The current unit tests cover Keycloak realm-role claim mapping, including unauthenticated principals and duplicate role claims.

## Project structure

```
.
├── src/IdentityLab.Api/
│   ├── Controllers/
│   ├── Data/
│   ├── Models/
│   ├── Security/
│   ├── Program.cs
│   └── appsettings.json
├── tests/IdentityLab.Api.Tests/
│   └── KeycloakRolesClaimsTransformationTests.cs
├── infra/keycloak/realm-export.json
├── .github/workflows/ci.yml
├── docker-compose.yml
└── Dockerfile
```

## Learning exercises

- Add a `manager` role and a policy requiring it.
- Add a product read scope and enforce it separately from roles.
- Replace the local password-grant demo with an Authorization Code + PKCE client.
- Add integration tests for 401, 403, and 200 responses.
- Add EF Core migrations instead of the development-time `EnsureCreated` bootstrap.

## License

MIT
