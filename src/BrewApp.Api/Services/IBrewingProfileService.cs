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

    Task<IReadOnlyList<MashProfileResponse>> GetMashProfilesAsync(
        string ownerId,
        CancellationToken cancellationToken);

    Task<MashProfileResponse?> GetMashProfileAsync(
        Guid id,
        string ownerId,
        CancellationToken cancellationToken);

    Task<MashProfileResponse> CreateMashProfileAsync(
        CreateMashProfileRequest request,
        string ownerId,
        CancellationToken cancellationToken);

    Task<MashProfileResponse?> UpdateMashProfileAsync(
        Guid id,
        UpdateMashProfileRequest request,
        string ownerId,
        CancellationToken cancellationToken);
}
