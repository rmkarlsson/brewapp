using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace BrewApp.Bff.Tests;

public sealed class BffAuthenticationTests(BffFactory factory) : IClassFixture<BffFactory>
{
    [Fact]
    public async Task Login_keeps_api_tokens_server_side_and_forwards_them_to_the_api()
    {
        factory.ApiHandler.Reset();
        using var client = factory.CreateClient();
        using var antiforgeryResponse = await client.GetAsync("/bff/antiforgery");
        antiforgeryResponse.EnsureSuccessStatusCode();

        var antiforgeryBody = await antiforgeryResponse.Content.ReadFromJsonAsync<JsonElement>();
        var requestToken = antiforgeryBody.GetProperty("requestToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(requestToken));
        var antiforgeryCookies = GetCookiePairs(antiforgeryResponse);

        using var loginRequest = new HttpRequestMessage(HttpMethod.Post, "/bff/auth/login")
        {
            Content = JsonContent.Create(new { email = "brewer@example.test", password = "password" })
        };
        loginRequest.Headers.Add("Cookie", antiforgeryCookies);
        loginRequest.Headers.Add("X-XSRF-TOKEN", requestToken);
        using var loginResponse = await client.SendAsync(loginRequest);

        Assert.Equal(HttpStatusCode.NoContent, loginResponse.StatusCode);
        var authCookie = Assert.Single(
            loginResponse.Headers.GetValues("Set-Cookie"),
            value => value.StartsWith("BrewApp.Auth=", StringComparison.Ordinal));
        Assert.DoesNotContain("test-access-token", authCookie, StringComparison.Ordinal);
        Assert.DoesNotContain("test-refresh-token", authCookie, StringComparison.Ordinal);

        using var recipesRequest = new HttpRequestMessage(HttpMethod.Get, "/bff/recipes");
        recipesRequest.Headers.Add(
            "Cookie",
            $"{antiforgeryCookies}; {authCookie.Split(';', 2)[0]}");
        factory.ApiHandler.RejectNextRecipeRequest = true;
        using var recipesResponse = await client.SendAsync(recipesRequest);

        Assert.Equal(HttpStatusCode.OK, recipesResponse.StatusCode);
        Assert.Equal(
            new[] { "Bearer test-access-token", "Bearer refreshed-access-token" },
            factory.ApiHandler.Authorizations);
        Assert.Equal("Bearer refreshed-access-token", factory.ApiHandler.LastAuthorization);
        Assert.Equal("test-refresh-token", factory.ApiHandler.LastRefreshToken);
        Assert.Equal(1, factory.ApiHandler.RefreshRequests);
    }

    [Fact]
    public async Task Mutating_auth_request_without_antiforgery_token_is_rejected()
    {
        factory.ApiHandler.Reset();
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            "/bff/auth/login",
            new { email = "brewer@example.test", password = "password" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, factory.ApiHandler.LoginRequests);
    }

    [Fact]
    public async Task Protected_api_route_requires_the_bff_cookie()
    {
        factory.ApiHandler.Reset();
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/bff/recipes");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(factory.ApiHandler.LastAuthorization);
    }

    private static string GetCookiePairs(HttpResponseMessage response) =>
        string.Join(
            "; ",
            response.Headers.GetValues("Set-Cookie")
                .Select(value => value.Split(';', 2)[0]));
}

public sealed class BffFactory : WebApplicationFactory<Program>
{
    public FakeBrewApiHandler ApiHandler { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureTestServices(services =>
        {
            services.AddHttpClient("BrewApi")
                .ConfigurePrimaryHttpMessageHandler(() => ApiHandler);
        });
    }
}

public sealed class FakeBrewApiHandler : HttpMessageHandler
{
    public string? LastAuthorization { get; private set; }
    public int LoginRequests { get; private set; }
    public int RefreshRequests { get; private set; }
    public string? LastRefreshToken { get; private set; }
    public bool RejectNextRecipeRequest { get; set; }
    public List<string> Authorizations { get; } = [];

    public void Reset()
    {
        LastAuthorization = null;
        LoginRequests = 0;
        RefreshRequests = 0;
        LastRefreshToken = null;
        RejectNextRecipeRequest = false;
        Authorizations.Clear();
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var path = request.RequestUri?.AbsolutePath;
        if (path == "/api/v1/identity/login")
        {
            LoginRequests++;
            return JsonResponse(
                HttpStatusCode.OK,
                new
                {
                    tokenType = "Bearer",
                    accessToken = "test-access-token",
                    expiresIn = 3600,
                    refreshToken = "test-refresh-token"
                });
        }

        if (path == "/api/v1/recipes")
        {
            LastAuthorization = request.Headers.Authorization?.ToString();
            Authorizations.Add(LastAuthorization ?? string.Empty);
            if (RejectNextRecipeRequest)
            {
                RejectNextRecipeRequest = false;
                return new HttpResponseMessage(HttpStatusCode.Unauthorized);
            }
            return JsonResponse(HttpStatusCode.OK, Array.Empty<object>());
        }

        if (path == "/api/v1/identity/refresh")
        {
            RefreshRequests++;
            var body = await request.Content!.ReadFromJsonAsync<JsonElement>(cancellationToken);
            LastRefreshToken = body.GetProperty("refreshToken").GetString();
            return JsonResponse(
                HttpStatusCode.OK,
                new
                {
                    tokenType = "Bearer",
                    accessToken = "refreshed-access-token",
                    expiresIn = 3600,
                    refreshToken = "refreshed-refresh-token"
                });
        }

        return new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    private static HttpResponseMessage JsonResponse(HttpStatusCode status, object body) =>
        new(status)
        {
            Content = JsonContent.Create(body)
        };
}
