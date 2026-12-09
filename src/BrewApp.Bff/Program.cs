using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using BrewApp.Bff.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Antiforgery;

var builder = WebApplication.CreateBuilder(args);

var apiBaseUrl = builder.Configuration["BrewApi:BaseUrl"] ?? "http://localhost:5077/";
if (!Uri.TryCreate(apiBaseUrl, UriKind.Absolute, out var apiUri)
    || apiUri.Scheme is not ("http" or "https")
    || !string.IsNullOrEmpty(apiUri.UserInfo))
{
    throw new InvalidOperationException(
        "BrewApi:BaseUrl must be an HTTP(S) URI without embedded credentials.");
}

if (!builder.Environment.IsDevelopment() && !builder.Environment.IsEnvironment("Testing"))
{
    throw new InvalidOperationException(
        "Configure a secured production IDistributedCache before starting the BFF.");
}

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSingleton<ITicketStore, DistributedTicketStore>();
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = builder.Environment.IsDevelopment()
            ? "BrewApp.Auth"
            : "__Host-BrewApp.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.Path = "/";
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services
    .AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
    .Configure<ITicketStore>((options, ticketStore) => options.SessionStore = ticketStore);
builder.Services.AddAuthorization();
builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = "XSRF-TOKEN";
    options.Cookie.HttpOnly = false;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.HeaderName = "X-XSRF-TOKEN";
});
builder.Services.AddHttpClient("BrewApi", client => client.BaseAddress = apiUri);

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/bff/antiforgery", (HttpContext context, IAntiforgery antiforgery) =>
{
    var tokens = antiforgery.GetAndStoreTokens(context);
    return Results.Ok(new { requestToken = tokens.RequestToken });
});

app.MapGet("/bff/auth/status", (ClaimsPrincipal user) =>
    Results.Ok(new { authenticated = user.Identity?.IsAuthenticated == true }));

app.MapPost(
        "/bff/auth/register",
        async (
            RegistrationRequest request,
            HttpContext context,
            IAntiforgery antiforgery,
            IHttpClientFactory clients,
            CancellationToken cancellationToken) =>
        {
            if (!await HasValidAntiforgeryTokenAsync(context, antiforgery))
            {
                return Results.BadRequest();
            }

            using var response = await clients.CreateClient("BrewApi").PostAsJsonAsync(
                "api/v1/auth/register",
                request,
                cancellationToken);
            return await RelayResponseAsync(response, cancellationToken);
        })
    .AllowAnonymous();

app.MapPost(
        "/bff/auth/login",
        async (
            LoginRequest request,
            HttpContext context,
            IAntiforgery antiforgery,
            IHttpClientFactory clients,
            CancellationToken cancellationToken) =>
        {
            if (!await HasValidAntiforgeryTokenAsync(context, antiforgery))
            {
                return Results.BadRequest();
            }

            var client = clients.CreateClient("BrewApi");
            using var response = await client.PostAsJsonAsync(
                "api/v1/identity/login?useCookies=false",
                request,
                cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return await RelayResponseAsync(response, cancellationToken);
            }

            var tokens = await response.Content.ReadFromJsonAsync<IdentityTokenResponse>(
                cancellationToken);
            if (tokens is null || string.IsNullOrWhiteSpace(tokens.AccessToken))
            {
                return Results.Problem("The identity service returned an invalid token response.");
            }

            var identity = new ClaimsIdentity(
                [new Claim(ClaimTypes.Name, request.Email)],
                CookieAuthenticationDefaults.AuthenticationScheme);
            var properties = CreateAuthenticationProperties(tokens);

            await context.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                properties);
            return Results.NoContent();
        })
    .AllowAnonymous();

app.MapPost(
        "/bff/auth/logout",
        async (HttpContext context, IAntiforgery antiforgery) =>
        {
            if (!await HasValidAntiforgeryTokenAsync(context, antiforgery))
            {
                return Results.BadRequest();
            }

            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.NoContent();
        })
    .RequireAuthorization();

app.MapGet(
        "/bff/recipes",
        (HttpContext context, IHttpClientFactory clients, CancellationToken cancellationToken) =>
            ForwardApiRequestAsync(
                context,
                clients,
                () => new HttpRequestMessage(HttpMethod.Get, "api/v1/recipes"),
                cancellationToken))
    .RequireAuthorization();

app.MapGet(
        "/bff/recipes/{recipeId:guid}/versions/{versionNumber:int}",
        (Guid recipeId, int versionNumber, HttpContext context, IHttpClientFactory clients,
            CancellationToken cancellationToken) =>
            ForwardApiRequestAsync(
                context,
                clients,
                () => new HttpRequestMessage(
                    HttpMethod.Get,
                    $"api/v1/recipes/{recipeId:D}/versions/{versionNumber}"),
                cancellationToken))
    .RequireAuthorization();

app.MapPost(
        "/bff/recipe-calculations",
        async (
            JsonElement request,
            HttpContext context,
            IAntiforgery antiforgery,
            IHttpClientFactory clients,
            CancellationToken cancellationToken) =>
        {
            if (!await HasValidAntiforgeryTokenAsync(context, antiforgery))
            {
                return Results.BadRequest();
            }

            return await ForwardApiRequestAsync(
                context,
                clients,
                () => new HttpRequestMessage(HttpMethod.Post, "api/v1/recipe-calculations")
                {
                    Content = JsonContent.Create(request)
                },
                cancellationToken);
        })
    .RequireAuthorization();

app.MapPost(
        "/bff/brew-sessions",
        async (
            JsonElement request,
            HttpContext context,
            IAntiforgery antiforgery,
            IHttpClientFactory clients,
            CancellationToken cancellationToken) =>
        {
            if (!await HasValidAntiforgeryTokenAsync(context, antiforgery))
            {
                return Results.BadRequest();
            }

            return await ForwardApiRequestAsync(
                context,
                clients,
                () => new HttpRequestMessage(HttpMethod.Post, "api/v1/brew-sessions")
                {
                    Content = JsonContent.Create(request)
                },
                cancellationToken);
        })
    .RequireAuthorization();

app.MapGet(
        "/bff/brew-sessions",
        (HttpContext context, IHttpClientFactory clients, CancellationToken cancellationToken) =>
            ForwardApiRequestAsync(
                context,
                clients,
                () => new HttpRequestMessage(HttpMethod.Get, "api/v1/brew-sessions"),
                cancellationToken))
    .RequireAuthorization();

app.MapGet(
        "/bff/brew-sessions/{brewSessionId:guid}/tasting-note",
        (Guid brewSessionId, HttpContext context, IHttpClientFactory clients,
            CancellationToken cancellationToken) =>
            ForwardApiRequestAsync(
                context,
                clients,
                () => new HttpRequestMessage(
                    HttpMethod.Get,
                    $"api/v1/brew-sessions/{brewSessionId:D}/tasting-note"),
                cancellationToken))
    .RequireAuthorization();

app.MapPost(
        "/bff/brew-sessions/{brewSessionId:guid}/tasting-note",
        async (
            Guid brewSessionId,
            JsonElement request,
            HttpContext context,
            IAntiforgery antiforgery,
            IHttpClientFactory clients,
            CancellationToken cancellationToken) =>
        {
            if (!await HasValidAntiforgeryTokenAsync(context, antiforgery))
            {
                return Results.BadRequest();
            }

            return await ForwardApiRequestAsync(
                context,
                clients,
                () => new HttpRequestMessage(
                    HttpMethod.Post,
                    $"api/v1/brew-sessions/{brewSessionId:D}/tasting-note")
                {
                    Content = JsonContent.Create(request)
                },
                cancellationToken);
        })
    .RequireAuthorization();

app.MapPut(
        "/bff/brew-sessions/{brewSessionId:guid}/tasting-note",
        async (
            Guid brewSessionId,
            JsonElement request,
            HttpContext context,
            IAntiforgery antiforgery,
            IHttpClientFactory clients,
            CancellationToken cancellationToken) =>
        {
            if (!await HasValidAntiforgeryTokenAsync(context, antiforgery))
            {
                return Results.BadRequest();
            }

            return await ForwardApiRequestAsync(
                context,
                clients,
                () => new HttpRequestMessage(
                    HttpMethod.Put,
                    $"api/v1/brew-sessions/{brewSessionId:D}/tasting-note")
                {
                    Content = JsonContent.Create(request)
                },
                cancellationToken);
        })
    .RequireAuthorization();

app.Run();

static async Task<bool> HasValidAntiforgeryTokenAsync(
    HttpContext context,
    IAntiforgery antiforgery)
{
    try
    {
        await antiforgery.ValidateRequestAsync(context);
        return true;
    }
    catch (AntiforgeryValidationException)
    {
        return false;
    }
}

static async Task<IResult> ForwardApiRequestAsync(
    HttpContext context,
    IHttpClientFactory clients,
    Func<HttpRequestMessage> createRequest,
    CancellationToken cancellationToken)
{
    var authentication = await context.AuthenticateAsync(
        CookieAuthenticationDefaults.AuthenticationScheme);
    var accessToken = authentication.Properties?.GetTokenValue("access_token");
    if (!authentication.Succeeded || string.IsNullOrWhiteSpace(accessToken))
    {
        return Results.Unauthorized();
    }

    var client = clients.CreateClient("BrewApi");
    using var request = createRequest();
    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    var response = await client.SendAsync(request, cancellationToken);

    if (response.StatusCode == HttpStatusCode.Unauthorized)
    {
        var refreshToken = authentication.Properties?.GetTokenValue("refresh_token");
        if (string.IsNullOrWhiteSpace(refreshToken) || authentication.Principal is null)
        {
            response.Dispose();
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.Unauthorized();
        }

        response.Dispose();
        using var refreshResponse = await client.PostAsJsonAsync(
            "api/v1/identity/refresh",
            new { refreshToken },
            cancellationToken);
        if (!refreshResponse.IsSuccessStatusCode)
        {
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.Unauthorized();
        }

        var refreshedTokens = await refreshResponse.Content.ReadFromJsonAsync<IdentityTokenResponse>(
            cancellationToken);
        if (refreshedTokens is null || string.IsNullOrWhiteSpace(refreshedTokens.AccessToken))
        {
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.Problem("The identity service returned an invalid token response.");
        }

        var properties = CreateAuthenticationProperties(refreshedTokens);
        await context.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            authentication.Principal,
            properties);

        using var retryRequest = createRequest();
        retryRequest.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", refreshedTokens.AccessToken);
        response = await client.SendAsync(retryRequest, cancellationToken);
    }

    using (response)
    {
        return await RelayResponseAsync(response, cancellationToken);
    }
}

static AuthenticationProperties CreateAuthenticationProperties(IdentityTokenResponse tokens)
{
    var properties = new AuthenticationProperties
    {
        IsPersistent = false,
        ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
    };
    properties.StoreTokens(
    [
        new AuthenticationToken { Name = "access_token", Value = tokens.AccessToken },
        new AuthenticationToken { Name = "refresh_token", Value = tokens.RefreshToken }
    ]);
    return properties;
}

static async Task<IResult> RelayResponseAsync(
    HttpResponseMessage response,
    CancellationToken cancellationToken)
{
    var body = await response.Content.ReadAsStringAsync(cancellationToken);
    if (response.StatusCode == HttpStatusCode.NoContent)
    {
        return Results.NoContent();
    }

    return Results.Content(
        body,
        response.Content.Headers.ContentType?.ToString() ?? "application/json",
        Encoding.UTF8,
        (int)response.StatusCode);
}

public sealed record LoginRequest(string Email, string Password);

public sealed record RegistrationRequest(string Name, string Email, string Password);

internal sealed record IdentityTokenResponse(
    string TokenType,
    string AccessToken,
    int ExpiresIn,
    string RefreshToken);

public partial class Program;
