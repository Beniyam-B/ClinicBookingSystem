using ClinicBooking.Api.Authorization;
using ClinicBooking.Api.Common;
using ClinicBooking.Api.DTOs;
using ClinicBooking.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicBooking.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/patients")]
[Produces("application/json")]
public sealed class PatientsController(IPatientService patients) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = Policies.StaffOnly)]
    public async Task<ActionResult<PagedResult<PatientDto>>> List(
        [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
        => Ok(await patients.GetAsync(search, page, pageSize));

    [HttpGet("{id:int}")]
    [ProducesResponseType<PatientDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PatientDto>> GetById(int id) => Ok(await patients.GetByIdAsync(id, User.ToCurrentUser()));
}