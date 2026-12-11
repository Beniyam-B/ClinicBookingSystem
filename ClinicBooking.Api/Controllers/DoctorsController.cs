using ClinicBooking.Api.Authorization;
using ClinicBooking.Api.Common;
using ClinicBooking.Api.DTOs;
using ClinicBooking.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicBooking.Api.Controllers;

[ApiController]
[Route("api/v1/doctors")]
[Produces("application/json")]
public sealed class DoctorsController(IDoctorService doctors) : ControllerBase
{
    /// <summary>List doctors (public). Filter by specialty or name, with paging.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<DoctorDto>>> List(
        [FromQuery] string? specialty, [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
        => Ok(await doctors.GetAsync(specialty, search, page, pageSize));

    [HttpGet("{id:int}")]
    [ProducesResponseType<DoctorDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DoctorDto>> GetById(int id) => Ok(await doctors.GetByIdAsync(id));

    /// <summary>Free 30-minute slots for a doctor on a given UTC date (defaults to today).</summary>
    [HttpGet("{id:int}/slots")]
    public async Task<ActionResult<IReadOnlyList<SlotDto>>> Slots(int id, [FromQuery] DateOnly? date)
        => Ok(await doctors.GetSlotsAsync(id, date ?? DateOnly.FromDateTime(DateTime.UtcNow)));

    [HttpPost]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType<DoctorDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DoctorDto>> Create(CreateDoctorRequest request)
    {
        var doctor = await doctors.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = doctor.Id }, doctor);
    }
}