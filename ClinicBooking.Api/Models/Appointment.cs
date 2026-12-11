namespace ClinicBooking.Api.Models;

public class Appointment
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public int DoctorId { get; set; }
    public DateTime StartTime { get; set; } // always UTC
    public int DurationMinutes { get; set; } = 30;
    public string Reason { get; set; } = string.Empty;
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Scheduled;
    public bool ReminderSent { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime EndTime => StartTime.AddMinutes(DurationMinutes);

    public Patient? Patient { get; set; }
    public Doctor? Doctor { get; set; }
}