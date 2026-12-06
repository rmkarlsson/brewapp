using System.Net;
using System.Net.Http.Json;
using System.Text;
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
        using var content = new StringContent(ValidRequest, Encoding.UTF8, "application/json");
        using var response = await _client.PostAsync(Endpoint, content);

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
        var invalidRequest = JsonNode.Parse(ValidRequest)!.AsObject();
        var recipe = invalidRequest["recipe"]!.AsObject();
        recipe["name"] = "";
        recipe["batchSizeL"] = 0;
        recipe["mashFermentables"] = new JsonArray();

        using var response = await _client.PostAsJsonAsync(Endpoint, invalidRequest);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var errors = body.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("Recipe.Name", out _));
        Assert.True(errors.TryGetProperty("Recipe.BatchSizeL", out _));
        Assert.True(errors.TryGetProperty("Recipe.MashFermentables", out _));
    }

    [Fact]
    public async Task MissingRequiredContextReturnsBadRequestProblemDetails()
    {
        const string request = """
            {
              "recipe": {
                "name": "Test porter",
                "batchSizeL": 9.2,
                "boilTimeMin": 120,
                "targetOgPlato": 20.5,
                "targetIbu": 35,
                "mashFermentables": [{ "name": "Pale malt", "percentage": 100 }],
                "boilHops": [],
                "dryHops": [],
                "saltSelections": []
              },
              "context": {}
            }
            """;

        using var content = new StringContent(request, Encoding.UTF8, "application/json");
        using var response = await _client.PostAsync(Endpoint, content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.False(string.IsNullOrWhiteSpace(body.RootElement.GetProperty("title").GetString()));
        Assert.Equal(400, body.RootElement.GetProperty("status").GetInt32());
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

    private const string ValidRequest = """
        {
          "recipe": {
            "name": "Test porter",
            "batchSizeL": 9.2,
            "boilTimeMin": 120,
            "targetOgPlato": 20.5,
            "targetIbu": 35,
            "mashFermentables": [
              { "name": "Pale malt", "percentage": 60 },
              { "name": "Munich malt", "percentage": 40 }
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
          },
          "context": {
            "system": {
              "name": "Test system",
              "boilOffLitersPerHour": 3,
              "trubLossLiters": 1.2
            },
            "mashEfficiency": 0.72,
            "maltCatalog": [
              { "name": "Pale malt", "extractPotential": 0.8 },
              { "name": "Munich malt", "extractPotential": 0.7 }
            ],
            "hopCatalog": [
              { "name": "Magnum", "alphaAcidFraction": 0.17 },
              { "name": "Styrian golding", "alphaAcidFraction": 0.032 },
              { "name": "Idaho 7", "alphaAcidFraction": 0.12 }
            ],
            "sourceWater": {
              "name": "Source water",
              "ions": [
                { "ionName": "Chloride", "amountMgPerL": 6.8 },
                { "ionName": "Sulfate", "amountMgPerL": 9.4 }
              ]
            },
            "targetWater": {
              "name": "Target water",
              "ions": [
                { "ionName": "Chloride", "amountMgPerL": 60 },
                { "ionName": "Sulfate", "amountMgPerL": 50 }
              ]
            },
            "saltCatalog": [
              {
                "name": "Calcium chloride",
                "ionMassFractions": { "Chloride": 0.492 }
              },
              {
                "name": "Calcium sulfate",
                "ionMassFractions": { "Sulfate": 0.662 }
              }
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
