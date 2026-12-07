using NetArchTest.Rules;

namespace Fancy3DBay.ArchitectureTests;

public class OnionArchitectureTests
{
    private const string Domain = "Fancy3DBay.Domain";
    private const string Application = "Fancy3DBay.Application";
    private const string Infrastructure = "Fancy3DBay.Infrastructure";
    private const string Api = "Fancy3DBay.Api";

    // Frameworks that must stay out of the inner layers; project references alone do not stop NuGet additions.
    private static readonly string[] Frameworks =
    [
        "Microsoft.EntityFrameworkCore",
        "Microsoft.AspNetCore",
        "Npgsql",
    ];

    [Fact]
    public void Domain_depends_on_no_other_layer_or_framework()
    {
        var result = Types.InAssembly(typeof(Domain.AssemblyMarker).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny([Application, Infrastructure, Api, .. Frameworks])
            .GetResult();

        Assert.True(result.IsSuccessful, Failing(result));
    }

    [Fact]
    public void Application_depends_only_on_Domain()
    {
        var result = Types.InAssembly(typeof(Application.AssemblyMarker).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny([Infrastructure, Api, .. Frameworks])
            .GetResult();

        Assert.True(result.IsSuccessful, Failing(result));
    }

    [Fact]
    public void Infrastructure_does_not_depend_on_Api()
    {
        var result = Types.InAssembly(typeof(Infrastructure.AssemblyMarker).Assembly)
            .ShouldNot()
            .HaveDependencyOn(Api)
            .GetResult();

        Assert.True(result.IsSuccessful, Failing(result));
    }

    private static string Failing(NetArchTest.Rules.TestResult result) =>
        string.Join(", ", result.FailingTypeNames ?? []);
}
