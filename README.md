# JWT Authentication & Middleware Pipeline Demo

A focused ASP.NET Core reference implementation demonstrating JWT Bearer authentication and the middleware pipeline, with a lightweight browser UI for observing request flow in real time.

The project is intentionally kept minimal: no database, no external frontend framework, and no unnecessary abstractions. The goal is to isolate two core concepts that every ASP.NET Core developer should understand deeply: **how token-based authentication actually works** and **how a request travels through the middleware pipeline**.

## What This Demo Covers

- JWT creation with claims, issuer, audience, expiry, and HMAC-SHA256 signing
- Token validation rules using `TokenValidationParameters`
- Bearer token transport via the `Authorization` header
- Protected endpoints using `RequireAuthorization()`
- Inline middleware vs. class-based middleware (`RequestDelegate`, `InvokeAsync`)
- Middleware ordering and its impact on request execution
- Short-circuiting the pipeline
- Sharing per-request data between middlewares using `HttpContext.Items`
- Serving a static UI from `wwwroot` using `UseDefaultFiles` and `UseStaticFiles`
- Persisting the token in browser `localStorage` and attaching it to API calls

## Request Pipeline

Every request passes through the pipeline in this order:

```text
HttpsRedirection
  -> Middleware1 (inline, starts trace)
    -> Routing
      -> StaticFiles (serves UI, short-circuits if file found)
        -> Authentication (validates JWT, sets user identity)
          -> Authorization (checks endpoint permission)
            -> Middleware3 (class-based)
              -> Endpoint (/login or /secret)
```

Response travels back in reverse order. Middleware can execute logic both before and after calling `next()`.

A key observation from this demo: `Middleware3` is placed **after** Authorization. When a request to `/secret` arrives without a valid token, Authorization short-circuits the pipeline with `401 Unauthorized`, and `Middleware3` never executes. Middleware order is not cosmetic; it defines behavior.

## Middleware Trace in UI

To make pipeline execution visible outside the server console, the first middleware collects execution steps in `HttpContext.Items` and returns them in a custom response header:

```http
X-Middleware-Trace: 1 Middleware1 in | 3 Middleware3 in | 4 Middleware3 out | 6 Middleware1 out
```

The UI reads this header and displays it after every call. This makes it immediately clear which middlewares executed for a given request and where the pipeline was short-circuited.

Note: response buffering is used here only to attach the trace header after the pipeline completes. This approach is suitable for a diagnostic demo, not for large responses or file downloads in production.

## Endpoints

| Endpoint | Method | Auth Required | Description |
| --- | --- | --- | --- |
| `/` | GET | No | Serves the demo UI from `wwwroot/index.html` |
| `/login` | POST | No | Validates credentials and returns a signed JWT |
| `/secret` | GET | Yes | Protected endpoint, requires a valid Bearer token |

## Authentication Flow

```text
1. User submits credentials from UI
2. POST /login validates credentials and issues a signed JWT
3. UI stores the token in localStorage
4. UI attaches the token to protected calls:
   Authorization: Bearer <token>
5. Authentication middleware validates signature, issuer, audience, and expiry
6. Authorization middleware allows or rejects the request
```

The server does not store issued tokens. Validation is done purely from the token signature and claims. This is the stateless nature of JWT.

## Try These Scenarios

| Scenario | Expected Result | Trace Observation |
| --- | --- | --- |
| Call `/secret` without token | `401 Unauthorized` | Only Middleware1 executes |
| Login with valid credentials | Token issued | Full pipeline executes |
| Call `/secret` with token | `200 OK` | Full pipeline executes |
| Call `/secret` with tampered token | `401 Unauthorized` | Signature validation fails, Middleware3 does not execute |
| Logout and refresh page | Token removed from `localStorage` | User must login again |

Demo credentials:

```text
Username: admin
Password: 1234
```

## Key Concepts Worth Noting

- **Authentication vs. Authorization:** Authentication answers "who is the user", Authorization answers "is the user allowed". They are separate middlewares and order matters: `UseAuthentication()` must come before `UseAuthorization()`.
- **Claims are readable:** JWT payload is Base64 encoded, not encrypted. Anyone can decode it. Never place passwords or secrets in claims.
- **Bearer means possession:** Whoever presents a valid token is treated as the user. A stolen token works until expiry, which is why access tokens are kept short-lived in production systems.
- **Logout is client-side here:** Removing the token from `localStorage` does not revoke it on the server. The token remains valid until expiry. Production systems address this with short expiry and refresh token revocation.
- **Class-based middleware is created once:** The middleware instance lives for the application lifetime. Scoped services such as a `DbContext` should be injected into `InvokeAsync`, not into the constructor.

## Getting Started

```bash
git clone https://github.com/kumar954u/MiddlewareDemo.git
```

Open the solution in Visual Studio and run the project. The UI will be available at:

```text
https://localhost:7234
```

## Project Structure

```text
MiddlewareDemo/
  Program.cs            Authentication setup, pipeline, and endpoints
  Middleware3.cs        Class-based middleware example
  appsettings.json      JWT issuer, audience, and signing key (demo only)
  wwwroot/
    index.html          Demo UI with login and pipeline trace viewer
```

## Scope and Limitations

This is a teaching-focused reference, so a few production concerns are deliberately out of scope:

- Credentials are hardcoded instead of being validated against a user store with hashed passwords
- The signing key is kept in `appsettings.json` for demo simplicity. In production, secrets belong in environment variables, user secrets, or a key vault, never in source control
- No refresh token flow, role-based authorization, or database integration, to keep the focus on pipeline and token fundamentals

## Roadmap

- Role-based authorization with `403 Forbidden` handling
- Refresh token flow with revocation
- Policy-based authorization
- Database-backed user store with password hashing


<img width="1917" height="1000" alt="image" src="https://github.com/user-attachments/assets/0d7f2676-ec75-49c9-b799-63ba0d3a7070" />


