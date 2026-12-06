using BrewApp.Api.Contracts;

namespace BrewApp.Api.Services;

internal interface IIngredientCatalogService
{
    Task<IReadOnlyList<FermentableResponse>> GetFermentablesAsync(CancellationToken cancellationToken);

    Task<FermentableResponse?> GetFermentableAsync(Guid id, CancellationToken cancellationToken);

    Task<FermentableResponse> AddFermentableAsync(
        CreateFermentableRequest request,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<HopResponse>> GetHopsAsync(CancellationToken cancellationToken);

    Task<HopResponse?> GetHopAsync(Guid id, CancellationToken cancellationToken);

    Task<HopResponse> AddHopAsync(CreateHopRequest request, CancellationToken cancellationToken);
}
