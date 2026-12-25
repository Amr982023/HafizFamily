# دفتر عيلة عبد الحفيظ — Dafter

Family notebook site. Arabic RTL, invite-only, one admin, eleven sections.

## Layout

```
src/Dafter.Domain          entities and the rules they own (no dependencies)
src/Dafter.Application     use cases, abstractions, contracts (depends on Domain)
src/Dafter.Infrastructure  EF Core, Npgsql, cache, JWT, images, PDF book (depends on Application)
src/Dafter.Api             ASP.NET Core host: controllers, auth, rate limits (depends on Infrastructure)
tests/Dafter.UnitTests     27 tests: auth, cache, images, every section's rules, the PDF
frontend/                  React + Vite SPA, Arabic RTL, the notebook design
```

## Sections

| Tab | Route (API) | What it does |
|-----|-------------|--------------|
| البيت | `/api/posts` | Feed: posts, images, comments, reactions |
| المطبخ | `/api/dishes` | Dishes with votes, dish of the week, winner |
| ذكريات | `/api/memories` | Memories by year, "مين ده؟" game, weekly voice story |
| الكلام | `/api/chat` | Group chat: replies, reactions, 5-minute self-delete, admin delete + log |
| الشجرة | `/api/tree` | People, person pages, admin edits, member suggestions, bulk import |
| تقويم | `/api/calendar` | Events, RSVP, birthdays from profiles |
| الأرقام | `/api/directory/numbers` | Phone directory, opt-in only |
| الدليل | `/api/directory/trust` | Recommendations that name who used them |
| خريطة | `/api/directory/map` | Who lives where (city only, opt-in) |
| السوق | `/api/market` | Sell or lend between members |
| الدفتر | `/api/book/{year}.pdf` | The yearly book, generated on demand |

Plus `api/auth/*` (register, verify, login, refresh, forgot, reset, me), `api/admin/*` (pending, activate), `api/images` (upload, read), `api/profile`.

## Tree import

A whole family can be loaded at once instead of one name at a time. Admin only.

```
POST /api/tree/import
{ "dryRun": true, "people": [ ... ] }
```

Each person: `fullName` (required), `key` (a handle for the children to point at), `parentKey`
(another line's key) or `parentId` (an existing person's GUID), and optionally `relation`,
`spouseName`, `gender`, `birthYear`, `deathYear`, `city`, `note`, `photoImageId`, `memberId`.

`spouseName` is the husband or wife as a name on the person, not a second node: in-laws are not
part of the blood tree. `gender` is `male` or `female` (`ذكر`/`أنثى` are accepted too) and only
decides the wording around the spouse: «زوجته» or «زوجها». Without it the spouse is named alone.

- `dryRun: true` reports what would happen and writes nothing.
- Nothing is written unless every line is valid; the answer lists `problems` with a path per line.
- Re-running the same file corrects instead of duplicating: a person is matched by `id`, or by
  name under the same parent. A field the line leaves out keeps the value the site already has.

```bash
curl -X POST "$API/api/tree/import" \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  --data @family.json
```

## Configure

Every secret is empty in `appsettings.json`. Copy `appsettings.Development.example.json` to
`appsettings.Development.json` (ignored by git) and fill it, or set the values as environment variables:

| Key | What it is |
|-----|------------|
| `ConnectionStrings:Relational` | Neon project 1 (members, posts, everything relational) |
| `ConnectionStrings:Images` | Neon project 2 (image and audio bytes only) |
| `Jwt:SigningKey` | at least 32 characters |
| `Admin:Email` / `Admin:Password` | the single admin, created once at startup if none exists |
| `ConnectionStrings:Redis` | optional; empty means an in-process cache |
| `Database:MigrateOnStartup` | default true; set false when migrations are applied separately |

Migrations run at startup and create both databases from empty.

## Run

```
dotnet run --project src/Dafter.Api
dotnet test
cd frontend && npm install && npm run dev
```

The frontend reads `VITE_API_BASE` (default `http://localhost:5080`). `VITE_DEMO=1` builds a
version with a stubbed API for design review only.

## Auth

1. `POST /api/auth/register` → account inactive + unverified, 6-digit code emailed, `otpBindingId` returned.
2. `POST /api/auth/verify-email` → address proven. Still inactive.
3. Admin: `GET /api/admin/members/pending`, then `POST /api/admin/members/{id}/activate`.
4. `POST /api/auth/login` → 15-minute access token + 30-day rotating refresh token (hashed at rest).
5. `POST /api/auth/forgot-password` → code + binding; `POST /api/auth/reset-password` → new password, all sessions revoked.

The email sender logs instead of sending until a provider is chosen, so nothing leaves the machine.
