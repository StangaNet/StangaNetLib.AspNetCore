using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace StangaNetLib.AspNetCore.Http;

/// <summary>
/// Declares problem responses in endpoint metadata. Swashbuckle and Microsoft.AspNetCore.OpenApi both read it,
/// so the OpenAPI document lists the error status codes with the <c>application/problem+json</c> content type.
/// </summary>
public static class EndpointProblemMetadataExtensions
{
    /// <summary>The status codes declared by <see cref="ProducesProblems{TBuilder}(TBuilder, int[])"/> when none are given.</summary>
    public static IReadOnlyList<int> DefaultStatusCodes { get; } =
    [
        StatusCodes.Status400BadRequest,
        StatusCodes.Status401Unauthorized,
        StatusCodes.Status403Forbidden,
        StatusCodes.Status404NotFound,
        StatusCodes.Status409Conflict,
        StatusCodes.Status500InternalServerError,
    ];

    /// <summary>
    /// Declares that the endpoint can return problem responses with the given status codes (default: 400, 401,
    /// 403, 404, 409, 500).
    /// </summary>
    /// <param name="builder">The endpoint or group builder.</param>
    /// <param name="statusCodes">Status codes to declare.</param>
    public static TBuilder ProducesProblems<TBuilder>(this TBuilder builder, params int[] statusCodes)
        where TBuilder : IEndpointConventionBuilder
    {
        ArgumentNullException.ThrowIfNull(builder);
        IEnumerable<int> codes = statusCodes is { Length: > 0 } ? statusCodes : DefaultStatusCodes;
        foreach (var code in codes.Distinct())
            builder.WithMetadata(new ProducesResponseTypeMetadata(code, typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), [ProblemResponse.ContentType]));
        return builder;
    }
}
