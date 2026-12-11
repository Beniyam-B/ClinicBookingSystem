using ClinicBooking.Api.Authorization;
using ClinicBooking.Api.DTOs;
using ClinicBooking.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicBooking.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/patients/{patientId:int}/documents")]
public sealed class DocumentsController(IDocumentService documents) : ControllerBase
{
    /// <summary>Upload a PDF, PNG or JPEG (max 5 MB). Content is checked against the file signature.</summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6_000_000)]
    [ProducesResponseType<DocumentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DocumentDto>> Upload(int patientId, IFormFile file, CancellationToken ct)
    {
        var document = await documents.UploadAsync(patientId, file, User.ToCurrentUser(), ct);
        return CreatedAtAction(nameof(Download), new { patientId, documentId = document.Id }, document);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DocumentDto>>> List(int patientId)
        => Ok(await documents.ListAsync(patientId, User.ToCurrentUser()));

    [HttpGet("{documentId:int}")]
    public async Task<IActionResult> Download(int patientId, int documentId)
    {
        var (stream, contentType, fileName) = await documents.OpenAsync(patientId, documentId, User.ToCurrentUser());
        return File(stream, contentType, fileName);
    }
}