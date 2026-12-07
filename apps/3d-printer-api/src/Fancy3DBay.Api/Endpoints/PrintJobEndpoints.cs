using Fancy3DBay.Application.PrintJobs;
using Microsoft.AspNetCore.Mvc;

namespace Fancy3DBay.Api.Endpoints;

internal sealed record SubmitPrintJobForm(string Title, string? Notes, IFormFile File);

internal sealed record RejectPrintJobRequest(string Reason);

internal static class PrintJobEndpoints
{
    // Room for the title and notes fields on top of the model file itself.
    private const long FormOverheadBytes = 1024 * 1024;

    public static void MapPrintJobEndpoints(this RouteGroupBuilder api, long maxModelBytes)
    {
        var group = api.MapGroup("/print-jobs").WithTags("Print jobs");

        group.MapPost("/", async ([FromForm] SubmitPrintJobForm form, PrintJobService service, CancellationToken ct) =>
            {
                await using var content = form.File.OpenReadStream();
                var job = await service.SubmitAsync(new SubmitModelRequest(form.Title, form.Notes, form.File.FileName, content), ct);

                return Results.Created($"/api/print-jobs/{job.Id}", job);
            })
            // Bearer tokens are not sent by browsers on their own, so there is no cross-site request to guard against.
            .DisableAntiforgery()
            .Produces<PrintJobDto>(StatusCodes.Status201Created)
            .WithMetadata(new RequestSizeLimitAttribute(maxModelBytes + FormOverheadBytes))
            .WithMetadata(new RequestFormLimitsAttribute { MultipartBodyLengthLimit = maxModelBytes + FormOverheadBytes });

        group.MapGet("/mine", (PrintJobService service, CancellationToken ct) => service.ListMineAsync(ct));

        group.MapGet("/queue", (PrintJobService service, CancellationToken ct) => service.ListOpenAsync(ct));

        group.MapGet("/{id:guid}/model", async (Guid id, PrintJobService service, CancellationToken ct) =>
        {
            var download = await service.OpenModelAsync(id, ct);
            return Results.File(download.Content, download.ContentType, download.FileName);
        }).Produces(StatusCodes.Status200OK, contentType: "application/octet-stream");

        group.MapPost("/{id:guid}/accept", (Guid id, PrintJobService service, CancellationToken ct) =>
            service.AcceptAsync(id, ct));

        group.MapPost("/{id:guid}/reject", (Guid id, RejectPrintJobRequest request, PrintJobService service, CancellationToken ct) =>
            service.RejectAsync(id, request.Reason, ct));

        group.MapPost("/{id:guid}/printed", (Guid id, PrintJobService service, CancellationToken ct) =>
            service.MarkPrintedAsync(id, ct));
    }
}
