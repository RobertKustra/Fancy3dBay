using Fancy3DBay.Application.Abstractions;
using Fancy3DBay.Domain;
using Fancy3DBay.Domain.Customers;
using Fancy3DBay.Domain.PrintJobs;

namespace Fancy3DBay.Application.PrintJobs;

public sealed class PrintJobService(
    IPrintJobRepository jobs,
    ICustomerRepository customers,
    IFileStorage storage,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    ModelUploadOptions options,
    TimeProvider time)
{
    public async Task<PrintJobDto> SubmitAsync(SubmitModelRequest request, CancellationToken cancellationToken)
    {
        var customer = await RequireApprovedCustomerAsync(cancellationToken);

        var fileName = ModelFileRules.NormalizeFileName(request.FileName)
            ?? throw new InvalidRequestException("A file name is required.");
        if (!ModelFileRules.TryGetContentType(Path.GetExtension(fileName), out var contentType))
        {
            throw new InvalidRequestException("Only STL, OBJ and 3MF files are accepted.");
        }

        var header = await ReadHeaderAsync(request.Content, cancellationToken);
        if (!ModelFileRules.HasValidHeader(Path.GetExtension(fileName), header.Span))
        {
            throw new InvalidRequestException("The file content does not match its extension.");
        }

        var jobId = Guid.CreateVersion7();
        var storageKey = $"models/{jobId:N}";

        using var body = new PrefixedStream(header, request.Content);
        var stored = await storage.SaveAsync(storageKey, body, cancellationToken);

        try
        {
            if (stored.SizeBytes > options.MaxSizeBytes)
            {
                throw new FileTooLargeException(options.MaxSizeBytes);
            }

            var job = PrintJob.Submit(
                jobId,
                customer.Id,
                request.Title,
                request.Notes,
                new ModelFile(storageKey, fileName, contentType, stored.SizeBytes, stored.Sha256),
                time.GetUtcNow());

            await jobs.AddAsync(job, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return PrintJobDto.From(job);
        }
        catch
        {
            // Do not leave an unreferenced file behind when the job cannot be stored.
            await storage.DeleteAsync(storageKey, CancellationToken.None);
            throw;
        }
    }

    public async Task<IReadOnlyList<PrintJobDto>> ListMineAsync(CancellationToken cancellationToken)
    {
        var customer = await customers.GetByExternalIdAsync(currentUser.ExternalId, cancellationToken);
        if (customer is null)
        {
            return [];
        }

        var found = await jobs.ListByCustomerAsync(customer.Id, cancellationToken);
        return [.. found.Select(job => PrintJobDto.From(job, customer.DisplayName))];
    }

    public async Task<IReadOnlyList<PrintJobDto>> ListOpenAsync(CancellationToken cancellationToken)
    {
        currentUser.RequireOperator();

        var found = await jobs.ListOpenAsync(cancellationToken);
        var owners = await customers.ListByIdsAsync([.. found.Select(job => job.CustomerId).Distinct()], cancellationToken);
        var names = owners.ToDictionary(c => c.Id, c => c.DisplayName);

        return [.. found.Select(job => PrintJobDto.From(job, names.GetValueOrDefault(job.CustomerId)))];
    }

    public Task<PrintJobDto> AcceptAsync(Guid id, CancellationToken cancellationToken) =>
        UpdateAsync(id, job => job.Accept(time.GetUtcNow()), cancellationToken);

    public Task<PrintJobDto> MarkPrintedAsync(Guid id, CancellationToken cancellationToken) =>
        UpdateAsync(id, job => job.MarkPrinted(time.GetUtcNow()), cancellationToken);

    public Task<PrintJobDto> RejectAsync(Guid id, string reason, CancellationToken cancellationToken) =>
        UpdateAsync(id, job => job.Reject(reason, time.GetUtcNow()), cancellationToken);

    /// <summary>Operators may download any model; customers only their own.</summary>
    public async Task<ModelDownload> OpenModelAsync(Guid id, CancellationToken cancellationToken)
    {
        var job = await jobs.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Print job not found.");

        if (!currentUser.IsOperator)
        {
            var customer = await customers.GetByExternalIdAsync(currentUser.ExternalId, cancellationToken);
            if (customer?.Id != job.CustomerId)
            {
                throw new NotFoundException("Print job not found.");
            }
        }

        var content = await storage.OpenReadAsync(job.Model.StorageKey, cancellationToken);
        return new ModelDownload(content, job.Model.OriginalFileName, job.Model.ContentType);
    }

    private async Task<PrintJobDto> UpdateAsync(Guid id, Action<PrintJob> change, CancellationToken cancellationToken)
    {
        currentUser.RequireOperator();

        var job = await jobs.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Print job not found.");

        change(job);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return PrintJobDto.From(job);
    }

    private async Task<Customer> RequireApprovedCustomerAsync(CancellationToken cancellationToken)
    {
        var customer = await customers.GetByExternalIdAsync(currentUser.ExternalId, cancellationToken)
            ?? throw new ForbiddenException("Register your account before sending models.");

        return customer.Status switch
        {
            CustomerStatus.Approved => customer,
            CustomerStatus.Pending => throw new ForbiddenException("Your account is awaiting approval."),
            _ => throw new ForbiddenException("Your registration was rejected."),
        };
    }

    private static async Task<ReadOnlyMemory<byte>> ReadHeaderAsync(Stream content, CancellationToken cancellationToken)
    {
        var buffer = new byte[ModelFileRules.HeaderLength];
        var read = 0;

        while (read < buffer.Length)
        {
            var count = await content.ReadAsync(buffer.AsMemory(read), cancellationToken);
            if (count == 0)
            {
                break;
            }

            read += count;
        }

        return buffer.AsMemory(0, read);
    }
}
