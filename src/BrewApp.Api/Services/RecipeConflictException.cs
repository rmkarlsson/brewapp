namespace BrewApp.Api.Services;

internal sealed class RecipeConflictException(string message, Exception? innerException = null)
    : Exception(message, innerException);
