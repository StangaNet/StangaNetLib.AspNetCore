using System.Runtime.CompilerServices;
using StangaNetLib.Core.Common;

namespace StangaNetLib.AspNetCore.Errors;

/// <summary>
/// Attaches structured details to an <see cref="Error"/> instance; they are rendered as the <c>details</c> member of
/// the problem response. <see cref="Error"/> is a sealed record, so details are bound to the instance (reference
/// identity) rather than added by subclassing. Never put secrets or personal data of third parties in details.
/// </summary>
public static class ErrorDetails
{
    private static readonly ConditionalWeakTable<Error, IReadOnlyDictionary<string, object?>> Table = new();

    /// <summary>Attaches <paramref name="details"/> to <paramref name="error"/> and returns the same instance.</summary>
    /// <param name="error">The error to annotate.</param>
    /// <param name="details">JSON-serializable details, for example <c>{ "maxSizeBytes": 10485760 }</c>.</param>
    public static Error WithDetails(this Error error, IReadOnlyDictionary<string, object?> details)
    {
        ArgumentNullException.ThrowIfNull(error);
        ArgumentNullException.ThrowIfNull(details);
        Table.AddOrUpdate(error, details);
        return error;
    }

    /// <summary>Returns the details attached to <paramref name="error"/>, if any.</summary>
    /// <param name="error">The error.</param>
    /// <param name="details">The attached details, or <see langword="null"/>.</param>
    public static bool TryGetDetails(this Error error, out IReadOnlyDictionary<string, object?>? details)
    {
        ArgumentNullException.ThrowIfNull(error);
        return Table.TryGetValue(error, out details);
    }
}
