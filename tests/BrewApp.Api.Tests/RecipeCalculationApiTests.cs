using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using BrewApp.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace BrewApp.Api.Tests;

public sealed class RecipeCalculationApiTests(ApiApplicationFactory factory)
    : IClassFixture<ApiApplicationFactory>
{
    private const string Endpoint = "/api/v1/recipe-calculations";
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task ValidRequestReturnsCalculatedRecipe()
    {
        var (client, profiles) = await CreateClientWithProfilesAsync();
        using var clientScope = client;
        using var response = await client.PostAsJsonAsync(Endpoint, CreateValidRequest(profiles));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var root = body.RootElement;
        Assert.Equal(
            9.2m,
            root.GetProperty("volumes").GetProperty("volumeIntoFermenterL").GetDecimal());
        Assert.Equal(
            36.8m,
            root.GetProperty("dryHops")[0].GetProperty("amountG").GetDecimal());
        Assert.Equal(
            60m,
            root.GetProperty("mashMaltBill").GetProperty("items")[0]
                .GetProperty("percentage").GetDecimal());
    }

    [Fact]
    public async Task InvalidNestedValuesReturnValidationProblem()
    {
        var (client, profiles) = await CreateClientWithProfilesAsync();
        using var clientScope = client;
        var invalidRequest = CreateValidRequest(profiles);
        var recipe = invalidRequest["recipe"]!.AsObject();
        recipe["name"] = "";
        recipe["batchSizeL"] = 0;
        recipe["mashFermentables"] = new JsonArray();

        using var response = await client.PostAsJsonAsync(Endpoint, invalidRequest);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var errors = body.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("Recipe.Name", out _));
        Assert.True(errors.TryGetProperty("Recipe.BatchSizeL", out _));
        Assert.True(errors.TryGetProperty("Recipe.MashFermentables", out _));
    }

    [Fact]
    public async Task MissingRequiredProfilesReturnValidationProblem()
    {
        var (client, _) = await CreateClientWithProfilesAsync();
        using var clientScope = client;
        var invalidRequest = JsonNode.Parse(ValidRequest)!;
        using var response = await client.PostAsJsonAsync(Endpoint, invalidRequest);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty(
            "Recipe.SystemProfileId",
            out _));
    }

    [Fact]
    public async Task OpenApiDocumentIncludesRecipeCalculationEndpoint()
    {
        using var response = await _client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.True(
            body.RootElement.GetProperty("paths").TryGetProperty(Endpoint, out _));
    }

    [Fact]
    public async Task UnsupportedSaltIsRejected()
    {
        var (client, profiles) = await CreateClientWithProfilesAsync();
        using var clientScope = client;
        var invalidRequest = CreateValidRequest(profiles);
        invalidRequest["recipe"]!["saltSelections"]![0]!["saltName"] = "Sodium chloride";

        using var response = await client.PostAsJsonAsync(Endpoint, invalidRequest);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CalculationEndpointRequiresAuthentication()
    {
        using var response = await _client.PostAsJsonAsync(Endpoint, JsonNode.Parse(ValidRequest));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProfilesOwnedByAnotherUserCannotBeUsedForCalculation()
    {
        var (ownerClient, ownerProfiles) = await CreateClientWithProfilesAsync();
        using var ownerScope = ownerClient;
        var (otherClient, _) = await CreateClientWithProfilesAsync();
        using var otherScope = otherClient;

        using var response = await otherClient.PostAsJsonAsync(
            Endpoint,
            CreateValidRequest(ownerProfiles));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static JsonObject CreateValidRequest(ProfileIds profiles)
    {
        var request = JsonNode.Parse(ValidRequest)!.AsObject();
        var recipe = request["recipe"]!.AsObject();
        recipe["systemProfileId"] = profiles.System.ToString();
        recipe["sourceWaterProfileId"] = profiles.SourceWater.ToString();
        recipe["targetWaterProfileId"] = profiles.TargetWater.ToString();
        return request;
    }

    private async Task<(HttpClient Client, ProfileIds Profiles)> CreateClientWithProfilesAsync()
    {
        var email = $"calculator-{Guid.NewGuid():N}@example.test";
        const string password = "Brewing!12345";
        using var registrationResponse = await _client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { name = "Test brewer", email, password });
        Assert.Equal(HttpStatusCode.OK, registrationResponse.StatusCode);

        using var loginResponse = await _client.PostAsJsonAsync(
            "/api/v1/identity/login",
            new { email, password });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        using var loginBody = await JsonDocument.ParseAsync(
            await loginResponse.Content.ReadAsStreamAsync());
        var accessToken = loginBody.RootElement.GetProperty("accessToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(accessToken));

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);
        var profiles = await CreateProfilesAsync(client);
        return (client, profiles);
    }

    private static async Task<ProfileIds> CreateProfilesAsync(HttpClient client)
    {
        using var systemResponse = await client.PostAsJsonAsync(
            "/api/v1/system-profiles",
            new
            {
                name = "Test system",
                minMashVolumeL = 10m,
                maxGrainPerMashKg = 2.6m,
                boilOffLitersPerHour = 3m,
                trubLossLiters = 1.2m,
                mashEfficiency = 0.72m,
                boilerDiameterMm = 348m,
                systemWeightKg = 15m
            });
        Assert.Equal(HttpStatusCode.Created, systemResponse.StatusCode);
        using var systemBody = await JsonDocument.ParseAsync(await systemResponse.Content.ReadAsStreamAsync());
        var systemId = systemBody.RootElement.GetProperty("id").GetGuid();

        using var sourceWaterResponse = await client.PostAsJsonAsync(
            "/api/v1/water-profiles",
            new
            {
                name = "Source water",
                ions = new[]
                {
                    new { ionName = "Chloride", amountMgPerL = 6.8m },
                    new { ionName = "Sulfate", amountMgPerL = 9.4m }
                }
            });
        Assert.Equal(HttpStatusCode.Created, sourceWaterResponse.StatusCode);
        using var sourceWaterBody = await JsonDocument.ParseAsync(
            await sourceWaterResponse.Content.ReadAsStreamAsync());
        var sourceWaterId = sourceWaterBody.RootElement.GetProperty("id").GetGuid();

        using var targetWaterResponse = await client.PostAsJsonAsync(
            "/api/v1/water-profiles",
            new
            {
                name = "Target water",
                ions = new[]
                {
                    new { ionName = "Chloride", amountMgPerL = 60m },
                    new { ionName = "Sulfate", amountMgPerL = 50m }
                }
            });
        Assert.Equal(HttpStatusCode.Created, targetWaterResponse.StatusCode);
        using var targetWaterBody = await JsonDocument.ParseAsync(
            await targetWaterResponse.Content.ReadAsStreamAsync());
        var targetWaterId = targetWaterBody.RootElement.GetProperty("id").GetGuid();

        return new ProfileIds(systemId, sourceWaterId, targetWaterId);
    }

    private sealed record ProfileIds(Guid System, Guid SourceWater, Guid TargetWater);

    private const string ValidRequest = """
        {
          "recipe": {
            "name": "Test porter",
            "batchSizeL": 9.2,
            "boilTimeMin": 120,
            "targetOgPlato": 20.5,
            "targetIbu": 35,
            "mashFermentables": [
              { "name": "Pale Ale Malt", "percentage": 60 },
              { "name": "Munich I", "percentage": 40 }
            ],
            "boilHops": [
              { "name": "Magnum", "ibuPercentage": 85, "boilTimeMin": 60 },
              { "name": "Styrian golding", "ibuPercentage": 15, "boilTimeMin": 15 }
            ],
            "dryHops": [
              { "name": "Idaho 7", "gramsPerLiter": 4, "contactTimeDays": 3 }
            ],
            "saltSelections": [
              { "ionName": "Chloride", "saltName": "Calcium chloride" },
              { "ionName": "Sulfate", "saltName": "Calcium sulfate" }
            ]
          }
        }
        """;
}

public sealed class ApiApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();
        builder.UseEnvironment("Testing");
        builder.UseSetting(
            "ConnectionStrings:DefaultConnection",
            "Host=localhost;Database=not-used;Username=not-used;Password=not-used");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<BrewAppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<BrewAppDbContext>>();
            services.AddDbContext<BrewAppDbContext>(options => options.UseSqlite(_connection));
            services.AddHostedService<TestDatabaseInitializer>();
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
        }
    }
}

internal sealed class TestDatabaseInitializer(IServiceScopeFactory scopeFactory) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BrewAppDbContext>();
        await dbContext.Database.EnsureCreatedAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
