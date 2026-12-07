namespace Fancy3DBay.Application.PrintJobs;

public sealed class ModelUploadOptions
{
    public long MaxSizeBytes { get; init; } = 100L * 1024 * 1024;
}
