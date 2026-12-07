namespace Fancy3DBay.Domain.PrintJobs;

public sealed class PrintJob
{
    public const int MaxTitleLength = 200;
    public const int MaxNotesLength = 2000;

    // Required by EF Core materialization; keeps the entity free of persistence attributes.
    private PrintJob() { }

    public Guid Id { get; private set; }

    public Guid CustomerId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string? Notes { get; private set; }

    public ModelFile Model { get; private set; } = null!;

    public PrintJobStatus Status { get; private set; }

    public string? RejectionReason { get; private set; }

    public DateTimeOffset SubmittedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static PrintJob Submit(Guid id, Guid customerId, string title, string? notes, ModelFile model, DateTimeOffset now)
    {
        title = title?.Trim() ?? string.Empty;
        if (title.Length is 0 or > MaxTitleLength)
        {
            throw new DomainException($"Title must be between 1 and {MaxTitleLength} characters.");
        }

        notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (notes?.Length > MaxNotesLength)
        {
            throw new DomainException($"Notes must not exceed {MaxNotesLength} characters.");
        }

        return new PrintJob
        {
            Id = id,
            CustomerId = customerId,
            Title = title,
            Notes = notes,
            Model = model,
            Status = PrintJobStatus.Submitted,
            SubmittedAt = now,
            UpdatedAt = now,
        };
    }

    public void Accept(DateTimeOffset now)
    {
        Require(PrintJobStatus.Submitted);
        Transition(PrintJobStatus.Accepted, now);
    }

    public void MarkPrinted(DateTimeOffset now)
    {
        Require(PrintJobStatus.Accepted);
        Transition(PrintJobStatus.Printed, now);
    }

    public void Reject(string reason, DateTimeOffset now)
    {
        Require(PrintJobStatus.Submitted, PrintJobStatus.Accepted);

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("A rejection reason is required.");
        }

        RejectionReason = reason.Trim();
        Transition(PrintJobStatus.Rejected, now);
    }

    private void Require(params PrintJobStatus[] allowed)
    {
        if (!allowed.Contains(Status))
        {
            throw new DomainException($"Print job is {Status}; this action requires {string.Join(" or ", allowed)}.");
        }
    }

    private void Transition(PrintJobStatus next, DateTimeOffset now)
    {
        Status = next;
        UpdatedAt = now;
    }
}
