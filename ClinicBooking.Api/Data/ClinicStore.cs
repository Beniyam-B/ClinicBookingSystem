using System.Collections.Concurrent;
using ClinicBooking.Api.Models;

namespace ClinicBooking.Api.Data;

/// <summary>Thread-safe in-memory store (swapped for a real database in a later module).</summary>
public sealed class ClinicStore
{
    private int _doctorId, _patientId, _appointmentId, _userId, _documentId;

    public ConcurrentDictionary<int, Doctor> Doctors { get; } = new();
    public ConcurrentDictionary<int, Patient> Patients { get; } = new();
    public ConcurrentDictionary<int, Appointment> Appointments { get; } = new();
    public ConcurrentDictionary<int, AppUser> Users { get; } = new();
    public ConcurrentDictionary<int, PatientDocument> Documents { get; } = new();

    /// <summary>Serialises booking/status changes so two requests can never take the same slot.</summary>
    public SemaphoreSlim BookingGate { get; } = new(1, 1);

    /// <summary>Guards the check-then-insert of unique emails.</summary>
    public object UserLock { get; } = new();

    public int NextDoctorId() => Interlocked.Increment(ref _doctorId);
    public int NextPatientId() => Interlocked.Increment(ref _patientId);
    public int NextAppointmentId() => Interlocked.Increment(ref _appointmentId);
    public int NextDocumentId() => Interlocked.Increment(ref _documentId);

    public AppUser? FindUserByEmail(string email) =>
        Users.Values.FirstOrDefault(u => string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase));

    public AppUser AddUser(string email, string passwordHash, string role, int? patientId = null, int? doctorId = null)
    {
        var user = new AppUser
        {
            Id = Interlocked.Increment(ref _userId),
            Email = email,
            PasswordHash = passwordHash,
            Role = role,
            PatientId = patientId,
            DoctorId = doctorId
        };
        Users[user.Id] = user;
        return user;
    }
}