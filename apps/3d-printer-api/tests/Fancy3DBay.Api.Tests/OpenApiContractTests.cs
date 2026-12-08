using System.Text.Json;
using System.Text.Json.Nodes;

namespace Fancy3DBay.Api.Tests;

/// <summary>Keeps the OpenAPI document that the web app generates its client from in step with the API.</summary>
public class OpenApiContractTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string UpdateVariable = "UPDATE_OPENAPI";

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    [Fact]
    public async Task Committed_document_matches_the_api()
    {
        using var client = factory.CreateClient();
        var response = await client.GetAsync("/api/openapi/v1.json", TestContext.Current.CancellationToken);
        var current = Normalize(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        var path = Path.Combine(RepositoryRoot(), "apps", "3d-printer-web", "src", "api", "openapi.json");

        if (Environment.GetEnvironmentVariable(UpdateVariable) == "1")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, current, TestContext.Current.CancellationToken);
            return;
        }

        Assert.True(File.Exists(path), $"{path} is missing. Run `make api-openapi`.");
        var committed = (await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken)).ReplaceLineEndings("\n");
        Assert.True(committed == current, "The API changed. Run `make api-openapi` and commit apps/3d-printer-web/src/api/openapi.json.");
    }

    [Fact]
    public async Task Document_offers_the_identity_provider_login_to_swagger_ui()
    {
        using var client = factory.CreateClient();
        var json = await client.GetStringAsync("/api/openapi/v1.json", TestContext.Current.CancellationToken);

        var flow = JsonNode.Parse(json)!["components"]!["securitySchemes"]!["keycloak"]!["flows"]!["authorizationCode"]!;
        Assert.Equal("https://idp.invalid/realms/test/protocol/openid-connect/auth", (string?)flow["authorizationUrl"]);
        Assert.Equal("https://idp.invalid/realms/test/protocol/openid-connect/token", (string?)flow["tokenUrl"]);
    }

    [Fact]
    public async Task Swagger_ui_is_served_without_signing_in()
    {
        using var client = factory.CreateClient();
        var response = await client.GetAsync("/api/swagger/index.html", TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
    }

    // The server URL is the test host and the security scheme holds the identity provider address; neither belongs in the web client.
    private static string Normalize(string json)
    {
        var document = JsonNode.Parse(json)!.AsObject();
        document.Remove("servers");
        document.Remove("security");
        document["components"]?.AsObject().Remove("securitySchemes");

        return document.ToJsonString(Indented).ReplaceLineEndings("\n") + "\n";
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "identity")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
