using AcceptanceSystem.Application.Common.Interfaces;
using Microsoft.Extensions.Options;

namespace AcceptanceSystem.Infrastructure.FileStorage;

// storagePath — доверенный ключ (enum/Guid + Path.GetFileName в UploadAttachmentCommandHandler), не сырой ввод.
// Поэтому нет канонизации/проверки выхода за корень: path traversal недостижим по построению.
public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _rootPath;

    public LocalFileStorage(IOptions<FileStorageOptions> options)
    {
        _rootPath = options.Value.RootPath;
    }

    public async Task<string> SaveAsync(string storagePath, Stream content, CancellationToken ct = default)
    {
        var fullPath = Path.Combine(_rootPath, storagePath);
        var directory = Path.GetDirectoryName(fullPath)!;

        Directory.CreateDirectory(directory);

        await using var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true);
        await content.CopyToAsync(fileStream, ct);

        return storagePath;
    }

    public Task<Stream> OpenReadAsync(string storagePath, CancellationToken ct = default)
    {
        var fullPath = Path.Combine(_rootPath, storagePath);

        if (!File.Exists(fullPath))
            throw new FileNotFoundException($"File not found at path: {storagePath}");

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true);
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string storagePath, CancellationToken ct = default)
    {
        var fullPath = Path.Combine(_rootPath, storagePath);

        if (File.Exists(fullPath))
            File.Delete(fullPath);

        return Task.CompletedTask;
    }
}
