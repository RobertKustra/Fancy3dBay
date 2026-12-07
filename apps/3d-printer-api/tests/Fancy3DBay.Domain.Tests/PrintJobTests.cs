using Fancy3DBay.Domain.PrintJobs;

namespace Fancy3DBay.Domain.Tests;

public class PrintJobTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 10, 0, 0, TimeSpan.Zero);
    private static readonly ModelFile Model = new("models/abc", "dragon.stl", "model/stl", 1024, new string('a', 64));

    private static PrintJob NewJob() =>
        PrintJob.Submit(Guid.NewGuid(), Guid.NewGuid(), "Dragon", null, Model, Now);

    [Fact]
    public void Submitted_job_starts_in_submitted_status()
    {
        var job = NewJob();

        Assert.Equal(PrintJobStatus.Submitted, job.Status);
        Assert.Equal(Now, job.SubmittedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Title_is_required(string title)
    {
        Assert.Throws<DomainException>(() =>
            PrintJob.Submit(Guid.NewGuid(), Guid.NewGuid(), title, null, Model, Now));
    }

    [Fact]
    public void Title_is_trimmed_and_length_limited()
    {
        var job = PrintJob.Submit(Guid.NewGuid(), Guid.NewGuid(), "  Dragon  ", "  ", Model, Now);

        Assert.Equal("Dragon", job.Title);
        Assert.Null(job.Notes);
        Assert.Throws<DomainException>(() =>
            PrintJob.Submit(Guid.NewGuid(), Guid.NewGuid(), new string('x', PrintJob.MaxTitleLength + 1), null, Model, Now));
    }

    [Fact]
    public void Happy_path_goes_submitted_accepted_printed()
    {
        var job = NewJob();

        job.Accept(Now.AddHours(1));
        job.MarkPrinted(Now.AddHours(2));

        Assert.Equal(PrintJobStatus.Printed, job.Status);
        Assert.Equal(Now.AddHours(2), job.UpdatedAt);
    }

    [Fact]
    public void Cannot_print_a_job_that_was_not_accepted()
    {
        var job = NewJob();

        Assert.Throws<DomainException>(() => job.MarkPrinted(Now));
    }

    [Fact]
    public void Reject_requires_reason_and_stores_it()
    {
        var job = NewJob();

        Assert.Throws<DomainException>(() => job.Reject(" ", Now));

        job.Reject("Model is not watertight", Now);

        Assert.Equal(PrintJobStatus.Rejected, job.Status);
        Assert.Equal("Model is not watertight", job.RejectionReason);
    }

    [Fact]
    public void Printed_job_cannot_be_rejected_or_accepted()
    {
        var job = NewJob();
        job.Accept(Now);
        job.MarkPrinted(Now);

        Assert.Throws<DomainException>(() => job.Reject("late", Now));
        Assert.Throws<DomainException>(() => job.Accept(Now));
    }
}
