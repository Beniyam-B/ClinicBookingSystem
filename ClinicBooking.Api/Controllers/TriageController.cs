using ClinicBooking.Api.DTOs;
using ClinicBooking.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicBooking.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/triage")]
[Produces("application/json")]
public sealed class TriageController(IAiTriageService ai, IDoctorService doctors) : ControllerBase
{
    /// <summary>Suggest a specialty (and matching doctors) from free-text symptoms.</summary>
    [HttpPost]
    public async Task<ActionResult<TriageResponse>> Suggest(TriageRequest request, CancellationToken ct)
    {
        var specialties = await doctors.GetSpecialtiesAsync();
        var suggestion = await ai.SuggestAsync(request.Symptoms, specialties, ct);
        var matches = await doctors.GetAsync(suggestion.Specialty, null, 1, 10);

        return Ok(new TriageResponse(
            suggestion.Specialty,
            suggestion.Source,
            "Informational only. This is not a medical diagnosis; seek urgent care for emergencies.",
            matches.Items));
    }
}