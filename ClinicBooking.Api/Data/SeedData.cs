using ClinicBooking.Api.Authorization;
using ClinicBooking.Api.Models;
using ClinicBooking.Api.Services;

namespace ClinicBooking.Api.Data;

public static class SeedData
{
    private static readonly string[] Reasons =
    [
        "Routine checkup", "Follow-up visit", "Persistent cough", "Skin irritation", "Blood pressure review",
        "Vaccination", "Back pain", "Recurring headaches", "Lab results review", "Annual physical"
    ];

    public static void Apply(ClinicStore store, IPasswordHasher hasher)
    {
        string[][] doctors =
        [
            ["Dr. Selam Bekele", "General Practice", "selam@clinic.com"],
            ["Dr. Daniel Haile", "Cardiology", "daniel@clinic.com"],
            ["Dr. Meron Tadesse", "Dermatology", "meron@clinic.com"],
            ["Dr. Yonas Alemu", "Pediatrics", "yonas@clinic.com"],
            ["Dr. Rahel Getachew", "General Practice", "rahel@clinic.com"],
            ["Dr. Biniam Assefa", "Cardiology", "biniam@clinic.com"],
            ["Dr. Liya Mekonnen", "Neurology", "liya@clinic.com"],
            ["Dr. Henok Tilahun", "Orthopedics", "henok@clinic.com"]
        ];

        foreach (var d in doctors)
        {
            var doctor = new Doctor { Id = store.NextDoctorId(), FullName = d[0], Specialty = d[1], Email = d[2] };
            store.Doctors[doctor.Id] = doctor;
            store.AddUser(doctor.Email, hasher.Hash("Doctor#12345"), Roles.Doctor, doctorId: doctor.Id);
        }

        (string Name, string Email, string Phone, DateOnly Dob)[] patients =
        [
            ("Abel Tesfaye", "abel@example.com", "0911000000", new DateOnly(1995, 4, 12)),
            ("Hanna Girma", "hanna@example.com", "0922000000", new DateOnly(1990, 9, 3)),
            ("Tigist Alemu", "tigist@example.com", "0933000000", new DateOnly(1988, 2, 17)),
            ("Kebede Worku", "kebede@example.com", "0944000000", new DateOnly(1979, 11, 29)),
            ("Sara Mulugeta", "sara@example.com", "0955000000", new DateOnly(2001, 6, 8)),
            ("Dawit Hailu", "dawit@example.com", "0966000000", new DateOnly(1993, 1, 21))
        ];

        foreach (var p in patients)
        {
            var patient = new Patient { Id = store.NextPatientId(), FullName = p.Name, Email = p.Email, Phone = p.Phone, DateOfBirth = p.Dob };
            store.Patients[patient.Id] = patient;
            store.AddUser(patient.Email, hasher.Hash("Patient#12345"), Roles.Patient, patientId: patient.Id);
        }

        store.AddUser("admin@clinic.com", hasher.Hash("Admin#12345"), Roles.Admin);

        // Fixed appointment used by the guided demo: Abel with Dr. Selam, tomorrow 10:00 UTC.
        AddAppointment(store, store.Doctors[1], store.Patients[1], At(1, 10 * 60), "Routine checkup", AppointmentStatus.Scheduled);

        // Deterministic filler so every screen has data: busy upcoming days and a history of past visits.
        var rng = new Random(2026);
        foreach (var doctor in store.Doctors.Values.OrderBy(d => d.Id))
        {
            for (var day = 1; day <= 10; day++)
                for (var n = rng.Next(0, 4); n > 0; n--)
                    TryAdd(store, rng, doctor, day, AppointmentStatus.Scheduled);

            for (var day = -14; day <= -1; day++)
                for (var n = rng.Next(0, 3); n > 0; n--)
                    TryAdd(store, rng, doctor, day, rng.Next(10) < 8 ? AppointmentStatus.Completed : AppointmentStatus.Cancelled);
        }
    }

    private static DateTime At(int dayOffset, int minutesFromMidnight) =>
        DateTime.SpecifyKind(DateTime.UtcNow.Date.AddDays(dayOffset).AddMinutes(minutesFromMidnight), DateTimeKind.Utc);

    private static void TryAdd(ClinicStore store, Random rng, Doctor doctor, int dayOffset, AppointmentStatus status)
    {
        var start = At(dayOffset, 9 * 60 + rng.Next(0, 16) * 30);
        var end = start.AddMinutes(30);
        var patient = store.Patients[rng.Next(1, store.Patients.Count + 1)];

        var clash = store.Appointments.Values.Any(a =>
            (a.DoctorId == doctor.Id || a.PatientId == patient.Id) && a.StartTime < end && start < a.EndTime);
        if (clash) return;

        AddAppointment(store, doctor, patient, start, Reasons[rng.Next(Reasons.Length)], status);
    }

    private static void AddAppointment(ClinicStore store, Doctor doctor, Patient patient, DateTime start, string reason, AppointmentStatus status)
    {
        var appointment = new Appointment
        {
            Id = store.NextAppointmentId(),
            PatientId = patient.Id,
            DoctorId = doctor.Id,
            StartTime = start,
            DurationMinutes = 30,
            Reason = reason,
            Status = status,
            Patient = patient,
            Doctor = doctor
        };
        store.Appointments[appointment.Id] = appointment;
        patient.Appointments.Add(appointment);
        doctor.Appointments.Add(appointment);
    }
}