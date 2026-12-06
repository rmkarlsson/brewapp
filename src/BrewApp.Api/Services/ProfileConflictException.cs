namespace BrewApp.Api.Services;

internal sealed class ProfileConflictException(string message) : Exception(message);
