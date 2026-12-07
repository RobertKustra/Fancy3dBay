using System.Net;
using System.Net.Http.Json;
using Fancy3DBay.Application.Customers;
using Fancy3DBay.Application.PrintJobs;
using Fancy3DBay.Domain.Customers;
using Fancy3DBay.Domain.PrintJobs;

namespace Fancy3DBay.Api.Tests;

public class PrintIntakeFlowTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string NewSubject(string prefix) => $"{prefix}-{Guid.NewGuid():N}";

    private static MultipartFormDataContent Upload(byte[] content, string fileName = "dragon.stl", string title = "Dragon") => new()
    {
        { new StringContent(title), "title" },
        { new StringContent("Please use PLA"), "notes" },
        { new ByteArrayContent(content), "file", fileName },
    };

    private async Task<(HttpClient Client, CustomerDto Customer)> ApprovedCustomerAsync()
    {
        var subject = NewSubject("customer");
        var client = factory.CreateClientFor(subject);
        var customer = await (await client.PutAsync("/api/customers/me", null, Ct)).ReadAsAsync<CustomerDto>(Ct);

        using var op = factory.CreateClientFor(NewSubject("operator"), isOperator: true);
        var approve = await op.PostAsync($"/api/customers/{customer.Id}/approve", null, Ct);
        approve.EnsureSuccessStatusCode();

        return (client, customer);
    }

    [Fact]
    public async Task Probes_are_anonymous_and_ready_checks_the_database()
    {
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/ready", Ct)).StatusCode);
    }

    [Fact]
    public async Task Api_requires_authentication()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/print-jobs/mine", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task New_customer_is_pending_and_cannot_upload_until_approved()
    {
        using var client = factory.CreateClientFor(NewSubject("customer"));

        var registered = await (await client.PutAsync("/api/customers/me", null, Ct)).ReadAsAsync<CustomerDto>(Ct);
        var again = await (await client.PutAsync("/api/customers/me", null, Ct)).ReadAsAsync<CustomerDto>(Ct);
        var upload = await client.PostAsync("/api/print-jobs", Upload(new byte[200]), Ct);

        Assert.Equal(CustomerStatus.Pending, registered.Status);
        Assert.Equal(registered.Id, again.Id);
        Assert.Equal(HttpStatusCode.Forbidden, upload.StatusCode);
    }

    [Fact]
    public async Task Customer_cannot_use_operator_endpoints()
    {
        using var client = factory.CreateClientFor(NewSubject("customer"));

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/print-jobs/queue", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/customers", Ct)).StatusCode);
    }

    [Fact]
    public async Task Operator_sees_pending_registrations_in_the_approval_list()
    {
        using var client = factory.CreateClientFor(NewSubject("customer"));
        var registered = await (await client.PutAsync("/api/customers/me", null, Ct)).ReadAsAsync<CustomerDto>(Ct);

        using var op = factory.CreateClientFor(NewSubject("operator"), isOperator: true);
        var pending = await (await op.GetAsync("/api/customers?status=Pending", Ct)).ReadAsAsync<List<CustomerDto>>(Ct);

        Assert.Contains(pending, c => c.Id == registered.Id);
    }

    [Fact]
    public async Task Approved_customer_model_travels_from_upload_through_printing()
    {
        var (customer, _) = await ApprovedCustomerAsync();
        using var op = factory.CreateClientFor(NewSubject("operator"), isOperator: true);
        var model = Enumerable.Range(0, 5000).Select(i => (byte)(i % 251)).ToArray();

        var created = await customer.PostAsync("/api/print-jobs", Upload(model), Ct);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var job = await created.ReadAsAsync<PrintJobDto>(Ct);
        Assert.Equal(PrintJobStatus.Submitted, job.Status);

        var mine = await (await customer.GetAsync("/api/print-jobs/mine", Ct)).ReadAsAsync<List<PrintJobDto>>(Ct);
        Assert.Contains(mine, j => j.Id == job.Id);

        var queue = await (await op.GetAsync("/api/print-jobs/queue", Ct)).ReadAsAsync<List<PrintJobDto>>(Ct);
        Assert.Contains(queue, j => j.Id == job.Id && j.CustomerName is not null);

        var download = await op.GetAsync($"/api/print-jobs/{job.Id}/model", Ct);
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal(model, await download.Content.ReadAsByteArrayAsync(Ct));

        Assert.Equal(HttpStatusCode.OK, (await op.PostAsync($"/api/print-jobs/{job.Id}/accept", null, Ct)).StatusCode);
        var printed = await (await op.PostAsync($"/api/print-jobs/{job.Id}/printed", null, Ct)).ReadAsAsync<PrintJobDto>(Ct);
        Assert.Equal(PrintJobStatus.Printed, printed.Status);

        var after = await (await customer.GetAsync("/api/print-jobs/mine", Ct)).ReadAsAsync<List<PrintJobDto>>(Ct);
        Assert.Equal(PrintJobStatus.Printed, after.Single(j => j.Id == job.Id).Status);
    }

    [Fact]
    public async Task Operator_can_reject_with_a_reason()
    {
        var (customer, _) = await ApprovedCustomerAsync();
        using var op = factory.CreateClientFor(NewSubject("operator"), isOperator: true);
        var job = await (await customer.PostAsync("/api/print-jobs", Upload(new byte[300]), Ct)).ReadAsAsync<PrintJobDto>(Ct);

        var rejected = await op.PostAsJsonAsync($"/api/print-jobs/{job.Id}/reject", new { reason = "Not watertight" }, Ct);

        var dto = await rejected.ReadAsAsync<PrintJobDto>(Ct);
        Assert.Equal(PrintJobStatus.Rejected, dto.Status);
        Assert.Equal("Not watertight", dto.RejectionReason);
    }

    [Fact]
    public async Task Printing_a_job_that_was_not_accepted_is_a_conflict()
    {
        var (customer, _) = await ApprovedCustomerAsync();
        using var op = factory.CreateClientFor(NewSubject("operator"), isOperator: true);
        var job = await (await customer.PostAsync("/api/print-jobs", Upload(new byte[300]), Ct)).ReadAsAsync<PrintJobDto>(Ct);

        var response = await op.PostAsync($"/api/print-jobs/{job.Id}/printed", null, Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Another_customer_cannot_download_the_model()
    {
        var (owner, _) = await ApprovedCustomerAsync();
        var (other, _) = await ApprovedCustomerAsync();
        var job = await (await owner.PostAsync("/api/print-jobs", Upload(new byte[300]), Ct)).ReadAsAsync<PrintJobDto>(Ct);

        var response = await other.GetAsync($"/api/print-jobs/{job.Id}/model", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Unsupported_file_type_is_a_bad_request()
    {
        var (customer, _) = await ApprovedCustomerAsync();

        var response = await customer.PostAsync("/api/print-jobs", Upload(new byte[300], "notes.txt"), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Model_over_the_size_limit_is_rejected()
    {
        var (customer, _) = await ApprovedCustomerAsync();
        var tooBig = new byte[(int)(ApiFactory.MaxModelBytes + 512 * 1024)];

        var response = await customer.PostAsync("/api/print-jobs", Upload(tooBig), Ct);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }
}
