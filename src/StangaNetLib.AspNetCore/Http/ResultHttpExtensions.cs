using Microsoft.AspNetCore.Http;
using StangaNetLib.Core.Common;

namespace StangaNetLib.AspNetCore.Http;

/// <summary>Converts <see cref="Result"/>, <see cref="Result{T}"/> and <see cref="Error"/> to HTTP responses.</summary>
public static class ResultHttpExtensions
{
    /// <summary>Success → 204 No Content; failure → problem response (see <see cref="ProblemResponse"/>).</summary>
    /// <param name="result">The result.</param>
    public static IResult ToHttpResult(this Result result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsSuccess ? Results.NoContent() : Problem(result.Error, result.Errors);
    }

    /// <summary>
    /// Success → <paramref name="onSuccess"/> or 200 OK with the value; failure → problem response.
    /// </summary>
    /// <param name="result">The result.</param>
    /// <param name="onSuccess">Optional success mapping, for example <c>v =&gt; Results.Accepted()</c>.</param>
    public static IResult ToHttpResult<T>(this Result<T> result, Func<T, IResult>? onSuccess = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (result.IsFailure)
            return Problem(result.Error, result.Errors);
        return onSuccess is not null ? onSuccess(result.Value!) : Results.Ok(result.Value);
    }

    /// <summary>Success → 201 Created at <paramref name="location"/>; failure → problem response.</summary>
    /// <param name="result">The result.</param>
    /// <param name="location">Builds the <c>Location</c> header from the value.</param>
    /// <param name="body">Optional response body; defaults to the value.</param>
    public static IResult ToCreatedResult<T>(this Result<T> result, Func<T, string> location, Func<T, object?>? body = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(location);
        if (result.IsFailure)
            return Problem(result.Error, result.Errors);
        var value = result.Value!;
        return Results.Created(location(value), body is not null ? body(value) : value);
    }

    /// <summary>Problem response for a single error.</summary>
    /// <param name="error">The error.</param>
    public static ProblemHttpResult ToProblem(this Error error) => Problem(error, null);

    /// <summary>
    /// Problem response for a set of errors. The primary error (status code, <c>code</c>, <c>detail</c>) is
    /// <paramref name="error"/> when it has a code or description, otherwise the first item of
    /// <paramref name="errors"/>, otherwise <c>Internal.Unexpected</c> (500).
    /// </summary>
    /// <param name="error">The primary error, if any.</param>
    /// <param name="errors">All errors to list in the body.</param>
    public static ProblemHttpResult Problem(Error? error, IReadOnlyCollection<Error>? errors)
    {
        var primary = ProblemResponse.ResolvePrimary(error, errors);
        var list = errors is { Count: > 0 } ? errors : [primary];
        return new ProblemHttpResult(primary, list);
    }
}
