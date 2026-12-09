using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using BrewApp.Api.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace BrewApp.Api.Tests;

public sealed class RecipePersistenceApiTests(ApiApplicationFactory factory)
    : IClassFixture<ApiApplicationFactory>
{
    private readonly HttpClient _anonymousClient = factory.CreateClient();

    [Fact]
    public async Task RecipeEndpointsRequireAuthentication()
    {
        using var response = await _anonymousClient.GetAsync("/api/v1/recipes");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task IdentityRegistrationCannotCreateAnAccountWithoutAName()
    {
        using var response = await _anonymousClient.PostAsJsonAsync(
            "/api/v1/identity/register",
            new { email = $"unnamed-{Guid.NewGuid():N}@example.test", password = "Brewing!12345" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task BrewingProfilesArePrivateToTheirOwner()
    {
        using var ownerClient = await CreateAuthenticatedClientAsync();
        var profiles = await CreateProfilesAsync(ownerClient);

        using var systemsResponse = await ownerClient.GetAsync("/api/v1/system-profiles");
        using var waterResponse = await ownerClient.GetAsync(
            $"/api/v1/water-profiles/{profiles.SourceWater}");
        Assert.Equal(HttpStatusCode.OK, systemsResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, waterResponse.StatusCode);

        using var otherClient = await CreateAuthenticatedClientAsync();
        using var otherSystemResponse = await otherClient.GetAsync(
            $"/api/v1/system-profiles/{profiles.System}");
        using var otherWaterResponse = await otherClient.GetAsync(
            $"/api/v1/water-profiles/{profiles.SourceWater}");
        Assert.Equal(HttpStatusCode.NotFound, otherSystemResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, otherWaterResponse.StatusCode);
    }

    [Fact]
    public async Task RegistrationPersistsTheAccountName()
    {
        var email = $"named-{Guid.NewGuid():N}@example.test";
        const string displayName = "Named brewer";
        using var response = await _anonymousClient.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { name = displayName, email, password = "Brewing!12345" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync(email);

        Assert.NotNull(user);
        Assert.Equal(displayName, user.DisplayName);
    }

    [Fact]
    public async Task DraftsFreezeIntoImmutableSequentialVersionsOwnedByTheUser()
    {
        using var ownerClient = await CreateAuthenticatedClientAsync();
        var profiles = await CreateProfilesAsync(ownerClient);
        using var createResponse = await ownerClient.PostAsJsonAsync(
            "/api/v1/recipes",
            CreateDraft("First draft", profiles));

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        using var createdBody = await JsonDocument.ParseAsync(
            await createResponse.Content.ReadAsStreamAsync());
        var recipeId = createdBody.RootElement.GetProperty("id").GetGuid();
        Assert.NotNull(createResponse.Headers.Location);
        Assert.Equal("First draft", createdBody.RootElement.GetProperty("draft").GetProperty("name").GetString());

        using var listResponse = await ownerClient.GetAsync("/api/v1/recipes");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        using var listBody = await JsonDocument.ParseAsync(await listResponse.Content.ReadAsStreamAsync());
        Assert.Contains(
            listBody.RootElement.EnumerateArray(),
            recipe => recipe.GetProperty("id").GetGuid() == recipeId);

        using var firstFreezeResponse = await ownerClient.PostAsync(
            $"/api/v1/recipes/{recipeId}/freeze",
            content: null);
        Assert.Equal(HttpStatusCode.Created, firstFreezeResponse.StatusCode);
        using var firstVersionBody = await JsonDocument.ParseAsync(
            await firstFreezeResponse.Content.ReadAsStreamAsync());
        Assert.Equal(1, firstVersionBody.RootElement.GetProperty("versionNumber").GetInt32());
        Assert.Equal(
            "First draft",
            firstVersionBody.RootElement.GetProperty("recipe").GetProperty("name").GetString());
        Assert.Equal(
            "Test system",
            firstVersionBody.RootElement.GetProperty("profileSnapshot")
                .GetProperty("system").GetProperty("name").GetString());

        using var updateSystemResponse = await ownerClient.PutAsJsonAsync(
            $"/api/v1/system-profiles/{profiles.System}",
            CreateSystemProfile("Updated system"));
        Assert.Equal(HttpStatusCode.OK, updateSystemResponse.StatusCode);

        using var frozenRecipeResponse = await ownerClient.GetAsync($"/api/v1/recipes/{recipeId}");
        using var frozenRecipeBody = await JsonDocument.ParseAsync(
            await frozenRecipeResponse.Content.ReadAsStreamAsync());
        Assert.Equal(
            JsonValueKind.Null,
            frozenRecipeBody.RootElement.GetProperty("draft").ValueKind);
        Assert.Equal(
            1,
            frozenRecipeBody.RootElement.GetProperty("versions")[0]
                .GetProperty("versionNumber").GetInt32());

        using var noDraftFreezeResponse = await ownerClient.PostAsync(
            $"/api/v1/recipes/{recipeId}/freeze",
            content: null);
        Assert.Equal(HttpStatusCode.Conflict, noDraftFreezeResponse.StatusCode);

        using var updateResponse = await ownerClient.PutAsJsonAsync(
            $"/api/v1/recipes/{recipeId}/draft",
            CreateDraft("Second draft", profiles));
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        using var updatedRecipeBody = await JsonDocument.ParseAsync(
            await updateResponse.Content.ReadAsStreamAsync());
        Assert.Equal(
            "Second draft",
            updatedRecipeBody.RootElement.GetProperty("draft").GetProperty("name").GetString());
        Assert.Single(updatedRecipeBody.RootElement.GetProperty("versions").EnumerateArray());

        using var secondFreezeResponse = await ownerClient.PostAsync(
            $"/api/v1/recipes/{recipeId}/freeze",
            content: null);
        Assert.Equal(HttpStatusCode.Created, secondFreezeResponse.StatusCode);
        using var secondVersionBody = await JsonDocument.ParseAsync(
            await secondFreezeResponse.Content.ReadAsStreamAsync());
        Assert.Equal(2, secondVersionBody.RootElement.GetProperty("versionNumber").GetInt32());
        Assert.Equal(
            "Second draft",
            secondVersionBody.RootElement.GetProperty("recipe").GetProperty("name").GetString());

        using var firstVersionResponse = await ownerClient.GetAsync(
            $"/api/v1/recipes/{recipeId}/versions/1");
        Assert.Equal(HttpStatusCode.OK, firstVersionResponse.StatusCode);
        using var firstVersionReadBody = await JsonDocument.ParseAsync(
            await firstVersionResponse.Content.ReadAsStreamAsync());
        Assert.Equal(
            "First draft",
            firstVersionReadBody.RootElement.GetProperty("recipe").GetProperty("name").GetString());
        Assert.Equal(
            "Test system",
            firstVersionReadBody.RootElement.GetProperty("profileSnapshot")
                .GetProperty("system").GetProperty("name").GetString());

        using var otherUserClient = await CreateAuthenticatedClientAsync();
        using var otherUserResponse = await otherUserClient.GetAsync($"/api/v1/recipes/{recipeId}");
        Assert.Equal(HttpStatusCode.NotFound, otherUserResponse.StatusCode);
        using var foreignProfileResponse = await otherUserClient.PostAsJsonAsync(
            "/api/v1/recipes",
            CreateDraft("Foreign profile", profiles));
        Assert.Equal(HttpStatusCode.BadRequest, foreignProfileResponse.StatusCode);
    }

    [Fact]
    public async Task BrewSessionsStorePhAndPostProcessMeasurements()
    {
        using var client = await CreateAuthenticatedClientAsync();
        var profiles = await CreateProfilesAsync(client);
        using var createRecipeResponse = await client.PostAsJsonAsync(
            "/api/v1/recipes",
            CreateDraft("Brew log recipe", profiles));
        Assert.Equal(HttpStatusCode.Created, createRecipeResponse.StatusCode);
        using var recipeBody = await JsonDocument.ParseAsync(
            await createRecipeResponse.Content.ReadAsStreamAsync());
        var recipeId = recipeBody.RootElement.GetProperty("id").GetGuid();

        using var freezeResponse = await client.PostAsync(
            $"/api/v1/recipes/{recipeId}/freeze",
            content: null);
        Assert.Equal(HttpStatusCode.Created, freezeResponse.StatusCode);

        using var createSessionResponse = await client.PostAsJsonAsync(
            "/api/v1/brew-sessions",
            new
            {
                recipeId,
                recipeVersionNumber = 1,
                brewedAt = DateTimeOffset.UtcNow,
                initialAcidAddedMl = 10m,
                brewdayComment = "Extended boil by five minutes",
                phMeasurements = new[]
                {
                    new
                    {
                        ph = 5.30m,
                        phase = "mash",
                        minutesIntoPhase = 30m,
                        acidAddedMl = (decimal?)20m
                    },
                    new
                    {
                        ph = 5.18m,
                        phase = "boil",
                        minutesIntoPhase = 0m,
                        acidAddedMl = (decimal?)5m
                    },
                    new
                    {
                        ph = 5.10m,
                        phase = "mash",
                        minutesIntoPhase = 0m,
                        acidAddedMl = (decimal?)null
                    }
                },
                postMash = new { volumeL = 18m, ogPlato = 14.2m },
                postBoil = new { volumeL = 12m, ogPlato = 20.1m }
            });
        Assert.Equal(HttpStatusCode.Created, createSessionResponse.StatusCode);
        using var sessionBody = await JsonDocument.ParseAsync(
            await createSessionResponse.Content.ReadAsStreamAsync());
        Assert.Equal(10m, sessionBody.RootElement.GetProperty("initialAcidAddedMl").GetDecimal());
        Assert.Equal(35m, sessionBody.RootElement.GetProperty("totalAcidAddedMl").GetDecimal());
        Assert.Equal(
            30m,
            sessionBody.RootElement.GetProperty("phMeasurements")[0]
                .GetProperty("minutesIntoPhase").GetDecimal());
        Assert.Equal(
            "boil",
            sessionBody.RootElement.GetProperty("phMeasurements")[1]
                .GetProperty("phase").GetString());
        Assert.Equal(
            0m,
            sessionBody.RootElement.GetProperty("phMeasurements")[1]
                .GetProperty("minutesIntoPhase").GetDecimal());
        Assert.Equal(
            JsonValueKind.Null,
            sessionBody.RootElement.GetProperty("phMeasurements")[2]
                .GetProperty("acidAddedMl").ValueKind);
        Assert.Equal(
            "Extended boil by five minutes",
            sessionBody.RootElement.GetProperty("brewdayComment").GetString());
        Assert.Equal(
            18m,
            sessionBody.RootElement.GetProperty("postMash").GetProperty("volumeL").GetDecimal());
        Assert.Equal(
            20.1m,
            sessionBody.RootElement.GetProperty("postBoil").GetProperty("ogPlato").GetDecimal());

        var sessionId = sessionBody.RootElement.GetProperty("id").GetGuid();
        using var updateSessionResponse = await client.PutAsJsonAsync(
            $"/api/v1/brew-sessions/{sessionId}",
            new
            {
                brewedAt = DateTimeOffset.UtcNow,
                initialAcidAddedMl = 12m,
                brewdayComment = "Reduced boil-time adjustment",
                phMeasurements = new[]
                {
                    new
                    {
                        ph = 5.25m,
                        phase = "mash",
                        minutesIntoPhase = 0m,
                        acidAddedMl = (decimal?)null
                    }
                },
                postMash = (object?)null,
                postBoil = (object?)null
            });
        Assert.True(
            updateSessionResponse.StatusCode == HttpStatusCode.OK,
            await updateSessionResponse.Content.ReadAsStringAsync());
        using var updatedSessionBody = await JsonDocument.ParseAsync(
            await updateSessionResponse.Content.ReadAsStreamAsync());
        Assert.Equal(
            12m,
            updatedSessionBody.RootElement.GetProperty("totalAcidAddedMl").GetDecimal());
        Assert.Equal(
            "Reduced boil-time adjustment",
            updatedSessionBody.RootElement.GetProperty("brewdayComment").GetString());

        using var getSessionResponse = await client.GetAsync(
            $"/api/v1/brew-sessions/{sessionId}");
        Assert.Equal(HttpStatusCode.OK, getSessionResponse.StatusCode);

        using var foreignClient = await CreateAuthenticatedClientAsync();
        using var foreignSessionResponse = await foreignClient.GetAsync(
            $"/api/v1/brew-sessions/{sessionId}");
        Assert.Equal(HttpStatusCode.NotFound, foreignSessionResponse.StatusCode);
    }

    [Fact]
    public async Task TastingNotesBelongToOneBrewSessionAndCanBeUpdated()
    {
        using var client = await CreateAuthenticatedClientAsync();
        var profiles = await CreateProfilesAsync(client);
        using var recipeResponse = await client.PostAsJsonAsync(
            "/api/v1/recipes",
            CreateDraft("Tasting recipe", profiles));
        Assert.Equal(HttpStatusCode.Created, recipeResponse.StatusCode);
        using var recipeBody = await JsonDocument.ParseAsync(
            await recipeResponse.Content.ReadAsStreamAsync());
        var recipeId = recipeBody.RootElement.GetProperty("id").GetGuid();

        using var freezeResponse = await client.PostAsync(
            $"/api/v1/recipes/{recipeId}/freeze",
            content: null);
        Assert.Equal(HttpStatusCode.Created, freezeResponse.StatusCode);

        using var sessionResponse = await client.PostAsJsonAsync(
            "/api/v1/brew-sessions",
            new
            {
                recipeId,
                recipeVersionNumber = 1,
                brewedAt = DateTimeOffset.UtcNow,
                initialAcidAddedMl = 0m,
                phMeasurements = Array.Empty<object>(),
                postMash = (object?)null,
                postBoil = (object?)null
            });
        Assert.Equal(HttpStatusCode.Created, sessionResponse.StatusCode);
        using var sessionBody = await JsonDocument.ParseAsync(
            await sessionResponse.Content.ReadAsStreamAsync());
        var sessionId = sessionBody.RootElement.GetProperty("id").GetGuid();

        var tastingUri = $"/api/v1/brew-sessions/{sessionId}/tasting-note";
        using var createTastingResponse = await client.PostAsJsonAsync(
            tastingUri,
            new
            {
                finalGravityPlato = 3.4m,
                ph = 4.2m,
                aroma = "Citrus",
                flavour = "Balanced",
                colourAndAppearance = "Clear amber",
                nextRecipeChanges = "Use a little more late hop"
            });
        Assert.Equal(HttpStatusCode.Created, createTastingResponse.StatusCode);

        using var duplicateTastingResponse = await client.PostAsJsonAsync(
            tastingUri,
            new { aroma = "Duplicate" });
        Assert.Equal(HttpStatusCode.Conflict, duplicateTastingResponse.StatusCode);

        using var updateTastingResponse = await client.PutAsJsonAsync(
            tastingUri,
            new
            {
                finalGravityPlato = 3.2m,
                ph = 4.1m,
                aroma = "More citrus",
                flavour = "Dry finish",
                colourAndAppearance = "Clear golden",
                nextRecipeChanges = "Reduce mash temperature"
            });
        Assert.Equal(HttpStatusCode.OK, updateTastingResponse.StatusCode);
        using var updateBody = await JsonDocument.ParseAsync(
            await updateTastingResponse.Content.ReadAsStreamAsync());
        Assert.Equal(3.2m, updateBody.RootElement.GetProperty("finalGravityPlato").GetDecimal());
        Assert.Equal("Dry finish", updateBody.RootElement.GetProperty("flavour").GetString());

        using var otherClient = await CreateAuthenticatedClientAsync();
        using var foreignResponse = await otherClient.GetAsync(tastingUri);
        Assert.Equal(HttpStatusCode.NotFound, foreignResponse.StatusCode);
    }

    [Fact]
    public async Task InvalidMaltPercentagesCannotBeSaved()
    {
        using var client = await CreateAuthenticatedClientAsync();
        var profiles = await CreateProfilesAsync(client);
        var invalidDraft = CreateDraft("Invalid malt shares", profiles);
        invalidDraft["mashFermentables"]![0]!["percentage"] = 90;

        using var response = await client.PostAsJsonAsync("/api/v1/recipes", invalidDraft);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task MashProfilesAreOwnedAndFrozenWithRecipeVersions()
    {
        using var ownerClient = await CreateAuthenticatedClientAsync();
        using var createMashResponse = await ownerClient.PostAsJsonAsync(
            "/api/v1/mash-profiles",
            new
            {
                name = "Single infusion",
                steps = new[]
                {
                    new { temperatureC = 67m, durationMin = 60m },
                    new { temperatureC = 78m, durationMin = 10m }
                }
            });
        Assert.Equal(HttpStatusCode.Created, createMashResponse.StatusCode);
        using var mashBody = await JsonDocument.ParseAsync(
            await createMashResponse.Content.ReadAsStreamAsync());
        var mashId = mashBody.RootElement.GetProperty("id").GetGuid();

        using var emptyStepsResponse = await ownerClient.PostAsJsonAsync(
            "/api/v1/mash-profiles",
            new { name = "Empty", steps = Array.Empty<object>() });
        Assert.Equal(HttpStatusCode.BadRequest, emptyStepsResponse.StatusCode);

        var profiles = await CreateProfilesAsync(ownerClient);
        var draft = CreateDraft("Mash recipe", profiles);
        draft["mashProfileId"] = mashId;
        using var createRecipeResponse = await ownerClient.PostAsJsonAsync(
            "/api/v1/recipes",
            draft);
        Assert.Equal(HttpStatusCode.Created, createRecipeResponse.StatusCode);
        using var recipeBody = await JsonDocument.ParseAsync(
            await createRecipeResponse.Content.ReadAsStreamAsync());
        var recipeId = recipeBody.RootElement.GetProperty("id").GetGuid();

        using var freezeResponse = await ownerClient.PostAsync(
            $"/api/v1/recipes/{recipeId}/freeze",
            content: null);
        Assert.Equal(HttpStatusCode.Created, freezeResponse.StatusCode);
        using var freezeBody = await JsonDocument.ParseAsync(
            await freezeResponse.Content.ReadAsStreamAsync());
        var mashSnapshot = freezeBody.RootElement.GetProperty("profileSnapshot")
            .GetProperty("mash");
        Assert.Equal("Single infusion", mashSnapshot.GetProperty("name").GetString());
        Assert.Equal(67m, mashSnapshot.GetProperty("steps")[0].GetProperty("temperatureC").GetDecimal());
        Assert.Equal(60m, mashSnapshot.GetProperty("steps")[0].GetProperty("durationMin").GetDecimal());

        using var otherClient = await CreateAuthenticatedClientAsync();
        using var foreignMashResponse = await otherClient.GetAsync(
            $"/api/v1/mash-profiles/{mashId}");
        Assert.Equal(HttpStatusCode.NotFound, foreignMashResponse.StatusCode);
    }

    [Fact]
    public async Task RecipesCannotReferenceIngredientsOutsideTheSharedCatalog()
    {
        using var client = await CreateAuthenticatedClientAsync();
        var profiles = await CreateProfilesAsync(client);
        var draft = CreateDraft("Unknown ingredient", profiles);
        draft["mashFermentables"]![0]!["name"] = "Not in catalog";

        using var response = await client.PostAsJsonAsync("/api/v1/recipes", draft);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CatalogSeedsPythonIngredientsAndAddedItemsAreShared()
    {
        using var initialFermentablesResponse = await _anonymousClient.GetAsync(
            "/api/v1/ingredients/fermentables");
        using var initialHopsResponse = await _anonymousClient.GetAsync("/api/v1/ingredients/hops");
        Assert.Equal(HttpStatusCode.OK, initialFermentablesResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, initialHopsResponse.StatusCode);

        using var initialFermentables = await JsonDocument.ParseAsync(
            await initialFermentablesResponse.Content.ReadAsStreamAsync());
        using var initialHops = await JsonDocument.ParseAsync(
            await initialHopsResponse.Content.ReadAsStreamAsync());
        Assert.Equal(17, initialFermentables.RootElement.GetArrayLength());
        Assert.Equal(9, initialHops.RootElement.GetArrayLength());
        Assert.Contains(
            initialFermentables.RootElement.EnumerateArray(),
            item => item.GetProperty("name").GetString() == "Socker"
                && item.GetProperty("extractPercent").GetDecimal() == 1m);
        Assert.Contains(
            initialHops.RootElement.EnumerateArray(),
            item => item.GetProperty("name").GetString() == "Saaz"
                && item.GetProperty("alphaAcidFraction").GetDecimal() == 0.035m);

        using var unauthorizedAddResponse = await _anonymousClient.PostAsJsonAsync(
            "/api/v1/ingredients/fermentables",
            new { name = "Unauthorized malt", extractPercent = 0.8m, colorEbc = 5m });
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorizedAddResponse.StatusCode);

        using var ownerClient = await CreateAuthenticatedClientAsync();
        using var fermentableResponse = await ownerClient.PostAsJsonAsync(
            "/api/v1/ingredients/fermentables",
            new { name = "Test sugar", extractPercent = 0.95m, colorEbc = 2m });
        using var hopResponse = await ownerClient.PostAsJsonAsync(
            "/api/v1/ingredients/hops",
            new { name = "Test hop", alphaAcidFraction = 0.08m, comment = "test note" });
        Assert.Equal(HttpStatusCode.Created, fermentableResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Created, hopResponse.StatusCode);
        Assert.NotNull(fermentableResponse.Headers.Location);
        Assert.NotNull(hopResponse.Headers.Location);

        using var fermentableByIdResponse = await ownerClient.GetAsync(fermentableResponse.Headers.Location);
        using var hopByIdResponse = await ownerClient.GetAsync(hopResponse.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, fermentableByIdResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, hopByIdResponse.StatusCode);

        using var duplicateResponse = await ownerClient.PostAsJsonAsync(
            "/api/v1/ingredients/hops",
            new { name = "test HOP", alphaAcidFraction = 0.08m });
        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);

        using var sharedHopsResponse = await _anonymousClient.GetAsync("/api/v1/ingredients/hops");
        using var sharedFermentablesResponse = await _anonymousClient.GetAsync(
            "/api/v1/ingredients/fermentables");
        using var sharedHops = await JsonDocument.ParseAsync(
            await sharedHopsResponse.Content.ReadAsStreamAsync());
        using var sharedFermentables = await JsonDocument.ParseAsync(
            await sharedFermentablesResponse.Content.ReadAsStreamAsync());
        Assert.Contains(
            sharedHops.RootElement.EnumerateArray(),
            item => item.GetProperty("name").GetString() == "Test hop"
                && item.GetProperty("comment").GetString() == "test note");
        Assert.Contains(
            sharedFermentables.RootElement.EnumerateArray(),
            item => item.GetProperty("name").GetString() == "Test sugar"
                && item.GetProperty("extractPercent").GetDecimal() == 0.95m);
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync()
    {
        var email = $"brewer-{Guid.NewGuid():N}@example.test";
        const string password = "Brewing!12345";
        using var registrationResponse = await _anonymousClient.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { name = "Test brewer", email, password });
        Assert.Equal(HttpStatusCode.OK, registrationResponse.StatusCode);

        using var loginResponse = await _anonymousClient.PostAsJsonAsync(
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
        return client;
    }

    private static JsonObject CreateDraft(string name, ProfileIds profiles) =>
        new()
        {
            ["name"] = name,
            ["batchSizeL"] = 10,
            ["boilTimeMin"] = 60,
            ["targetOgPlato"] = 12,
            ["targetIbu"] = 0,
            ["systemProfileId"] = profiles.System,
            ["sourceWaterProfileId"] = profiles.SourceWater,
            ["targetWaterProfileId"] = profiles.TargetWater,
            ["mashProfileId"] = profiles.Mash,
            ["mashFermentables"] = new JsonArray(
                new JsonObject { ["name"] = "Pale Ale Malt", ["percentage"] = 100 }),
            ["boilHops"] = new JsonArray(),
            ["dryHops"] = new JsonArray(),
            ["saltSelections"] = new JsonArray()
        };

    private static async Task<ProfileIds> CreateProfilesAsync(HttpClient client)
    {
        using var systemResponse = await client.PostAsJsonAsync(
            "/api/v1/system-profiles",
            CreateSystemProfile("Test system"));
        Assert.Equal(HttpStatusCode.Created, systemResponse.StatusCode);
        using var systemBody = await JsonDocument.ParseAsync(
            await systemResponse.Content.ReadAsStreamAsync());
        var systemId = systemBody.RootElement.GetProperty("id").GetGuid();

        using var sourceWaterResponse = await client.PostAsJsonAsync(
            "/api/v1/water-profiles",
            CreateWaterProfile("Source water", 6.8m, 9.4m));
        Assert.Equal(HttpStatusCode.Created, sourceWaterResponse.StatusCode);
        using var sourceWaterBody = await JsonDocument.ParseAsync(
            await sourceWaterResponse.Content.ReadAsStreamAsync());
        var sourceWaterId = sourceWaterBody.RootElement.GetProperty("id").GetGuid();

        using var targetWaterResponse = await client.PostAsJsonAsync(
            "/api/v1/water-profiles",
            CreateWaterProfile("Target water", 60m, 50m));
        Assert.Equal(HttpStatusCode.Created, targetWaterResponse.StatusCode);
        using var targetWaterBody = await JsonDocument.ParseAsync(
            await targetWaterResponse.Content.ReadAsStreamAsync());
        var targetWaterId = targetWaterBody.RootElement.GetProperty("id").GetGuid();

        using var mashResponse = await client.PostAsJsonAsync(
            "/api/v1/mash-profiles",
            new
            {
                name = "Test mash",
                steps = new[] { new { temperatureC = 67m, durationMin = 60m } }
            });
        Assert.Equal(HttpStatusCode.Created, mashResponse.StatusCode);
        using var mashBody = await JsonDocument.ParseAsync(
            await mashResponse.Content.ReadAsStreamAsync());
        var mashId = mashBody.RootElement.GetProperty("id").GetGuid();

        return new ProfileIds(systemId, sourceWaterId, targetWaterId, mashId);
    }

    private static object CreateSystemProfile(string name) => new
    {
        name,
        minMashVolumeL = 10m,
        maxGrainPerMashKg = 2.6m,
        boilOffLitersPerHour = 3m,
        trubLossLiters = 1.2m,
        mashEfficiency = 0.72m,
        boilerDiameterMm = 348m,
        systemWeightKg = 15m
    };

    private static object CreateWaterProfile(string name, decimal chloride, decimal sulfate) => new
    {
        name,
        ions = new[]
        {
            new { ionName = "Chloride", amountMgPerL = chloride },
            new { ionName = "Sulfate", amountMgPerL = sulfate }
        }
    };

    private sealed record ProfileIds(Guid System, Guid SourceWater, Guid TargetWater, Guid Mash);
}
