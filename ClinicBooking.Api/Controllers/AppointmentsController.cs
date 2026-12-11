using ClinicBooking.Api.Authorization;
using ClinicBooking.Api.Common;
using ClinicBooking.Api.DTOs;
using ClinicBooking.Api.Models;
using ClinicBooking.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicBooking.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/appointments")]
[Produces("application/json")]
public sealed class AppointmentsController(IAppointmentService appointments) : ControllerBase
{
    /// <summary>Appointments visible to the caller (patients: own, doctors: own, admins: all).</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<AppointmentDto>>> List([FromQuery] AppointmentQuery query)
        => Ok(await appointments.GetAsync(query, User.ToCurrentUser()));

    [HttpGet("{id:int}")]
    [ProducesResponseType<AppointmentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AppointmentDto>> GetById(int id)
        => Ok(await appointments.GetByIdAsync(id, User.ToCurrentUser()));

    /// <summary>Book a slot. Returns 409 if the doctor or patient is already booked.</summary>
    [HttpPost]
    [Authorize(Policy = Policies.CanBook)]
    [ProducesResponseType<AppointmentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AppointmentDto>> Book(CreateAppointmentRequest request, CancellationToken ct)
    {
        var appointment = await appointments.BookAsync(request, User.ToCurrentUser(), ct);
        return CreatedAtAction(nameof(GetById), new { id = appointment.Id }, appointment);
    }

    /// <summary>Mark an appointment Completed (staff) or Cancelled.</summary>
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType<AppointmentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AppointmentDto>> UpdateStatus(int id, UpdateStatusRequest request, CancellationToken ct)
        => Ok(await appointments.UpdateStatusAsync(id, request.Status!.Value, User.ToCurrentUser(), ct));

    /// <summary>Cancel an appointment (204 No Content).</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        await appointments.UpdateStatusAsync(id, AppointmentStatus.Cancelled, User.ToCurrentUser(), ct);
        return NoContent();
    }
}