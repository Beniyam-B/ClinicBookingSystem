using ClinicBooking.Api.Authorization;
using ClinicBooking.Api.Common;
using ClinicBooking.Api.Data;
using ClinicBooking.Api.DTOs;
using ClinicBooking.Api.Mappers;
using ClinicBooking.Api.Models;

namespace ClinicBooking.Api.Services;

public interface IPatientService
{
    Task<PagedResult<PatientDto>> GetAsync(string? search, int page, int pageSize);
    Task<PatientDto> GetByIdAsync(int id, CurrentUser user);
}

public sealed class PatientService(ClinicStore store) : IPatientService
{
    public Task<PagedResult<PatientDto>> GetAsync(string? search, int page, int pageSize)
    {
        IEnumerable<Patient> query = store.Patients.Values;
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.FullName.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase));

        return Task.FromResult(PagedResult<PatientDto>.Create(query.OrderBy(p => p.FullName).Select(p => p.ToDto()), page, pageSize));
    }

    public Task<PatientDto> GetByIdAsync(int id, CurrentUser user)
    {
        if (user.IsPatient && user.PatientId != id)
            throw new ForbiddenException("Patients can only view their own record.");
        if (!store.Patients.TryGetValue(id, out var patient))
            throw new NotFoundException($"Patient {id} was not found.");
        return Task.FromResult(patient.ToDto());
    }
}