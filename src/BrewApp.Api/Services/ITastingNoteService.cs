using BrewApp.Api.Contracts;

namespace BrewApp.Api.Services;

internal interface ITastingNoteService
{
    Task<TastingNoteResponse?> GetAsync(
        Guid brewSessionId,
        string ownerId,
        CancellationToken cancellationToken);

    Task<TastingNoteResponse> CreateAsync(
        Guid brewSessionId,
        CreateTastingNoteRequest request,
        string ownerId,
        CancellationToken cancellationToken);

    Task<TastingNoteResponse?> UpdateAsync(
        Guid brewSessionId,
        CreateTastingNoteRequest request,
        string ownerId,
        CancellationToken cancellationToken);
}
