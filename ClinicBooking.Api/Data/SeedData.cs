using ClinicBooking.Api.Authorization;
using ClinicBooking.Api.Models;
using ClinicBooking.Api.Services;

namespace ClinicBooking.Api.Data;

public static class SeedData
{
    public static void Apply(ClinicStore store, IPasswordHasher hasher)
    {
        string[][] doctors =
        [
            ["Dr. Selam Bekele", "General Practice", "selam@clinic.com"],
            ["Dr. Daniel Haile", "Cardiology", "daniel@clinic.com"],
            ["Dr. Meron Tadesse", "Dermatology", "meron@clinic.com"],
            ["Dr. Yonas Alemu", "Pediatrics", "yonas@clinic.com"]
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
            ("Hanna Girma", "hanna@example.com", "0922000000", new DateOnly(1990, 9, 3))
        ];

        foreach (var p in patients)
        {
            var patient = new Patient { Id = store.NextPatientId(), FullName = p.Name, Email = p.Email, Phone = p.Phone, DateOfBirth = p.Dob };
            store.Patients[patient.Id] = patient;
            store.AddUser(patient.Email, hasher.Hash("Patient#12345"), Roles.Patient, patientId: patient.Id);
        }

        store.AddUser("admin@clinic.com", hasher.Hash("Admin#12345"), Roles.Admin);

        var first = store.Patients[1];
        var gp = store.Doctors[1];
        var appointment = new Appointment
        {
            Id = store.NextAppointmentId(),
            PatientId = first.Id,
            DoctorId = gp.Id,
            StartTime = DateTime.SpecifyKind(DateTime.UtcNow.Date.AddDays(1).AddHours(10), DateTimeKind.Utc),
            DurationMinutes = 30,
            Reason = "Routine checkup",
            Patient = first,
            Doctor = gp
        };
        store.Appointments[appointment.Id] = appointment;
        first.Appointments.Add(appointment);
        gp.Appointments.Add(appointment);
    }
}