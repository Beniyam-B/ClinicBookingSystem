using ClinicBooking.Api.Authorization;
using ClinicBooking.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicBooking.Api.Controllers;

[ApiController]
[Authorize(Policy = Policies.AdminOnly)]
[Route("api/v1/admin")]
[Produces("application/json")]
public sealed class AdminController(IEmailOutbox outbox) : ControllerBase
{
    /// <summary>The most recent emails the system "sent" (confirmations, cancellations, reminders).</summary>
    [HttpGet("outbox")]
    public ActionResult<IReadOnlyList<EmailMessage>> Outbox() => Ok(outbox.Recent());
}