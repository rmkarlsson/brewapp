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
        using var createResponse = await ownerClient.PostAsJsonAsync(
            "/api/v1/recipes",
            CreateDraft("First draft"));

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
            CreateDraft("Second draft"));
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

        using var otherUserClient = await CreateAuthenticatedClientAsync();
        using var otherUserResponse = await otherUserClient.GetAsync($"/api/v1/recipes/{recipeId}");
        Assert.Equal(HttpStatusCode.NotFound, otherUserResponse.StatusCode);
    }

    [Fact]
    public async Task InvalidMaltPercentagesCannotBeSaved()
    {
        using var client = await CreateAuthenticatedClientAsync();
        var invalidDraft = CreateDraft("Invalid malt shares");
        invalidDraft["mashFermentables"]![0]!["percentage"] = 90;

        using var response = await client.PostAsJsonAsync("/api/v1/recipes", invalidDraft);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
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

    private static JsonObject CreateDraft(string name) =>
        new()
        {
            ["name"] = name,
            ["batchSizeL"] = 10,
            ["boilTimeMin"] = 60,
            ["targetOgPlato"] = 12,
            ["targetIbu"] = 0,
            ["mashFermentables"] = new JsonArray(
                new JsonObject { ["name"] = "Pale malt", ["percentage"] = 100 }),
            ["boilHops"] = new JsonArray(),
            ["dryHops"] = new JsonArray(),
            ["saltSelections"] = new JsonArray()
        };
}
