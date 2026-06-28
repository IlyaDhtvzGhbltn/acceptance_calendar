namespace AcceptanceSystem.Application.Common.Interfaces;

public interface IFileStorage
{
    Task<string> SaveAsync(string storagePath, Stream content, CancellationToken ct = default);
    Task<Stream> OpenReadAsync(string storagePath, CancellationToken ct = default);
    Task DeleteAsync(string storagePath, CancellationToken ct = default);
}
