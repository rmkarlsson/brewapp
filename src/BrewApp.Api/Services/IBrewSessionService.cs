using BrewApp.Api.Contracts;

namespace BrewApp.Api.Services;

internal interface IBrewSessionService
{
    Task<IReadOnlyList<BrewSessionResponse>> GetAllAsync(
        string ownerId,
        CancellationToken cancellationToken);

    Task<BrewSessionResponse?> GetAsync(
        Guid id,
        string ownerId,
        CancellationToken cancellationToken);

    Task<BrewSessionResponse> CreateAsync(
        CreateBrewSessionRequest request,
        string ownerId,
        CancellationToken cancellationToken);

    Task<BrewSessionResponse?> UpdateAsync(
        Guid id,
        UpdateBrewSessionRequest request,
        string ownerId,
        CancellationToken cancellationToken);
}
