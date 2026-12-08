using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Testcontainers.Keycloak;

namespace Fancy3DBay.Api.Tests;

/// <summary>Runs the API with real JWT validation against a Keycloak seeded from the shipped realm file.</summary>
public sealed class KeycloakApiFactory : ApiFactory
{
    public const string Password = "Passw0rd!";

    // Created by the shipped realm itself, from OPERATOR_PASSWORD at import time.
    public const string OperatorUser = "operator@fancy3dbay.local";
    public const string CustomerUser = "anna.customer@fancy3dbay.test";
    public const string SecondCustomerUser = "bob.customer@fancy3dbay.test";
    public const string WebClient = "fancy3dbay-web";
    public const string ClientWithoutAudience = "fancy3dbay-noaud";

#pragma warning disable CS0618 // The replacement overloads need path types that Testcontainers does not expose for this use.
    private readonly KeycloakContainer _keycloak = new KeycloakBuilder("quay.io/keycloak/keycloak:26.4")
        .WithEnvironment("OPERATOR_PASSWORD", Password)
        .WithResourceMapping(WriteTestRealm(), "/opt/keycloak/data/import/")
        .WithCommand("--import-realm")
        .Build();
#pragma warning restore CS0618

    private string RealmUrl => $"{_keycloak.GetBaseAddress().TrimEnd('/')}/realms/fancy3dbay";

    public override async ValueTask InitializeAsync()
    {
        await _keycloak.StartAsync();
        await base.InitializeAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _keycloak.DisposeAsync();
    }

    public async Task<string> GetAccessTokenAsync(string user, string client = WebClient)
    {
        using var http = new HttpClient();
        var response = await http.PostAsync(
            $"{RealmUrl}/protocol/openid-connect/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "password",
                ["client_id"] = client,
                ["username"] = user,
                ["password"] = Password,
            }));

        response.EnsureSuccessStatusCode();
        var token = await response.Content.ReadFromJsonAsync<JsonObject>();
        return token!["access_token"]!.GetValue<string>();
    }

    public HttpClient CreateClientWithToken(string accessToken)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", accessToken);
        return client;
    }

    protected override void ConfigureAuthentication(IWebHostBuilder builder)
    {
        builder.UseSetting("Auth:Authority", RealmUrl);
        builder.UseSetting("Auth:Audience", "fancy3dbay-api");
    }

    /// <summary>The shipped realm plus what only tests need: password logins, users, and a client whose tokens lack the API audience.</summary>
    private static DirectoryInfo WriteTestRealm()
    {
        var realm = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fancy3dbay-realm.json")))!.AsObject();

        realm["sslRequired"] = "none";

        var clients = realm["clients"]!.AsArray();
        var web = clients[0]!.AsObject();
        web["directAccessGrantsEnabled"] = true;

        var withoutAudience = JsonNode.Parse(web.ToJsonString())!.AsObject();
        withoutAudience["clientId"] = ClientWithoutAudience;
        withoutAudience["protocolMappers"] = new JsonArray();
        clients.Add(withoutAudience);

        // Password logins cannot complete while the shipped operator must still change its initial password.
        var users = realm["users"]!.AsArray();
        users[0]!["requiredActions"] = new JsonArray();
        users.Add(User(CustomerUser, "Anna", "Customer", realmRoles: []));
        users.Add(User(SecondCustomerUser, "Bob", "Customer", realmRoles: []));

        var directory = Directory.CreateTempSubdirectory("fancy3dbay-realm-");
        File.WriteAllText(Path.Combine(directory.FullName, "fancy3dbay-realm.json"), realm.ToJsonString());

        return directory;
    }

    private static JsonObject User(string email, string firstName, string lastName, string[] realmRoles) => new()
    {
        ["username"] = email,
        ["email"] = email,
        ["firstName"] = firstName,
        ["lastName"] = lastName,
        ["enabled"] = true,
        ["emailVerified"] = true,
        ["credentials"] = new JsonArray(new JsonObject { ["type"] = "password", ["value"] = Password, ["temporary"] = false }),
        ["realmRoles"] = new JsonArray([.. realmRoles.Select(r => (JsonNode)JsonValue.Create(r)!)]),
    };
}
