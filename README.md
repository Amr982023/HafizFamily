# دفتر عيلة عبد الحفيظ — Dafter

Family notebook site. Arabic RTL, invite-only, one admin.

Stage 1 (this bundle): solution skeleton, clean architecture, auth end to end, member model,
two-database split (relational + images), resilient cache, WebP image pipeline, unit tests.

## Layout

```
src/Dafter.Domain          entities and the rules they own (no dependencies)
src/Dafter.Application     use cases, abstractions, contracts (depends on Domain)
src/Dafter.Infrastructure  EF Core, Npgsql, cache, JWT, ImageSharp, email (depends on Application)
src/Dafter.Api             ASP.NET Core host: controllers, auth, rate limits (depends on Infrastructure)
tests/Dafter.UnitTests     password hashing, OTP, cache fall-through, image pipeline
```

## Configure

`appsettings.json` ships with every secret empty. Fill them in the environment, not in the file:

| Key | What it is |
|-----|------------|
| `ConnectionStrings:Relational` | Neon project 1 (members, tokens, codes) |
| `ConnectionStrings:Images` | Neon project 2 (image bytes only) |
| `Jwt:SigningKey` | at least 32 characters, random, never committed |
| `Admin:Email` / `Admin:Password` | the single admin, created once at startup if no admin exists |
| `ConnectionStrings:Redis` | optional; empty means an in-process cache |

Migrations run at startup. To run them by hand:

```
dotnet ef database update -p src/Dafter.Infrastructure -s src/Dafter.Api -c AppDbContext
dotnet ef database update -p src/Dafter.Infrastructure -s src/Dafter.Api -c ImagesDbContext
```

## Run

```
dotnet run --project src/Dafter.Api
dotnet test
```

## Auth flow

1. `POST /api/auth/register` → account created inactive + unverified, 6-digit code emailed, `otpBindingId` returned.
2. `POST /api/auth/verify-email` → email proven. Account is still inactive.
3. Admin: `GET /api/admin/members/pending`, then `POST /api/admin/members/{id}/activate`.
4. `POST /api/auth/login` → access token (15 min) + refresh token (30 days, hashed at rest, rotated).
5. `POST /api/auth/forgot-password` → code; `POST /api/auth/reset-password` → new password, all refresh tokens revoked.

The email sender logs instead of sending until a provider is chosen, so nothing leaves the machine.
