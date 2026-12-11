# ClinicBookingSystem

ASP.NET Core (.NET 10) backend for booking clinic appointments. In-memory store for now (database comes later).

## Run
1. Open `ClinicBooking.slnx` in Visual Studio, set **ClinicBooking.Api** as startup, press F5.
2. Swagger UI: `/swagger` | real-time demo page: `/realtime.html`
3. Postman: import everything in `ClinicBooking.Api/docs/` (collection + environment) and run the collection.
4. Concurrency demo: run **ClinicBooking.Playground** while the API is running.

## Seeded accounts
| Role | Email | Password |
|---|---|---|
| Admin | admin@clinic.com | Admin#12345 |
| Doctor | selam@clinic.com (also daniel@, meron@, yonas@) | Doctor#12345 |
| Patient | abel@example.com (also hanna@) | Patient#12345 |

## Features
- REST API under `/api/v1`: doctors (filter, paging, free slots), patients, appointments (book, cancel, complete)
- Validation (DataAnnotations + custom date rules) and uniform RFC 7807 errors (404, 409, 400, 401, 403)
- Middleware: correlation id + request timing, security headers, global exception handler
- JWT authentication, role policies (Admin / Doctor / Patient), PBKDF2 password hashing
- API security: CORS allow-list, rate limiting, HTTPS redirection/HSTS, upload signature checks
- Patient document uploads (PDF/PNG/JPEG, 5 MB limit)
- Email notifications (dev outbox at `GET /api/v1/admin/outbox`) and SignalR hub `/hubs/appointments`
- AI triage `POST /api/v1/triage` (set `Ai:ApiKey` via user-secrets; falls back to rules)
- Background reminder service and a double-booking-safe booking gate

## Secrets
`appsettings.json` holds a dev-only JWT key. Use user-secrets for real keys:
`dotnet user-secrets set "Jwt:Key" "<32+ char secret>" --project ClinicBooking.Api`
`dotnet user-secrets set "Ai:ApiKey" "<key>" --project ClinicBooking.Api`