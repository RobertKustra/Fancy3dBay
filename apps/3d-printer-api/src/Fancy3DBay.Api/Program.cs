using System.Security.Claims;
using System.Text.Json.Serialization;
using Fancy3DBay.Api;
using Fancy3DBay.Api.Endpoints;
using Fancy3DBay.Api.Security;
using Fancy3DBay.Application.Abstractions;
using Fancy3DBay.Application.Customers;
using Fancy3DBay.Application.PrintJobs;
using Fancy3DBay.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// Required settings fail the start-up instead of surfacing as errors on the first request.
string Required(string key) =>
    config[key] is { Length: > 0 } value ? value : throw new InvalidOperationException($"Configuration value '{key}' is required.");

var maxModelBytes = config.GetValue<long?>("Upload:MaxSizeBytes") ?? new ModelUploadOptions().MaxSizeBytes;

builder.Services.AddInfrastructure(Required("ConnectionStrings:DefaultConnection"), Required("Storage:RootPath"));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(new ModelUploadOptions { MaxSizeBytes = maxModelBytes });
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.AddScoped<CustomerService>();
builder.Services.AddScoped<PrintJobService>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = Required("Auth:Authority");
        options.RequireHttpsMetadata = config.GetValue<bool?>("Auth:RequireHttpsMetadata") ?? !builder.Environment.IsDevelopment();

        // In the cluster the public issuer URL is not resolvable, so discovery goes through the service address.
        if (config["Auth:MetadataAddress"] is { Length: > 0 } metadataAddress)
        {
            options.MetadataAddress = metadataAddress;
        }

        options.MapInboundClaims = false;
        options.TokenValidationParameters.RoleClaimType = "role";

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = context =>
            {
                if (context.Principal?.Identity is ClaimsIdentity identity)
                {
                    KeycloakRoleClaims.AddRealmRoles(identity);
                }

                return Task.CompletedTask;
            },
        };

        // An empty audience turns the check off, for identity providers without an audience mapper.
        if (config["Auth:Audience"] is { Length: > 0 } audience)
        {
            options.Audience = audience;
        }
        else
        {
            options.TokenValidationParameters.ValidateAudience = false;
        }
    });

// Secure by default: every endpoint needs a signed-in user unless it opts out.
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
{
    // Lets Swagger UI sign in through Keycloak; the browser reaches Keycloak at the issuer address.
    var openIdConnect = $"{Required("Auth:Authority").TrimEnd('/')}/protocol/openid-connect";
    document.Components ??= new OpenApiComponents();
    document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
    document.Components.SecuritySchemes["keycloak"] = new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.OAuth2,
        Flows = new OpenApiOAuthFlows
        {
            AuthorizationCode = new OpenApiOAuthFlow
            {
                AuthorizationUrl = new Uri($"{openIdConnect}/auth"),
                TokenUrl = new Uri($"{openIdConnect}/token"),
                Scopes = new Dictionary<string, string> { ["openid"] = "OpenID Connect" },
            },
        },
    };
    document.Security ??= [];
    document.Security.Add(new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("keycloak", document)] = ["openid"] });

    return Task.CompletedTask;
}));

builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);

var app = builder.Build();

// The OpenAPI document and Swagger UI are off in production; dev and test environments switch them on with ApiDocs:Enabled.
var apiDocsEnabled = config.GetValue<bool?>("ApiDocs:Enabled") ?? app.Environment.IsDevelopment();

app.UseExceptionHandler();

// Swagger UI is static files, so it must come before the fallback policy that would answer 401.
if (apiDocsEnabled)
{
    app.UseSwaggerUI(options =>
    {
        options.RoutePrefix = "api/swagger";
        options.SwaggerEndpoint("/api/openapi/v1.json", "v1");
        options.OAuthClientId("fancy3dbay-web");
        options.OAuthUsePkce();
        options.OAuthScopes("openid");
    });
}

app.UseAuthentication();
app.UseAuthorization();

// Probes hit the pod directly, so they stay outside the /api prefix routed by the ingress.
app.MapHealthChecks("/health/live", new() { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new() { Predicate = check => check.Tags.Contains("ready") }).AllowAnonymous();

if (apiDocsEnabled)
{
    app.MapOpenApi("/api/openapi/{documentName}.json").AllowAnonymous();
}

var api = app.MapGroup("/api");
api.MapCustomerEndpoints();
api.MapPrintJobEndpoints(maxModelBytes);

app.Run();

public partial class Program;
