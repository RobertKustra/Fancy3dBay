using Fancy3DBay.Application.Abstractions;
using Fancy3DBay.Domain;
using Fancy3DBay.Domain.Customers;
using Fancy3DBay.Domain.PrintJobs;
using Fancy3DBay.Infrastructure.Persistence;
using Fancy3DBay.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Fancy3DBay.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, string connectionString, string fileStorageRoot)
    {
        services.AddDbContext<AppDbContext>(options => options
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention());

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<ICustomerRepository, EfCustomerRepository>();
        services.AddScoped<IPrintJobRepository, EfPrintJobRepository>();
        services.AddSingleton<IFileStorage>(new PvcFileStorage(fileStorageRoot));

        return services;
    }
}
