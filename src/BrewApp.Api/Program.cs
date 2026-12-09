using BrewApp.Api.Endpoints;
using BrewApp.Api.Data;
using BrewApp.Api.Middleware;
using BrewApp.Api.Services;
using BrewApp.Core.Calculations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is required.");

builder.Services.AddDbContext<BrewAppDbContext>(options =>
    options.UseNpgsql(connectionString));
builder.Services.AddIdentityApiEndpoints<ApplicationUser>()
    .AddEntityFrameworkStores<BrewAppDbContext>();
builder.Services.AddScoped<IUserValidator<ApplicationUser>, DisplayNameUserValidator>();
builder.Services.AddAuthorization();

builder.Services.AddOpenApi();
builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

builder.Services.AddSingleton<IRecipeVolumeCalculator, RecipeVolumeCalculator>();
builder.Services.AddSingleton<IMaltBillCalculator, MaltBillCalculator>();
builder.Services.AddSingleton<IBitteringHopCalculator, BitteringHopCalculator>();
builder.Services.AddSingleton<IDryHopCalculator, DryHopCalculator>();
builder.Services.AddSingleton<IWaterVolumeCalculator, WaterVolumeCalculator>();
builder.Services.AddSingleton<IWaterSaltCalculator, WaterSaltCalculator>();
builder.Services.AddSingleton<IRecipeCalculator, RecipeCalculator>();
builder.Services.AddScoped<IRecipeCalculationService, RecipeCalculationService>();
builder.Services.AddScoped<IRecipeService, RecipeService>();
builder.Services.AddScoped<IIngredientCatalogService, IngredientCatalogService>();
builder.Services.AddScoped<IBrewingProfileService, BrewingProfileService>();
builder.Services.AddScoped<IBrewSessionService, BrewSessionService>();
builder.Services.AddScoped<ITastingNoteService, TastingNoteService>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"))
{
    app.MapOpenApi();
}

app.MapGroup("/api/v1/identity").MapIdentityApi<ApplicationUser>();
app.MapRegistrationEndpoint();
app.MapRecipeEndpoints();
app.MapRecipeCalculationEndpoints();
app.MapIngredientCatalogEndpoints();
app.MapBrewingProfileEndpoints();
app.MapBrewSessionEndpoints();
app.MapTastingNoteEndpoints();

if (!app.Environment.IsEnvironment("Testing"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<BrewAppDbContext>();
    await dbContext.Database.MigrateAsync();
}

app.Run();

/// <summary>The ASP.NET Core API entry point.</summary>
public partial class Program;
