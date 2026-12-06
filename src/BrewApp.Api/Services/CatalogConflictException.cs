namespace BrewApp.Api.Services;

internal sealed class CatalogConflictException(string message, Exception? innerException = null)
    : Exception(message, innerException);
