using System.Text.Json;
using BrewApp.Api.Contracts;
using BrewApp.Api.Data.Entities;
using BrewApp.Core.Profiles;

namespace BrewApp.Api.Services;

internal static class BrewingProfileMappings
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    internal static SystemProfileResponse ToResponse(SystemProfileEntity profile) =>
        new(
            profile.Id,
            profile.Name,
            profile.MinMashVolumeL,
            profile.MaxGrainPerMashKg,
            profile.BoilOffLitersPerHour,
            profile.TrubLossLiters,
            profile.MashEfficiency,
            profile.BoilerDiameterMm,
            profile.SystemWeightKg,
            profile.CreatedAt,
            profile.UpdatedAt);

    internal static WaterProfileResponse ToResponse(WaterProfileEntity profile) =>
        new(
            profile.Id,
            profile.Name,
            DeserializeIons(profile.IonsJson)
                .Select(ion => new WaterIonLevelResponse(ion.IonName, ion.AmountMgPerL))
                .ToArray(),
            profile.CreatedAt,
            profile.UpdatedAt);

    internal static SystemProfileSnapshotResponse ToSnapshot(SystemProfileEntity profile) =>
        new(
            profile.Id,
            profile.Name,
            profile.MinMashVolumeL,
            profile.MaxGrainPerMashKg,
            profile.BoilOffLitersPerHour,
            profile.TrubLossLiters,
            profile.MashEfficiency,
            profile.BoilerDiameterMm,
            profile.SystemWeightKg);

    internal static WaterProfileSnapshotResponse ToSnapshot(WaterProfileEntity profile) =>
        new(
            profile.Id,
            profile.Name,
            DeserializeIons(profile.IonsJson)
                .Select(ion => new WaterIonLevelResponse(ion.IonName, ion.AmountMgPerL))
                .ToArray());

    internal static WaterProfile ToCore(WaterProfileEntity profile) =>
        new(
            profile.Name,
            DeserializeIons(profile.IonsJson)
                .Select(ion => new WaterIonLevel(ion.IonName, ion.AmountMgPerL))
                .ToArray());

    internal static IReadOnlyList<WaterIonLevelRequest> DeserializeIons(string json) =>
        JsonSerializer.Deserialize<List<WaterIonLevelRequest>>(json, JsonOptions)
        ?? throw new InvalidDataException("A stored water profile could not be deserialized.");

    internal static string SerializeIons(IReadOnlyCollection<WaterIonLevelRequest> ions) =>
        JsonSerializer.Serialize(ions, JsonOptions);
}
