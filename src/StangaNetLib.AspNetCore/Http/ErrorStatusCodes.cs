using Microsoft.AspNetCore.Http;
using StangaNetLib.Core.Common;

namespace StangaNetLib.AspNetCore.Http;

/// <summary>Maps <see cref="ErrorType"/> to HTTP status codes.</summary>
public static class ErrorStatusCodes
{
    /// <summary>
    /// Validation → 400, Unauthorized → 401, Forbidden → 403, NotFound → 404, Conflict → 409,
    /// Internal and None → 500.
    /// </summary>
    /// <param name="type">The error type.</param>
    public static int For(ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status500InternalServerError,
    };
}
