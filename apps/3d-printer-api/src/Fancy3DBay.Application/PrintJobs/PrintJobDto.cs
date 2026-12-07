using Fancy3DBay.Domain.PrintJobs;

namespace Fancy3DBay.Application.PrintJobs;

public sealed record PrintJobDto(
    Guid Id,
    Guid CustomerId,
    string? CustomerName,
    string Title,
    string? Notes,
    PrintJobStatus Status,
    string? RejectionReason,
    string FileName,
    long FileSizeBytes,
    DateTimeOffset SubmittedAt,
    DateTimeOffset UpdatedAt)
{
    public static PrintJobDto From(PrintJob job, string? customerName = null) => new(
        job.Id,
        job.CustomerId,
        customerName,
        job.Title,
        job.Notes,
        job.Status,
        job.RejectionReason,
        job.Model.OriginalFileName,
        job.Model.SizeBytes,
        job.SubmittedAt,
        job.UpdatedAt);
}

public sealed record SubmitModelRequest(string Title, string? Notes, string FileName, Stream Content);

/// <summary>The caller owns <paramref name="Content"/> and must dispose it.</summary>
public sealed record ModelDownload(Stream Content, string FileName, string ContentType);
