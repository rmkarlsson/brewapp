using BrewApp.Api.Contracts;

namespace BrewApp.Api.Services;

internal interface IBrewingProfileService
{
    Task<IReadOnlyList<SystemProfileResponse>> GetSystemProfilesAsync(
        string ownerId,
        CancellationToken cancellationToken);

    Task<SystemProfileResponse?> GetSystemProfileAsync(
        Guid id,
        string ownerId,
        CancellationToken cancellationToken);

    Task<SystemProfileResponse> CreateSystemProfileAsync(
        CreateSystemProfileRequest request,
        string ownerId,
        CancellationToken cancellationToken);

    Task<SystemProfileResponse?> UpdateSystemProfileAsync(
        Guid id,
        UpdateSystemProfileRequest request,
        string ownerId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<WaterProfileResponse>> GetWaterProfilesAsync(
        string ownerId,
        CancellationToken cancellationToken);

    Task<WaterProfileResponse?> GetWaterProfileAsync(
        Guid id,
        string ownerId,
        CancellationToken cancellationToken);

    Task<WaterProfileResponse> CreateWaterProfileAsync(
        CreateWaterProfileRequest request,
        string ownerId,
        CancellationToken cancellationToken);

    Task<WaterProfileResponse?> UpdateWaterProfileAsync(
        Guid id,
        UpdateWaterProfileRequest request,
        string ownerId,
        CancellationToken cancellationToken);
}
