using ClinicBooking.Api.Authorization;
using ClinicBooking.Api.Common;
using ClinicBooking.Api.Configuration;
using ClinicBooking.Api.Data;
using ClinicBooking.Api.DTOs;
using ClinicBooking.Api.Mappers;
using ClinicBooking.Api.Models;
using Microsoft.Extensions.Options;

namespace ClinicBooking.Api.Services;

public interface IDocumentService
{
    Task<DocumentDto> UploadAsync(int patientId, IFormFile file, CurrentUser user, CancellationToken ct);
    Task<IReadOnlyList<DocumentDto>> ListAsync(int patientId, CurrentUser user);
    Task<(Stream Stream, string ContentType, string FileName)> OpenAsync(int patientId, int documentId, CurrentUser user);
}

public sealed class DocumentService(ClinicStore store, IFileStorage storage, IOptions<UploadOptions> options, ILogger<DocumentService> logger) : IDocumentService
{
    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg"
    };

    public async Task<DocumentDto> UploadAsync(int patientId, IFormFile file, CurrentUser user, CancellationToken ct)
    {
        EnsureAccess(patientId, user);
        var settings = options.Value;

        if (file is null || file.Length == 0)
            throw new ValidationFailedException("A non-empty file is required.");
        if (file.Length > settings.MaxBytes)
            throw new ValidationFailedException($"File is too large. Maximum size is {settings.MaxBytes / 1024 / 1024} MB.");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var allowed = settings.AllowedExtensions.Length > 0 ? settings.AllowedExtensions : [".pdf", ".png", ".jpg", ".jpeg"];
        if (!allowed.Contains(extension) || !ContentTypes.ContainsKey(extension))
            throw new ValidationFailedException($"File type '{extension}' is not allowed. Allowed: {string.Join(", ", allowed)}.");

        var header = new byte[8];
        int read;
        await using (var stream = file.OpenReadStream())
            read = await stream.ReadAsync(header.AsMemory(0, header.Length), ct);
        if (!SignatureMatches(extension, header[..read]))
            throw new ValidationFailedException("The file content does not match its extension.");

        var storedName = await storage.SaveAsync(file, extension, ct);
        var displayName = Path.GetFileName(file.FileName);
        if (displayName.Length > 100) displayName = displayName[..100];

        var document = new PatientDocument
        {
            Id = store.NextDocumentId(),
            PatientId = patientId,
            OriginalFileName = displayName,
            StoredFileName = storedName,
            ContentType = ContentTypes[extension],
            SizeBytes = file.Length
        };
        store.Documents[document.Id] = document;

        logger.LogInformation("Document {DocumentId} ({Bytes} bytes) uploaded for patient {PatientId}", document.Id, document.SizeBytes, patientId);
        return document.ToDto();
    }

    public Task<IReadOnlyList<DocumentDto>> ListAsync(int patientId, CurrentUser user)
    {
        EnsureAccess(patientId, user);
        IReadOnlyList<DocumentDto> list = store.Documents.Values
            .Where(d => d.PatientId == patientId)
            .OrderByDescending(d => d.UploadedAtUtc)
            .Select(d => d.ToDto())
            .ToList();
        return Task.FromResult(list);
    }

    public Task<(Stream Stream, string ContentType, string FileName)> OpenAsync(int patientId, int documentId, CurrentUser user)
    {
        EnsureAccess(patientId, user);
        if (!store.Documents.TryGetValue(documentId, out var document) || document.PatientId != patientId)
            throw new NotFoundException($"Document {documentId} was not found.");

        return Task.FromResult((storage.Open(document.StoredFileName), document.ContentType, document.OriginalFileName));
    }

    private void EnsureAccess(int patientId, CurrentUser user)
    {
        if (!store.Patients.ContainsKey(patientId))
            throw new NotFoundException($"Patient {patientId} was not found.");
        if (user.IsPatient && user.PatientId != patientId)
            throw new ForbiddenException("Patients can only access their own documents.");
    }

    private static bool SignatureMatches(string extension, byte[] h) => extension switch
    {
        ".pdf" => h.Length >= 4 && h[0] == 0x25 && h[1] == 0x50 && h[2] == 0x44 && h[3] == 0x46,
        ".png" => h.Length >= 8 && h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47
                  && h[4] == 0x0D && h[5] == 0x0A && h[6] == 0x1A && h[7] == 0x0A,
        ".jpg" or ".jpeg" => h.Length >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF,
        _ => false
    };
}