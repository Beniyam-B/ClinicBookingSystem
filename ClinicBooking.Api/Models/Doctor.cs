namespace ClinicBooking.Api.Models;

public class Doctor
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public List<Appointment> Appointments { get; set; } = new();
}