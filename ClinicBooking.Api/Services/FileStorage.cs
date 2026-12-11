using ClinicBooking.Api.Common;
using ClinicBooking.Api.Configuration;
using Microsoft.Extensions.Options;

namespace ClinicBooking.Api.Services;

public interface IFileStorage
{
    Task<string> SaveAsync(IFormFile file, string extension, CancellationToken ct);
    Stream Open(string storedName);
}

public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(IOptions<UploadOptions> options, IWebHostEnvironment env)
    {
        _root = Path.Combine(env.ContentRootPath, options.Value.Directory);
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(IFormFile file, string extension, CancellationToken ct)
    {
        // The stored name is generated server-side; the client file name is never used as a path.
        var storedName = $"{Guid.NewGuid():N}{extension}";
        await using var target = File.Create(Path.Combine(_root, storedName));
        await file.CopyToAsync(target, ct);
        return storedName;
    }

    public Stream Open(string storedName)
    {
        var path = Path.Combine(_root, Path.GetFileName(storedName));
        if (!File.Exists(path))
            throw new NotFoundException("The stored file is missing.");
        return File.OpenRead(path);
    }
}