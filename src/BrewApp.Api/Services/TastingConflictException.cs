namespace BrewApp.Api.Services;

internal sealed class TastingConflictException(
    string message,
    Exception? innerException = null) : Exception(message, innerException);
