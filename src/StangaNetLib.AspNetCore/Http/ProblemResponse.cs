using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using StangaNetLib.AspNetCore.Errors;
using StangaNetLib.Core.Common;
using StangaNetLib.Observability.Correlation;

namespace StangaNetLib.AspNetCore.Http;

/// <summary>
/// Writes errors as RFC 9457 problem details (<c>application/problem+json</c>):
/// <code>
/// { "type", "title", "status", "detail", "code", "correlationId", "errors": [ { "code", "description", "type" } ], "details"? }
/// </code>
/// <c>status</c>, <c>title</c>, <c>detail</c> and <c>correlationId</c> match the body written by the
/// StangaNetLib.Observability exception middleware, so every error response has the same base shape.
/// Use it from middleware or filters; endpoints normally go through <see cref="ResultHttpExtensions"/>.
/// </summary>
public static class ProblemResponse
{
    /// <summary>The response content type.</summary>
    public const string ContentType = "application/problem+json";

    /// <summary>Code used when a failed <see cref="Result"/> carries no usable <see cref="Error"/>.</summary>
    public const string UnexpectedErrorCode = "Internal.Unexpected";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    internal static readonly Error UnexpectedError =
        new(UnexpectedErrorCode, "An unexpected error occurred.", ErrorType.Internal);

    /// <summary>Builds the problem body for <paramref name="primary"/> and <paramref name="errors"/>.</summary>
    /// <param name="context">The current request, used for the correlation id.</param>
    /// <param name="primary">The error that decides the status code, <c>code</c> and <c>detail</c>.</param>
    /// <param name="errors">All errors, listed in <c>errors</c>; defaults to <paramref name="primary"/> alone.</param>
    public static ProblemDetails Create(HttpContext context, Error primary, IReadOnlyCollection<Error>? errors = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(primary);

        var status = ErrorStatusCodes.For(primary.Type);
        var list = errors is { Count: > 0 } ? errors : [primary];
        var problem = new ProblemDetails
        {
            Type = TypeFor(status),
            Title = ReasonPhrases.GetReasonPhrase(status),
            Status = status,
            Detail = primary.Description,
        };
        problem.Extensions["code"] = primary.Code;
        problem.Extensions["correlationId"] = CorrelationId(context);
        problem.Extensions["errors"] = list
            .Select(e => new ProblemError(e.Code, e.Description, e.Type.ToString()))
            .ToArray();
        if (primary.TryGetDetails(out var details))
            problem.Extensions["details"] = details;
        return problem;
    }

    /// <summary>Writes the problem response for <paramref name="primary"/> to <paramref name="context"/>.</summary>
    /// <param name="context">The current request.</param>
    /// <param name="primary">The error that decides the status code, <c>code</c> and <c>detail</c>.</param>
    /// <param name="errors">All errors, listed in <c>errors</c>; defaults to <paramref name="primary"/> alone.</param>
    public static Task WriteAsync(HttpContext context, Error primary, IReadOnlyCollection<Error>? errors = null)
    {
        var problem = Create(context, primary, errors);
        context.Response.StatusCode = problem.Status!.Value;
        context.Response.ContentType = ContentType;
        return JsonSerializer.SerializeAsync(context.Response.Body, problem, JsonOptions, context.RequestAborted);
    }

    /// <summary>Correlation id from StangaNetLib.Observability, falling back to <see cref="HttpContext.TraceIdentifier"/>.</summary>
    /// <param name="context">The current request.</param>
    public static string CorrelationId(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var id = context.RequestServices?.GetService<ICorrelationIdAccessor>()?.CorrelationId;
        return string.IsNullOrWhiteSpace(id) ? context.TraceIdentifier : id;
    }

    internal static Error ResolvePrimary(Error? error, IReadOnlyCollection<Error>? errors)
    {
        if (error is not null && (!string.IsNullOrWhiteSpace(error.Code) || !string.IsNullOrWhiteSpace(error.Description)))
            return error;
        return errors?.FirstOrDefault(e => !string.IsNullOrWhiteSpace(e.Code)) ?? UnexpectedError;
    }

    private static string TypeFor(int status) => status switch
    {
        400 => "https://tools.ietf.org/html/rfc9110#section-15.5.1",
        401 => "https://tools.ietf.org/html/rfc9110#section-15.5.2",
        403 => "https://tools.ietf.org/html/rfc9110#section-15.5.4",
        404 => "https://tools.ietf.org/html/rfc9110#section-15.5.5",
        409 => "https://tools.ietf.org/html/rfc9110#section-15.5.10",
        _ => "https://tools.ietf.org/html/rfc9110#section-15.6.1",
    };

    /// <summary>An item of the <c>errors</c> member.</summary>
    /// <param name="Code">Stable error code.</param>
    /// <param name="Description">Human-readable description.</param>
    /// <param name="Type">The <see cref="ErrorType"/> name.</param>
    public sealed record ProblemError(string Code, string Description, string Type);
}
