namespace Fancy3DBay.Domain.PrintJobs;

/// <param name="StorageKey">Opaque key understood only by the file storage; never a file path.</param>
public sealed record ModelFile(
    string StorageKey,
    string OriginalFileName,
    string ContentType,
    long SizeBytes,
    string Sha256);
