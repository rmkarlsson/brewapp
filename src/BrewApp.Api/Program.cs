using BrewApp.Api.Endpoints;
using BrewApp.Api.Middleware;
using BrewApp.Api.Services;
using BrewApp.Core.Calculations;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<CalculationExceptionHandler>();

builder.Services.AddSingleton<IRecipeVolumeCalculator, RecipeVolumeCalculator>();
builder.Services.AddSingleton<IMaltBillCalculator, MaltBillCalculator>();
builder.Services.AddSingleton<IBitteringHopCalculator, BitteringHopCalculator>();
builder.Services.AddSingleton<IDryHopCalculator, DryHopCalculator>();
builder.Services.AddSingleton<IWaterVolumeCalculator, WaterVolumeCalculator>();
builder.Services.AddSingleton<IWaterSaltCalculator, WaterSaltCalculator>();
builder.Services.AddSingleton<IRecipeCalculator, RecipeCalculator>();
builder.Services.AddSingleton<IRecipeCalculationService, RecipeCalculationService>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapRecipeCalculationEndpoints();

app.Run();

/// <summary>The ASP.NET Core API entry point.</summary>
public partial class Program;
