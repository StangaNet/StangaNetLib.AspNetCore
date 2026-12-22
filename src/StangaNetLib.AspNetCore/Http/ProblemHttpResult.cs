using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using StangaNetLib.Core.Common;

namespace StangaNetLib.AspNetCore.Http;

/// <summary>
/// <see cref="IResult"/> that renders <see cref="ProblemResponse"/> when executed, so the correlation id of the
/// current request is included.
/// </summary>
public sealed class ProblemHttpResult : IResult, IStatusCodeHttpResult, IContentTypeHttpResult
{
    internal ProblemHttpResult(Error primary, IReadOnlyCollection<Error> errors)
    {
        Primary = primary;
        Errors = errors;
    }

    /// <summary>The error that decides the status code, <c>code</c> and <c>detail</c>.</summary>
    public Error Primary { get; }

    /// <summary>All errors listed in the body.</summary>
    public IReadOnlyCollection<Error> Errors { get; }

    /// <inheritdoc />
    public int StatusCode => ErrorStatusCodes.For(Primary.Type);

    int? IStatusCodeHttpResult.StatusCode => StatusCode;

    /// <inheritdoc />
    public string ContentType => ProblemResponse.ContentType;

    /// <inheritdoc />
    public Task ExecuteAsync(HttpContext httpContext) => ProblemResponse.WriteAsync(httpContext, Primary, Errors);
}
