# ClinicBooking API: the design (Day 51)

This is the written design for the clinic booking API. It is written before the code, and every later day is checked against it.

## What it is

Patients find a doctor, see the free time slots and book an appointment. Doctors confirm and complete their appointments. An admin manages doctors and sees the clinic's numbers.

## Assumptions (change any of these and the later days follow)

| Topic | Decision |
|---|---|
| Roles | Patient, Doctor, Admin |
| Appointment length | 30 minutes |
| Opening hours | Monday to Saturday, 08:30 to 17:00, East Africa time (UTC+3) |
| Money | ETB, always a `decimal`, never a `double` |
| Specialties | General, Pediatrics, Gynecology, Dermatology, Cardiology |
| Cancelling | Allowed up to 2 hours before the start; after that it is refused |
| Double booking | A slot can be booked once; a second attempt is a 409 |
| Phone numbers | Ethiopian mobile: 09 or 07 followed by eight digits, or +251 form |
| Sample data | Phones start 091100, addresses are kebele and house number |
| API style | `/api/v1`, plural lowercase nouns, one error shape |

## Appointment status

Booked, then Confirmed, then Completed. A booked or confirmed appointment can be Cancelled, and a confirmed one can end as NoShow. Every other move is refused with a 409.

## Planned endpoints

| # | Method | Path | Purpose | Success | Failure | Day |
|---|--------|------|---------|---------|---------|-----|
| 1 | GET | `/api/v1/health` | Is the server alive | 200 | 500 | 51 |
| 2 | GET | `/api/v1/doctors` | List doctors, filtered by specialty, paged | 200 | 400 | 51, 55 |
| 3 | GET | `/api/v1/doctors/{id}` | One doctor | 200 | 404 | 51, 55 |
| 4 | GET | `/api/v1/doctors/{id}/slots?date=` | The free slots of a doctor on a day | 200 | 400, 404 | 55 |
| 5 | POST | `/api/v1/doctors` | Add a doctor (admin) | 201 | 400, 401, 403 | 62 |
| 6 | POST | `/api/v1/auth/register` | Create a patient account | 201 | 400, 409 | 61 |
| 7 | POST | `/api/v1/auth/login` | Get a token | 200 | 400, 401 | 61 |
| 8 | POST | `/api/v1/auth/refresh` | Swap a refresh token for a new pair | 200 | 401 | 61 |
| 9 | POST | `/api/v1/auth/logout` | End the session | 204 | 401 | 61 |
| 10 | POST | `/api/v1/appointments` | Book an appointment | 201 | 400, 401, 404, 409, 422 | 56 |
| 11 | GET | `/api/v1/appointments` | My appointments (a doctor sees their own) | 200 | 400, 401 | 56, 62 |
| 12 | GET | `/api/v1/appointments/{id}` | One appointment | 200 | 401, 403, 404 | 56, 62 |
| 13 | PATCH | `/api/v1/appointments/{id}/status` | Move an appointment forward (doctor) | 200 | 400, 401, 403, 404, 409 | 56 |
| 14 | DELETE | `/api/v1/appointments/{id}` | Cancel an appointment | 204 | 401, 403, 404, 409 | 57 |
| 15 | POST | `/api/v1/doctors/{id}/photo` | Upload a doctor's photo | 201 | 400, 401, 403, 413, 415 | 64 |
| 16 | POST | `/api/v1/appointments/{id}/documents` | Attach a lab result | 201 | 400, 401, 403, 413, 415 | 64 |
| 17 | GET | `/admin/stats` | Counts of everything (needs an API key) | 200 | 401 | 59 |

## Status code rules

- **200** a read worked. An empty list is still a 200 with an empty `data` array.
- **201** something was created, always with a `Location` header.
- **204** it worked and there is nothing to say (cancelling).
- **400** the request could not be understood (bad body, bad paging, unknown parameter).
- **401** we do not know who you are. **403** we do, and you may not do this.
- **404** that thing does not exist.
- **409** the request is fine but clashes with the current state (a booked slot, a move the appointment cannot make).
- **422** the request is well formed but breaks a rule (a time outside opening hours, a time in the past).
- **429** too many requests (Day 63). **500** our fault, and never for input the caller got wrong.

## What Day 51 built

A first server with no controllers: `GET /api/v1/health`, `GET /api/v1/doctors` (paged) and `GET /api/v1/doctors/{id}`. It shows the three answers every API gives: 200, 404 and 400. Day 54 moves it into controllers and services.

## Consultation fee rules (Day 52)

Written once, in `Common/FeeCalculator.cs`, and used by every later day. All amounts are ETB, always a `decimal`.

| Specialty | Base fee |
|---|---|
| General | 300 |
| Pediatrics | 400 |
| Gynecology | 500 |
| Dermatology | 450 |
| Cardiology | 600 |

- **One discount, the best one.** Child under 5: 50%. Senior 65 or over: 30%. Insured: 40%. Follow-up within 14 days: 50%. Discounts do not stack.
- **Registration fee.** A first visit adds a flat 50 ETB.
- **Rounding.** Two decimals, half away from zero.
- **Total** = base fee - discount + registration fee.
- **Bad input is refused, never guessed.** An unknown specialty, an age that is not a number or is outside 0 to 120, or a yes/no answer that is neither is rejected for that patient. The rules return false and do not throw.
