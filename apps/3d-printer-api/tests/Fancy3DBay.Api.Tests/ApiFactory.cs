using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Fancy3DBay.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace Fancy3DBay.Api.Tests;

/// <summary>Runs the real API against a real PostgreSQL and a temporary model directory.</summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const long MaxModelBytes = 1024 * 1024;

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private readonly string _storageRoot = Path.Combine(Path.GetTempPath(), $"fancy3dbay-api-{Guid.NewGuid():N}");

    public virtual async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .UseSnakeCaseNamingConvention()
            .Options;
        await using var db = new AppDbContext(options);
        await db.Database.MigrateAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();

        if (Directory.Exists(_storageRoot))
        {
            Directory.Delete(_storageRoot, recursive: true);
        }

        GC.SuppressFinalize(this);
    }

    public HttpClient CreateClientFor(string subject, bool isOperator = false)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.SubjectHeader, subject);
        if (isOperator)
        {
            client.DefaultRequestHeaders.Add(TestAuthHandler.OperatorHeader, "true");
        }

        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:DefaultConnection", _postgres.GetConnectionString());
        builder.UseSetting("Storage:RootPath", _storageRoot);
        builder.UseSetting("Upload:MaxSizeBytes", MaxModelBytes.ToString(CultureInfo.InvariantCulture));

        ConfigureAuthentication(builder);
    }

    /// <summary>Default: header-driven fake sign-in, so no identity provider is needed.</summary>
    protected virtual void ConfigureAuthentication(IWebHostBuilder builder)
    {
        builder.UseSetting("Auth:Authority", "https://idp.invalid/realms/test");

        builder.ConfigureTestServices(services => services
            .AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
            })
            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { }));
    }
}

public static class HttpClientExtensions
{
    public static async Task<T> ReadAsAsync<T>(this HttpResponseMessage response, CancellationToken cancellationToken) =>
        (await response.Content.ReadFromJsonAsync<T>(ApiFactory.Json, cancellationToken))!;
}
