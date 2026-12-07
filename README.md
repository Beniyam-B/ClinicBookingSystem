# ClinicBooking

A clinic appointment API in ASP.NET Core (.NET 10). Patients find a doctor, see free slots and book. Doctors manage their own appointments. Built from scratch, one day of the course at a time, and tagged `day-51`, `day-52`, and so on.

## Run it

    cd ClinicBooking.Api
    dotnet watch run --launch-profile http

Then open http://localhost:5300/swagger, or use `ClinicBooking.Api/ClinicBooking.Api.http`.

## The design

See [`ClinicBooking.Api/docs/api-design.md`](ClinicBooking.Api/docs/api-design.md): the roles, the rules, every planned endpoint and its status codes.

## Roadmap

| Day | Topic | What it adds to the clinic | Done |
|---|---|---|---|
| 51 | Backend fundamentals | Design document and a first small server | yes |
| 52 | C# basics I | Fee rules: `decimal` money, switch expressions, safe parsing | yes |
| 53 | C# basics II | Doctors, patients and appointments as types; LINQ; booking rules | |
| 54 | The framework | Controllers, services behind interfaces, dependency injection, options | |
| 55 | The first API | Doctors API, DTOs, mappers, seed data, paging, free slots, CORS | |
| 56 | Routing and controllers | Booking (201 and Location), status changes, query objects | |
| 57 | REST design | Route table, error catalogue, one error shape, 409 and 204 | |
| 58 | Validation | Annotations, Ethiopian phone, `Result<T>`, exception middleware | |
| 59 | Middleware | Correlation id, timing, admin API key branch, pipeline order | |
| 60 | Logging and docs | Logging policy, Swagger documentation, `openapi.json`, Postman | |
| 61 | Authentication | Register, login, refresh, logout with JWT; three roles | |
| 62 | Authorization | Policies; patients see their own, doctors see theirs | |
| 63 | API security | CORS from configuration, headers, limits, rate limiting, secrets | |
| 64 | File uploads | Doctor photos and lab-result documents | |
| 65 to 69 | to be added | Features from the next materials (email reminders and an AI slot helper are planned) | |

## Folders

`Authorization`, `Common` (shared types and filters), `Configuration` (settings classes), `Controllers`, `Data` (seed data), `DTOs`, `Mappers`, `Middleware`, `Models`, `Services`, `Validation`, `docs`.

`ClinicBooking.Playground` is a small console app for trying out the C# rules by hand: `dotnet run --project ClinicBooking.Playground --demo` runs a ready-made example, and without `--demo` it asks you for patients.

