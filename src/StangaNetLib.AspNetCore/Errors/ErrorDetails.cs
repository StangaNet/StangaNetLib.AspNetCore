using StangaNetLib.Core.Common;
using CoreErrorDetails = StangaNetLib.Core.Common.ErrorDetails;

namespace StangaNetLib.AspNetCore.Errors;

/// <summary>
/// Forwards to <see cref="CoreErrorDetails"/> in StangaNetLib.Core, which is what the problem response reads.
/// Kept for source compatibility with 2.0.0.
/// </summary>
[Obsolete("Use StangaNetLib.Core.Common.ErrorDetails (StangaNetLib.Core 2.1.0), usable from layers without ASP.NET Core. This type will be removed in 3.0.0.")]
public static class ErrorDetails
{
    /// <summary>Attaches <paramref name="details"/> to <paramref name="error"/> and returns the same instance.</summary>
    /// <param name="error">The error to annotate.</param>
    /// <param name="details">JSON-serializable details.</param>
    public static Error WithDetails(this Error error, IReadOnlyDictionary<string, object?> details)
        => CoreErrorDetails.WithDetails(error, details);

    /// <summary>Returns the details attached to <paramref name="error"/>, if any.</summary>
    /// <param name="error">The error.</param>
    /// <param name="details">The attached details, or <see langword="null"/>.</param>
    public static bool TryGetDetails(this Error error, out IReadOnlyDictionary<string, object?>? details)
        => CoreErrorDetails.TryGetDetails(error, out details);
}
