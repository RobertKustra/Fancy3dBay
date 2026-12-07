namespace Fancy3DBay.Application.Abstractions;

public sealed record StoredFile(long SizeBytes, string Sha256);

/// <summary>Binary storage for model files, addressed by opaque keys.</summary>
public interface IFileStorage
{
    Task<StoredFile> SaveAsync(string key, Stream content, CancellationToken cancellationToken);

    /// <exception cref="FileNotFoundException">No file exists for the key.</exception>
    Task<Stream> OpenReadAsync(string key, CancellationToken cancellationToken);

    /// <summary>Removes the file; succeeds when it is already gone.</summary>
    Task DeleteAsync(string key, CancellationToken cancellationToken);
}
