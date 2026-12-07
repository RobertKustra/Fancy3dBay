using Fancy3DBay.Application.PrintJobs;
using Fancy3DBay.Domain;
using Fancy3DBay.Domain.Customers;
using Fancy3DBay.Domain.PrintJobs;

namespace Fancy3DBay.Application.Tests;

public class PrintJobServiceTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static SubmitModelRequest Request(Stream content, string fileName = "dragon.stl", string title = "Dragon") =>
        new(title, null, fileName, content);

    private static Fixture ApprovedCustomerFixture(long maxSizeBytes = 1024 * 1024)
    {
        var fixture = new Fixture(maxSizeBytes);
        fixture.AddCustomer(fixture.User.ExternalId, CustomerStatus.Approved);
        return fixture;
    }

    [Fact]
    public async Task Approved_customer_submits_a_model()
    {
        var fixture = ApprovedCustomerFixture();

        var job = await fixture.PrintJobService.SubmitAsync(Request(Fixture.BinaryStl(200)), Ct);

        Assert.Equal(PrintJobStatus.Submitted, job.Status);
        Assert.Equal(200, job.FileSizeBytes);
        var stored = Assert.Single(fixture.Jobs.Items);
        Assert.Equal(200, fixture.Storage.Files[stored.Model.StorageKey].Length);
        Assert.Equal("model/stl", stored.Model.ContentType);
        Assert.Equal(64, stored.Model.Sha256.Length);
    }

    [Theory]
    [InlineData(CustomerStatus.Pending)]
    [InlineData(CustomerStatus.Rejected)]
    public async Task Customer_that_is_not_approved_cannot_submit(CustomerStatus status)
    {
        var fixture = new Fixture();
        fixture.AddCustomer(fixture.User.ExternalId, status);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            fixture.PrintJobService.SubmitAsync(Request(Fixture.BinaryStl()), Ct));

        Assert.Empty(fixture.Storage.Files);
    }

    [Fact]
    public async Task Unregistered_user_cannot_submit()
    {
        var fixture = new Fixture();

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            fixture.PrintJobService.SubmitAsync(Request(Fixture.BinaryStl()), Ct));
    }

    [Theory]
    [InlineData("notes.txt")]
    [InlineData("model")]
    [InlineData("virus.exe")]
    public async Task Unsupported_extension_is_rejected_before_storing(string fileName)
    {
        var fixture = ApprovedCustomerFixture();

        await Assert.ThrowsAsync<InvalidRequestException>(() =>
            fixture.PrintJobService.SubmitAsync(Request(Fixture.BinaryStl(), fileName), Ct));

        Assert.Empty(fixture.Storage.Files);
    }

    [Fact]
    public async Task Executable_renamed_to_stl_is_rejected()
    {
        var fixture = ApprovedCustomerFixture();
        var exe = new byte[300];
        exe[0] = (byte)'M';
        exe[1] = (byte)'Z';

        await Assert.ThrowsAsync<InvalidRequestException>(() =>
            fixture.PrintJobService.SubmitAsync(Request(new MemoryStream(exe)), Ct));

        Assert.Empty(fixture.Storage.Files);
    }

    [Fact]
    public async Task Empty_file_is_rejected()
    {
        var fixture = ApprovedCustomerFixture();

        await Assert.ThrowsAsync<InvalidRequestException>(() =>
            fixture.PrintJobService.SubmitAsync(Request(new MemoryStream()), Ct));
    }

    [Fact]
    public async Task Ascii_obj_and_zip_3mf_are_accepted()
    {
        var fixture = ApprovedCustomerFixture();
        var obj = "# cube\nv 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n"u8.ToArray();
        var threeMf = new byte[] { (byte)'P', (byte)'K', 3, 4, 0, 0, 0, 0 };

        await fixture.PrintJobService.SubmitAsync(Request(new MemoryStream(obj), "cube.obj", "Cube"), Ct);
        await fixture.PrintJobService.SubmitAsync(Request(new MemoryStream(threeMf), "plate.3MF", "Plate"), Ct);

        Assert.Equal(2, fixture.Jobs.Items.Count);
    }

    [Fact]
    public async Task Oversized_file_is_rejected_and_removed_from_storage()
    {
        var fixture = ApprovedCustomerFixture(maxSizeBytes: 1000);

        await Assert.ThrowsAsync<FileTooLargeException>(() =>
            fixture.PrintJobService.SubmitAsync(Request(Fixture.BinaryStl(5000)), Ct));

        Assert.Empty(fixture.Storage.Files);
        Assert.Empty(fixture.Jobs.Items);
    }

    [Fact]
    public async Task Invalid_title_removes_the_stored_file()
    {
        var fixture = ApprovedCustomerFixture();

        await Assert.ThrowsAsync<DomainException>(() =>
            fixture.PrintJobService.SubmitAsync(Request(Fixture.BinaryStl(), title: " "), Ct));

        Assert.Empty(fixture.Storage.Files);
    }

    [Fact]
    public async Task Operator_queue_lists_open_jobs_with_customer_names()
    {
        var fixture = ApprovedCustomerFixture();
        await fixture.PrintJobService.SubmitAsync(Request(Fixture.BinaryStl()), Ct);

        await Assert.ThrowsAsync<ForbiddenException>(() => fixture.PrintJobService.ListOpenAsync(Ct));

        fixture.User.IsOperator = true;
        var queue = await fixture.PrintJobService.ListOpenAsync(Ct);

        var item = Assert.Single(queue);
        Assert.Equal("sub-anna", item.CustomerName);
    }

    [Fact]
    public async Task Operator_runs_the_job_through_to_printed()
    {
        var fixture = ApprovedCustomerFixture();
        var job = await fixture.PrintJobService.SubmitAsync(Request(Fixture.BinaryStl()), Ct);
        fixture.User.IsOperator = true;

        await fixture.PrintJobService.AcceptAsync(job.Id, Ct);
        var printed = await fixture.PrintJobService.MarkPrintedAsync(job.Id, Ct);

        Assert.Equal(PrintJobStatus.Printed, printed.Status);
        Assert.Empty(await fixture.PrintJobService.ListOpenAsync(Ct));
    }

    [Fact]
    public async Task Customer_cannot_change_job_status()
    {
        var fixture = ApprovedCustomerFixture();
        var job = await fixture.PrintJobService.SubmitAsync(Request(Fixture.BinaryStl()), Ct);

        await Assert.ThrowsAsync<ForbiddenException>(() => fixture.PrintJobService.AcceptAsync(job.Id, Ct));
    }

    [Fact]
    public async Task Owner_and_operator_can_download_but_other_customers_cannot()
    {
        var fixture = ApprovedCustomerFixture();
        var job = await fixture.PrintJobService.SubmitAsync(Request(Fixture.BinaryStl(150)), Ct);

        await using (var owned = (await fixture.PrintJobService.OpenModelAsync(job.Id, Ct)).Content)
        {
            Assert.Equal(150, owned.Length);
        }

        fixture.User.ExternalId = "sub-mallory";
        fixture.AddCustomer("sub-mallory", CustomerStatus.Approved);
        await Assert.ThrowsAsync<NotFoundException>(() => fixture.PrintJobService.OpenModelAsync(job.Id, Ct));

        fixture.User.IsOperator = true;
        var download = await fixture.PrintJobService.OpenModelAsync(job.Id, Ct);
        await download.Content.DisposeAsync();
        Assert.Equal("dragon.stl", download.FileName);
    }

    [Fact]
    public async Task My_jobs_only_contains_own_jobs()
    {
        var fixture = ApprovedCustomerFixture();
        await fixture.PrintJobService.SubmitAsync(Request(Fixture.BinaryStl()), Ct);
        fixture.User.ExternalId = "sub-other";
        fixture.AddCustomer("sub-other", CustomerStatus.Approved);

        Assert.Empty(await fixture.PrintJobService.ListMineAsync(Ct));
    }
}
